using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VibranceMaster.Gpu
{
    public class GammaRampController : IDisposable
    {
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr CreateDC(string lpszDriver, string lpszDevice, string lpszOutput, IntPtr lpInitData);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool GetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [DllImport("gdi32.dll")]
        private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref RAMP lpRamp);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct RAMP
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Red;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Green;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Blue;
        }

        private struct AppliedColorState
        {
            public int Contrast;
            public int Brightness;
            public int GammaPercent;
        }

        private readonly Dictionary<string, RAMP> _originalRamps = new Dictionary<string, RAMP>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AppliedColorState> _lastApplied = new Dictionary<string, AppliedColorState>(StringComparer.OrdinalIgnoreCase);

        private static IntPtr CreateMonitorDC(string deviceName)
        {
            IntPtr hdc = CreateDC(null, deviceName, null, IntPtr.Zero);
            if (hdc == IntPtr.Zero)
            {
                hdc = CreateDC(deviceName, deviceName, null, IntPtr.Zero);
            }
            return hdc;
        }

        public void CaptureOriginal(string deviceName)
        {
            if (string.IsNullOrEmpty(deviceName)) return;
            if (_originalRamps.ContainsKey(deviceName)) return;

            IntPtr hdc = CreateMonitorDC(deviceName);
            if (hdc == IntPtr.Zero) return;

            try
            {
                RAMP ramp = new RAMP();
                ramp.Red = new ushort[256];
                ramp.Green = new ushort[256];
                ramp.Blue = new ushort[256];

                if (GetDeviceGammaRamp(hdc, ref ramp))
                {
                    _originalRamps[deviceName] = ramp;
                }
            }
            finally
            {
                DeleteDC(hdc);
            }
        }

        public bool Apply(string deviceName, int contrast, int brightness, int gammaPercent, bool force)
        {
            if (string.IsNullOrEmpty(deviceName)) return false;

            if (contrast < -50) contrast = -50;
            if (contrast > 50) contrast = 50;
            if (brightness < -50) brightness = -50;
            if (brightness > 50) brightness = 50;
            if (gammaPercent < 50) gammaPercent = 50;
            if (gammaPercent > 200) gammaPercent = 200;

            AppliedColorState prev;
            if (!force && _lastApplied.TryGetValue(deviceName, out prev))
            {
                if (prev.Contrast == contrast && prev.Brightness == brightness && prev.GammaPercent == gammaPercent)
                {
                    return true;
                }
            }

            CaptureOriginal(deviceName);

            bool isNeutral = (contrast == 0 && brightness == 0 && gammaPercent == 100);
            RAMP ramp;

            if (isNeutral && _originalRamps.ContainsKey(deviceName))
            {
                ramp = _originalRamps[deviceName];
            }
            else
            {
                ramp = BuildRamp(contrast, brightness, gammaPercent);
            }

            IntPtr hdc = CreateMonitorDC(deviceName);
            if (hdc == IntPtr.Zero) return false;

            try
            {
                bool ok = SetDeviceGammaRamp(hdc, ref ramp);
                if (ok)
                {
                    AppliedColorState st = new AppliedColorState();
                    st.Contrast = contrast;
                    st.Brightness = brightness;
                    st.GammaPercent = gammaPercent;
                    _lastApplied[deviceName] = st;
                }
                return ok;
            }
            finally
            {
                DeleteDC(hdc);
            }
        }

        public void RestoreAllOriginals()
        {
            foreach (KeyValuePair<string, RAMP> kvp in _originalRamps)
            {
                IntPtr hdc = CreateMonitorDC(kvp.Key);
                if (hdc == IntPtr.Zero) continue;
                try
                {
                    RAMP ramp = kvp.Value;
                    SetDeviceGammaRamp(hdc, ref ramp);
                }
                finally
                {
                    DeleteDC(hdc);
                }
            }
            _lastApplied.Clear();
        }

        private static RAMP BuildRamp(int contrast, int brightness, int gammaPercent)
        {
            RAMP ramp = new RAMP();
            ramp.Red = new ushort[256];
            ramp.Green = new ushort[256];
            ramp.Blue = new ushort[256];

            double gamma = gammaPercent / 100.0;
            double invGamma = 1.0 / gamma;
            double contrastFactor = 1.0 + (contrast / 100.0);
            double brightnessOffset = brightness / 200.0;

            for (int i = 0; i < 256; i++)
            {
                double x = i / 255.0;
                double v = Math.Pow(x, invGamma);
                v = (v - 0.5) * contrastFactor + 0.5;
                v = v + brightnessOffset;

                if (v < 0.0) v = 0.0;
                if (v > 1.0) v = 1.0;

                ushort val = (ushort)Math.Round(v * 65535.0);
                ramp.Red[i] = val;
                ramp.Green[i] = val;
                ramp.Blue[i] = val;
            }

            return ramp;
        }

        public void Dispose()
        {
            // Restoration is explicitly controlled by settings (RestoreDesktopOnExit)
        }
    }
}
