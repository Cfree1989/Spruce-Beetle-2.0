using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using AForge.Video.DirectShow;


namespace SpruceBeetle.Create
{
    // Camera settings for the measure webcam. Every driver call runs on one background thread with
    // one driver handle for the whole camera session. A camera that has stalled or dropped off USB
    // blocks inside the driver, so these calls must never run on Rhino's window thread.
    //
    // The camera's own auto modes are switched off for measuring: auto exposure brightens the white
    // mat until it clips, and auto white balance shifts the colour the wood is found by. Measure's
    // window runs its own exposure search on the mat instead (ExposureStep).
    sealed class CameraTune : IDisposable
    {
        const int CameraControlExposure = 4;
        const int CameraControlFocus = 6;
        const int VideoProcAmpBrightness = 0;
        const int VideoProcAmpWhiteBalance = 7;
        const int VideoProcAmpGain = 9;
        const int VideoProcAmpBacklight = 8;
        const int VideoProcAmpPowerLine = 13;
        const int FlagManual = 2;
        const int FlagAuto = 1;
        const int PowerLine60Hz = 2;

        // DirectShow exposure is log2 seconds. Lights on 60 Hz mains flicker at 120 Hz, so a shutter
        // shorter than about 1/120 s catches part of a flicker cycle and shows bands. -7 is 1/128 s.
        public const int ShortestSteadyExposure = -7;
        // Longer than 1/30 s drops the frame rate below 30.
        public const int LongestExposure = -5;
        // Last resort when the mat still clips at -7 with no gain: bands, but the edges survive. -11 is the
        // C920's shortest; under the shop clamp lamps the mat still clipped 52 % at -9.
        public const int ShortestExposure = -11;

        readonly string _moniker;
        readonly BlockingCollection<Action> _jobs = new BlockingCollection<Action>();
        object _filter;
        IAMCameraControl _control;
        IAMVideoProcAmp _amp;


        public CameraTune(string moniker)
        {
            _moniker = moniker;
            Thread worker = new Thread(Run);
            worker.IsBackground = true;
            worker.Name = "Measure camera settings";
            worker.Start();
        }


        // Queue work for the driver thread. Results come back through the job itself.
        public void Post(Action<CameraTune> job)
        {
            if (job == null || _jobs.IsAddingCompleted)
                return;
            try
            {
                _jobs.Add(delegate { job(this); });
            }
            catch (InvalidOperationException)
            {
                // Disposed between the check and the add.
            }
        }


        public void Dispose()
        {
            _jobs.CompleteAdding();
        }


        void Run()
        {
            try
            {
                foreach (Action job in _jobs.GetConsumingEnumerable())
                {
                    try
                    {
                        job();
                    }
                    catch (Exception)
                    {
                        // One failed driver call should not end the session.
                    }
                }
            }
            finally
            {
                if (_filter != null)
                {
                    try
                    {
                        Marshal.ReleaseComObject(_filter);
                    }
                    catch (Exception)
                    {
                    }
                }

                _filter = null;
                _control = null;
                _amp = null;
            }
        }


        bool Open()
        {
            if (_filter != null)
                return true;
            if (string.IsNullOrEmpty(_moniker))
                return false;

            try
            {
                _filter = FilterInfo.CreateFilter(_moniker);
            }
            catch (Exception)
            {
                _filter = null;
            }

            if (_filter == null)
                return false;
            _control = _filter as IAMCameraControl;
            _amp = _filter as IAMVideoProcAmp;
            return true;
        }


        public sealed class Levels
        {
            public bool HasExposure;
            public int ExposureMin;
            public int ExposureMax;
            public int Exposure;
            public bool HasBrightness;
            public int BrightnessMin;
            public int BrightnessMax;
            public int Brightness;
        }


        // Driver thread only.
        public Levels Read()
        {
            Levels levels = new Levels();
            if (!Open())
                return levels;

            int min, max, step, def, caps, value, flags;
            if (_control != null
                && _control.GetRange(CameraControlExposure, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagManual) != 0
                && _control.Get(CameraControlExposure, out value, out flags) >= 0)
            {
                levels.HasExposure = true;
                levels.ExposureMin = min;
                levels.ExposureMax = max;
                levels.Exposure = Math.Max(min, Math.Min(max, value));
            }

            if (_amp != null
                && _amp.GetRange(VideoProcAmpBrightness, out min, out max, out step, out def, out caps) >= 0
                && _amp.Get(VideoProcAmpBrightness, out value, out flags) >= 0)
            {
                levels.HasBrightness = true;
                levels.BrightnessMin = min;
                levels.BrightnessMax = max;
                levels.Brightness = Math.Max(min, Math.Min(max, value));
            }

            return levels;
        }


