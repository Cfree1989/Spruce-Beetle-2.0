using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using AForge.Video.DirectShow;


namespace SpruceBeetle.Create
{
    // Exposure and gain for the measure webcam. Every driver call runs on one background thread with
    // one driver handle for the whole camera session. A camera that has stalled or dropped off USB
    // blocks inside the driver, so these calls must never run on Rhino's window thread.
    sealed class CameraTune : IDisposable
    {
        const int CameraControlExposure = 4;
        const int VideoProcAmpGain = 9;
        const int VideoProcAmpBacklight = 8;
        const int VideoProcAmpPowerLine = 13;
        const int FlagManual = 2;
        const int FlagAuto = 1;
        const int PowerLine60Hz = 2;

        // DirectShow exposure is log2 seconds. Lights on 60 Hz mains flicker at 120 Hz, so a shutter
        // shorter than about 1/120 s catches part of a flicker cycle and shows bands. -7 is 1/128 s.
        public const int ShortestSteadyExposure = -7;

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


        public string Moniker => _moniker;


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
            public bool HasGain;
            public int GainMin;
            public int GainMax;
            public int Gain;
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
                && _amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) >= 0
                && _amp.Get(VideoProcAmpGain, out value, out flags) >= 0)
            {
                levels.HasGain = true;
                levels.GainMin = min;
                levels.GainMax = max;
                levels.Gain = Math.Max(min, Math.Min(max, value));
            }

            return levels;
        }


        // Driver thread only.
        public void AllowAuto()
        {
            if (!Open() || _control == null)
                return;

            int min, max, step, def, caps, value, flags;
            if (_control.GetRange(CameraControlExposure, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagAuto) != 0
                && _control.Get(CameraControlExposure, out value, out flags) >= 0)
                _control.Set(CameraControlExposure, value, FlagAuto);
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


        // Driver thread only.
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


        // Driver thread only. Saved look for this camera. False when nothing is saved.
        public bool ApplySaved(out string note)
        {
            note = null;
            int exposure, gain;
            if (!TryLoad(_moniker, out exposure, out gain))
                return false;

            SetExposure(exposure);
            SetGain(gain);
            SetShopLight();
            note = "Saved exposure " + exposure + ", gain " + gain + ".";
            return true;
        }


        // Driver thread only. Let auto exposure settle on the lit mat, then freeze that shutter so later
        // light changes do not pump brightness. Forcing the camera default overexposed this C920.
        public string ApplyShopDefaults()
        {
            if (!Open())
                return "Camera settings were not changed.";

            string note;
            bool tooShort = false;
            int min, max, step, def, caps, value, flags;
            if (_control != null
                && _control.GetRange(CameraControlExposure, out min, out max, out step, out def, out caps) >= 0
                && (caps & FlagManual) != 0
                && _control.Get(CameraControlExposure, out value, out flags) >= 0)
            {
                int exposure = value;
                // Under bright lights auto picks a shutter short enough to band. Hold the steady
                // shutter and take the brightness out of gain instead.
                if (exposure < ShortestSteadyExposure)
                {
                    exposure = ShortestSteadyExposure;
                    tooShort = true;
                }

                exposure = Math.Max(min, Math.Min(max, exposure));
                _control.Set(CameraControlExposure, exposure, FlagManual);
                _control.Get(CameraControlExposure, out value, out flags);
                note = "Exposure locked at " + value + ".";
            }
            else
            {
                note = "This camera will not lock exposure.";
            }

            if (_amp != null)
            {
                // Freeze gain at whatever auto already chose. Do not raise it. If the shutter was
                // lengthened to stop banding, drop gain to its floor to keep the mat from blowing out.
                int gain, gainFlags;
                if (tooShort && _amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) >= 0)
                    _amp.Set(VideoProcAmpGain, min, FlagManual);
                else if (_amp.Get(VideoProcAmpGain, out gain, out gainFlags) >= 0)
                    _amp.Set(VideoProcAmpGain, gain, FlagManual);
            }

            SetShopLight();
            return (note + " 60 Hz anti-flicker.").Trim();
        }


        static string SettingsPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "SpruceBeetle", "measure-camera.txt");
            }
        }


        // Saved exposure and gain for one camera, one line per camera: moniker, tab, exposure, tab, gain.
        public static bool TryLoad(string moniker, out int exposure, out int gain)
        {
            exposure = 0;
            gain = 0;
            if (string.IsNullOrEmpty(moniker))
                return false;

            try
            {
                if (!File.Exists(SettingsPath))
                    return false;
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    string[] parts = line.Split('\t');
                    if (parts.Length == 3 && parts[0] == moniker
                        && int.TryParse(parts[1], out exposure) && int.TryParse(parts[2], out gain))
                        return true;
                }
            }
            catch (Exception)
            {
            }

            return false;
        }


        public static void Save(string moniker, int exposure, int gain)
        {
            if (string.IsNullOrEmpty(moniker))
                return;

            try
            {
                List<string> lines = new List<string>();
                if (File.Exists(SettingsPath))
                {
                    foreach (string line in File.ReadAllLines(SettingsPath))
                    {
                        if (!line.StartsWith(moniker + "\t"))
                            lines.Add(line);
                    }
                }

                lines.Add(moniker + "\t" + exposure + "\t" + gain);
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllLines(SettingsPath, lines.ToArray());
            }
            catch (Exception)
            {
            }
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
