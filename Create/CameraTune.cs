using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using AForge.Video.DirectShow;


namespace SpruceBeetle.Create
{
    // Shop defaults for the measure webcam. Auto exposure shortens the shutter on the white mat,
    // which darkens the picture and shows mains flicker as horizontal bands.
    static class CameraTune
    {
        const int VideoProcAmpGain = 9;
        const int VideoProcAmpBacklight = 8;
        const int VideoProcAmpPowerLine = 13;
        const int FlagManual = 2;
        const int FlagAuto = 1;
        const int PowerLine60Hz = 2;

        // DirectShow exposure is log2 seconds. Lights on 60 Hz mains flicker at 120 Hz, so a shutter
        // shorter than about 1/120 s catches part of a flicker cycle and shows bands. -7 is 1/128 s.
        public const int ShortestSteadyExposure = -7;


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


        // Saved look, plus 60 Hz anti-flicker and backlight off. Returns false when nothing is saved.
        public static bool ApplySaved(string moniker, out string note)
        {
            note = null;
            int exposure, gain;
            if (!TryLoad(moniker, out exposure, out gain))
                return false;

            SetExposure(moniker, exposure);
            SetGain(moniker, gain);
            SetPowerLine(moniker);
            note = "Saved exposure " + exposure + ", gain " + gain + ".";
            return true;
        }


        static void SetPowerLine(string moniker)
        {
            object filter = null;
            try
            {
                filter = FilterInfo.CreateFilter(moniker);
                IAMVideoProcAmp amp = filter as IAMVideoProcAmp;
                if (amp == null)
                    return;
                int min, max, step, def, caps;
                if (amp.GetRange(VideoProcAmpPowerLine, out min, out max, out step, out def, out caps) >= 0)
                {
                    int hz = PowerLine60Hz;
                    if (hz < min) hz = min;
                    if (hz > max) hz = max;
                    amp.Set(VideoProcAmpPowerLine, hz, FlagManual);
                }

                if (amp.GetRange(VideoProcAmpBacklight, out min, out max, out step, out def, out caps) >= 0)
                    amp.Set(VideoProcAmpBacklight, min, FlagManual);
            }
            catch (Exception)
            {
            }
            finally
            {
                if (filter != null)
                    Marshal.ReleaseComObject(filter);
            }
        }


        public static void AllowAuto(string moniker)
        {
            if (string.IsNullOrEmpty(moniker))
                return;

            try
            {
                VideoCaptureDevice camera = new VideoCaptureDevice(moniker);
                int min, max, step, def, value;
                CameraControlFlags caps, flags;
                if (camera.GetCameraPropertyRange(CameraControlProperty.Exposure, out min, out max, out step, out def, out caps)
                    && (caps & CameraControlFlags.Auto) != 0)
                {
                    camera.GetCameraProperty(CameraControlProperty.Exposure, out value, out flags);
                    camera.SetCameraProperty(CameraControlProperty.Exposure, value, CameraControlFlags.Auto);
                }
            }
            catch (Exception)
            {
            }
        }


        // Exposure range and current value for the Measure sliders. False when the camera has no
        // manual exposure (still photo, or a device that only runs auto).
        public static bool TryGetExposure(string moniker, out int min, out int max, out int value)
        {
            min = 0;
            max = 0;
            value = 0;
            if (string.IsNullOrEmpty(moniker))
                return false;

            try
            {
                VideoCaptureDevice camera = new VideoCaptureDevice(moniker);
                int step, def;
                CameraControlFlags caps, flags;
                if (!camera.GetCameraPropertyRange(CameraControlProperty.Exposure, out min, out max, out step, out def, out caps)
                    || (caps & CameraControlFlags.Manual) == 0)
                    return false;
                camera.GetCameraProperty(CameraControlProperty.Exposure, out value, out flags);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }


        public static bool SetExposure(string moniker, int value)
        {
            if (string.IsNullOrEmpty(moniker))
                return false;

            try
            {
                VideoCaptureDevice camera = new VideoCaptureDevice(moniker);
                int min, max, step, def;
                CameraControlFlags caps;
                if (!camera.GetCameraPropertyRange(CameraControlProperty.Exposure, out min, out max, out step, out def, out caps)
                    || (caps & CameraControlFlags.Manual) == 0)
                    return false;
                if (value < min) value = min;
                if (value > max) value = max;
                return camera.SetCameraProperty(CameraControlProperty.Exposure, value, CameraControlFlags.Manual);
            }
            catch (Exception)
            {
                return false;
            }
        }


        public static bool TryGetGain(string moniker, out int min, out int max, out int value)
        {
            min = 0;
            max = 0;
            value = 0;
            if (string.IsNullOrEmpty(moniker))
                return false;

            object filter = null;
            try
            {
                filter = FilterInfo.CreateFilter(moniker);
                IAMVideoProcAmp amp = filter as IAMVideoProcAmp;
                if (amp == null)
                    return false;
                int step, def, caps, flags;
                if (amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) < 0)
                    return false;
                if (amp.Get(VideoProcAmpGain, out value, out flags) < 0)
                    return false;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (filter != null)
                    Marshal.ReleaseComObject(filter);
            }
        }