        // Driver thread only. Starting point for Measure's exposure search: the darkest band-free shutter,
        // no gain, picture controls at their defaults, white balance and focus on auto while they settle.
        public void StartSearch()
        {
            if (!Open())
                return;

            int min, max, step, def, caps, value, flags;
            if (_amp != null)
            {
                foreach (int prop in new[] { VideoProcAmpBrightness, 1, 3 })
                {
                    if (_amp.GetRange(prop, out min, out max, out step, out def, out caps) >= 0)
                        _amp.Set(prop, def, FlagManual);
                }

                if (_amp.GetRange(VideoProcAmpWhiteBalance, out min, out max, out step, out def, out caps) >= 0
                    && (caps & FlagAuto) != 0
                    && _amp.Get(VideoProcAmpWhiteBalance, out value, out flags) >= 0)
                    _amp.Set(VideoProcAmpWhiteBalance, value, FlagAuto);
            }

            if (_control != null
                && _control.GetRange(CameraControlFocus, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagAuto) != 0
                && _control.Get(CameraControlFocus, out value, out flags) >= 0)
                _control.Set(CameraControlFocus, value, FlagAuto);

            SetExposure(ShortestSteadyExposure);
            SetGain(0);
            SetShopLight();
        }


        // A held look: what the Lock button saves and re-applies when Measure opens again. Gain is the value
        // Measure last wrote, because the C920 reads gain back wrong below 64.
        public sealed class Held
        {
            public int Exposure;
            public int Gain;
            public int Brightness;
            public int WhiteBalance = -1;
            public int Focus = -1;

            public override string ToString()
            {
                return "exposure " + Exposure + ", gain " + Gain + ", brightness " + Brightness
                    + (WhiteBalance >= 0 ? ", white balance " + WhiteBalance + " K" : "")
                    + (Focus >= 0 ? ", focus " + Focus : "");
            }
        }


        // Driver thread only.
        public Held ReadHeld(int gain)
        {
            Held held = new Held();
            held.Gain = gain;
            if (!Open())
                return held;

            int value, flags;
            if (_control != null && _control.Get(CameraControlExposure, out value, out flags) >= 0)
                held.Exposure = value;
            if (_control != null && _control.Get(CameraControlFocus, out value, out flags) >= 0)
                held.Focus = value;
            if (_amp != null && _amp.Get(VideoProcAmpBrightness, out value, out flags) >= 0)
                held.Brightness = value;
            if (_amp != null && _amp.Get(VideoProcAmpWhiteBalance, out value, out flags) >= 0)
                held.WhiteBalance = value;
            return held;
        }


        // Driver thread only. Every setting manual at the held values.
        public void ApplyHeld(Held held)
        {
            if (held == null || !Open())
                return;

            SetExposure(held.Exposure);
            SetGain(held.Gain);
            SetBrightness(held.Brightness);
            if (_amp != null && held.WhiteBalance >= 0)
                _amp.Set(VideoProcAmpWhiteBalance, held.WhiteBalance, FlagManual);
            if (_control != null && held.Focus >= 0)
                _control.Set(CameraControlFocus, held.Focus, FlagManual);
            SetShopLight();
        }


        static string HeldPath
        {
            get
            {
                return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "SpruceBeetle", "measure-lock.txt");
            }
        }


        // One line per camera: moniker, tab, exposure, gain, brightness, white balance, focus.
        public static Held LoadHeld(string moniker)
        {
            try
            {
                if (string.IsNullOrEmpty(moniker) || !System.IO.File.Exists(HeldPath))
                    return null;
                foreach (string line in System.IO.File.ReadAllLines(HeldPath))
                {
                    string[] p = line.Split('\t');
                    if (p.Length != 6 || p[0] != moniker)
                        continue;
                    Held held = new Held();
                    held.Exposure = int.Parse(p[1]);
                    held.Gain = int.Parse(p[2]);
                    held.Brightness = int.Parse(p[3]);
                    held.WhiteBalance = int.Parse(p[4]);
                    held.Focus = int.Parse(p[5]);
                    return held;
                }
            }
            catch (Exception)
            {
            }

            return null;
        }


        // held null removes this camera's line.
        public static void SaveHeld(string moniker, Held held)
        {
            if (string.IsNullOrEmpty(moniker))
                return;
            try
            {
                System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
                if (System.IO.File.Exists(HeldPath))
                {
                    foreach (string line in System.IO.File.ReadAllLines(HeldPath))
                    {
                        if (!line.StartsWith(moniker + "\t"))
                            lines.Add(line);
                    }
                }

                if (held != null)
                    lines.Add(moniker + "\t" + held.Exposure + "\t" + held.Gain + "\t" + held.Brightness + "\t"
                        + held.WhiteBalance + "\t" + held.Focus);
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(HeldPath));
                System.IO.File.WriteAllLines(HeldPath, lines.ToArray());
            }
            catch (Exception)
            {
            }
        }


        // Driver thread only. Wood is found by how orange it is, so auto white balance drifting between
        // frames moves the board's edge. Freeze white balance and focus where auto settled.
        public string LockColor()
        {
            if (!Open())
                return "";

            string note = "";
            int min, max, step, def, caps, value, flags;
            if (_amp != null
                && _amp.GetRange(VideoProcAmpWhiteBalance, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagManual) != 0
                && _amp.Get(VideoProcAmpWhiteBalance, out value, out flags) >= 0)
            {
                _amp.Set(VideoProcAmpWhiteBalance, value, FlagManual);
                note += " White balance " + value + " K.";
            }

            if (_control != null
                && _control.GetRange(CameraControlFocus, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagManual) != 0
                && _control.Get(CameraControlFocus, out value, out flags) >= 0)
            {
                _control.Set(CameraControlFocus, value, FlagManual);
                note += " Focus locked.";
            }

            return note.Trim();
        }


        // Driver thread only.
        public bool SetExposure(int value)
        {
            if (!Open() || _control == null)
                return false;

            int min, max, step, def, caps;
            if (_control.GetRange(CameraControlExposure, out min, out max, out step, out def, out caps) < 0
                || (caps & FlagManual) == 0)
                return false;
            value = Math.Max(min, Math.Min(max, value));
            return _control.Set(CameraControlExposure, value, FlagManual) >= 0;
        }


        // Driver thread only. On the C920 gain reads back wrong below 64 (set 16 reads 173), so callers keep
        // the value they wrote instead of reading it.
        public bool SetGain(int value)
        {
            if (!Open() || _amp == null)
                return false;

            int min, max, step, def, caps;
            if (_amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) < 0)
                return false;
            value = Math.Max(min, Math.Min(max, value));
            return _amp.Set(VideoProcAmpGain, value, FlagManual) >= 0;
        }


        // Driver thread only. Applied after the sensor, so it darkens the preview but does not undo clipping.
        public bool SetBrightness(int value)
        {
            if (!Open() || _amp == null)
                return false;

            int min, max, step, def, caps;
            if (_amp.GetRange(VideoProcAmpBrightness, out min, out max, out step, out def, out caps) < 0)
                return false;
            value = Math.Max(min, Math.Min(max, value));
            return _amp.Set(VideoProcAmpBrightness, value, FlagManual) >= 0;
        }


        // Driver thread only. 60 Hz anti-flicker and backlight compensation off.
        void SetShopLight()
        {
            if (!Open() || _amp == null)
                return;

            int min, max, step, def, caps;
            if (_amp.GetRange(VideoProcAmpPowerLine, out min, out max, out step, out def, out caps) >= 0)
                _amp.Set(VideoProcAmpPowerLine, Math.Max(min, Math.Min(max, PowerLine60Hz)), FlagManual);
            if (_amp.GetRange(VideoProcAmpBacklight, out min, out max, out step, out def, out caps) >= 0)
                _amp.Set(VideoProcAmpBacklight, min, FlagManual);
        }


        public const double TargetHighlight = 225;
        public const double LowHighlight = 200;
        public const double HighHighlight = 240;
        public const double ClipLimit = 0.01;

        public enum Verdict
        {
            Adjust,
            Done,
            TooBright,
            TooDark
        }


        // One step of the exposure search, metered on the mat. highlight is the 95th-percentile brightness
        // of the middle of the frame (the white mat); clipped is the share of those pixels with a channel at
        // 250 or more. Coarse moves use exposure (each step doubles the light), fine moves upward use gain.
        // Clipping is fixed first: gain down, then shorter exposure, band-free before banded.
        public static Verdict ExposureStep(double highlight, double clipped, ref int exposure, ref int gain)
        {
            if (clipped > ClipLimit || highlight > HighHighlight)
            {
                if (gain > 0)
                {
                    gain = gain < 16 ? 0 : gain / 2;
                    return Verdict.Adjust;
                }

                if (exposure > ShortestExposure)
                {
                    exposure--;
                    return Verdict.Adjust;
                }

                return Verdict.TooBright;
            }

            if (highlight < LowHighlight)
            {
                // Doubling the light would overshoot, so close the gap with gain instead. This also keeps a
                // banded exposure chosen because -7 clipped from bouncing back up to -7.
                if (exposure < LongestExposure && highlight * 2 <= HighHighlight)
                {
                    exposure++;
                    return Verdict.Adjust;
                }

                if (gain < 255)
                {
                    gain = Math.Min(255, gain + Math.Max(8, (int)((TargetHighlight - highlight) * 1.5)));
                    return Verdict.Adjust;
                }

                return Verdict.TooDark;
            }

            return Verdict.Done;
        }


        [ComImport, Guid("C6E13370-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAMCameraControl
        {
            [PreserveSig]
            int GetRange(int Property, out int pMin, out int pMax, out int pSteppingDelta, out int pDefault, out int pCapsFlags);

            [PreserveSig]
            int Set(int Property, int lValue, int Flags);

            [PreserveSig]
            int Get(int Property, out int lValue, out int Flags);
        }


        [ComImport, Guid("C6E13360-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAMVideoProcAmp
        {
            [PreserveSig]
            int GetRange(int Property, out int pMin, out int pMax, out int pSteppingDelta, out int pDefault, out int pCapsFlags);

            [PreserveSig]
            int Set(int Property, int lValue, int Flags);

            [PreserveSig]
            int Get(int Property, out int lValue, out int Flags);
        }
    }
}