        public static bool SetGain(string moniker, int value)
        {
            if (string.IsNullOrEmpty(moniker))
                return false;

            object filter = null;
            try
            {
                filter = FilterInfo.CreateFilter(moniker);
                IAMVideoProcAmp amp = filter as IAMVideoProcAmp;
                if (amp == null)
                    return false;
                int min, max, step, def, caps;
                if (amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) < 0)
                    return false;
                if (value < min) value = min;
                if (value > max) value = max;
                return amp.Set(VideoProcAmpGain, value, FlagManual) >= 0;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (filter != null)
                    Marshal.ReleaseComObject(filter);
            }
        }


        // Let auto exposure settle on the lit mat, then freeze that shutter so later light
        // changes do not pump brightness. Forcing the camera default overexposed this C920.
        public static string ApplyShopDefaults(string moniker)
        {
            if (string.IsNullOrEmpty(moniker))
                return "Camera settings were not changed.";

            string note = "";
            bool tooShort = false;
            try
            {
                VideoCaptureDevice camera = new VideoCaptureDevice(moniker);
                int min, max, step, def, value;
                CameraControlFlags caps, flags;
                if (camera.GetCameraPropertyRange(CameraControlProperty.Exposure, out min, out max, out step, out def, out caps)
                    && (caps & CameraControlFlags.Manual) != 0)
                {
                    camera.GetCameraProperty(CameraControlProperty.Exposure, out value, out flags);
                    int exposure = value;
                    // Under bright lights auto picks a shutter short enough to band. Hold the steady
                    // shutter and take the brightness out of gain instead.
                    if (exposure < ShortestSteadyExposure)
                    {
                        exposure = ShortestSteadyExposure;
                        tooShort = true;
                    }
                    if (exposure < min) exposure = min;
                    if (exposure > max) exposure = max;
                    camera.SetCameraProperty(CameraControlProperty.Exposure, exposure, CameraControlFlags.Manual);
                    camera.GetCameraProperty(CameraControlProperty.Exposure, out value, out flags);
                    note = "Exposure locked at " + value + ".";
                }
                else
                {
                    note = "This camera will not lock exposure.";
                }
            }
            catch (Exception ex)
            {
                note = "Exposure lock failed. " + ex.Message;
            }

            object filter = null;
            try
            {
                filter = FilterInfo.CreateFilter(moniker);
                IAMVideoProcAmp amp = filter as IAMVideoProcAmp;
                if (amp != null)
                {
                    int min, max, step, def, caps;
                    if (amp.GetRange(VideoProcAmpPowerLine, out min, out max, out step, out def, out caps) >= 0)
                    {
                        int hz = PowerLine60Hz;
                        if (hz < min) hz = min;
                        if (hz > max) hz = max;
                        amp.Set(VideoProcAmpPowerLine, hz, FlagManual);
                        note += " 60 Hz anti-flicker.";
                    }

                    // Freeze gain at whatever auto already chose. Do not raise it. If the shutter was
                    // lengthened to stop banding, drop gain to its floor to keep the mat from blowing out.
                    int gain, gainFlags;
                    if (tooShort && amp.GetRange(VideoProcAmpGain, out min, out max, out step, out def, out caps) >= 0)
                        amp.Set(VideoProcAmpGain, min, FlagManual);
                    else if (amp.Get(VideoProcAmpGain, out gain, out gainFlags) >= 0)
                        amp.Set(VideoProcAmpGain, gain, FlagManual);

                    if (amp.GetRange(VideoProcAmpBacklight, out min, out max, out step, out def, out caps) >= 0)
                        amp.Set(VideoProcAmpBacklight, min, FlagManual);
                }
            }
            catch (Exception)
            {
                // Property page remains available if a VideoProcAmp write fails.
            }
            finally
            {
                if (filter != null)
                    Marshal.ReleaseComObject(filter);
            }

            return note.Trim();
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
