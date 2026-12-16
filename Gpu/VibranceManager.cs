using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using VibranceMaster.Models;

namespace VibranceMaster.Gpu
{
    public class VibranceManager : IDisposable
    {
        private readonly NvidiaVibranceBackend _nvidia;
        private readonly AmdVibranceBackend _amd;
        private readonly GammaRampController _gammaController;
        private readonly List<DisplayDevice> _displays;

        public IList<DisplayDevice> Displays
        {
            get { return _displays; }
        }

        public bool HasNvidia { get { return _nvidia.IsAvailable; } }
        public bool HasAmd { get { return _amd.IsAvailable; } }
        public bool IsSimulatedMode { get; private set; }

        public VibranceManager()
        {
            _nvidia = new NvidiaVibranceBackend();
            _amd = new AmdVibranceBackend();
            _gammaController = new GammaRampController();
            _displays = new List<DisplayDevice>();
        }

        public void Initialize()
        {
            _nvidia.Initialize();
            _amd.Initialize();
            RefreshDisplays();
        }

        public void RefreshDisplays()
        {
            _displays.Clear();
            IsSimulatedMode = false;

            HashSet<string> addedDeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (_nvidia.IsAvailable)
            {
                List<DisplayDevice> nvDisplays = _nvidia.EnumerateDisplays();
                foreach (DisplayDevice d in nvDisplays)
                {
                    if (!addedDeviceNames.Contains(d.DeviceName))
                    {
                        _displays.Add(d);
                        addedDeviceNames.Add(d.DeviceName);
                    }
                }
            }

            if (_amd.IsAvailable)
            {
                List<DisplayDevice> amdDisplays = _amd.EnumerateDisplays();
                foreach (DisplayDevice d in amdDisplays)
                {
                    if (!addedDeviceNames.Contains(d.DeviceName))
                    {
                        _displays.Add(d);
                        addedDeviceNames.Add(d.DeviceName);
                    }
                }
            }

            Screen[] screens = Screen.AllScreens;
            foreach (DisplayDevice dev in _displays)
            {
                foreach (Screen scr in screens)
                {
                    if (string.Equals(scr.DeviceName, dev.DeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        dev.IsPrimary = scr.Primary;
                        dev.ResolutionText = string.Format("{0}x{1}", scr.Bounds.Width, scr.Bounds.Height);
                        dev.RefreshRateHz = GetDisplayRefreshRate(dev.DeviceName);
                        break;
                    }
                }
                _gammaController.CaptureOriginal(dev.DeviceName);
            }

            if (_displays.Count == 0)
            {
                IsSimulatedMode = true;
                for (int i = 0; i < screens.Length; i++)
                {
                    Screen scr = screens[i];
                    DisplayDevice sim = new DisplayDevice();
                    sim.DeviceName = scr.DeviceName;
                    sim.FriendlyName = string.Format("Монитор {0} ({1})", i + 1, scr.DeviceName.Replace(@"\\.\", ""));
                    sim.ResolutionText = string.Format("{0}x{1}", scr.Bounds.Width, scr.Bounds.Height);
                    sim.RefreshRateHz = GetDisplayRefreshRate(sim.DeviceName);
                    sim.IsPrimary = scr.Primary;
                    sim.Vendor = GpuVendor.Simulated;
                    sim.MinRaw = 0;
                    sim.MaxRaw = 100;
                    sim.DefaultRaw = 50;
                    sim.CurrentRaw = 50;
                    _displays.Add(sim);
                    _gammaController.CaptureOriginal(sim.DeviceName);
                }
            }

            _displays.Sort(delegate(DisplayDevice a, DisplayDevice b)
            {
                if (a.IsPrimary != b.IsPrimary) return a.IsPrimary ? -1 : 1;
                return string.Compare(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase);
            });
        }

        public string GetBackendStatusText()
        {
            bool anyNv = false;
            bool anyAmd = false;
            foreach (DisplayDevice d in _displays)
            {
                if (d.Vendor == GpuVendor.Nvidia) anyNv = true;
                if (d.Vendor == GpuVendor.Amd) anyAmd = true;
            }

            if (anyNv && anyAmd) return "NVIDIA + AMD";
            if (anyNv) return "NVIDIA NVAPI";
            if (anyAmd) return "AMD ADL";
            return "Демо-режим";
        }

        public bool ApplyColorProfile(DisplayDevice device, int boostPercent, int contrast, int brightness, int gammaPercent, bool force)
        {
            if (device == null) return false;
            bool vibOk = ApplyBoost(device, boostPercent, force);
            bool gammaOk = _gammaController.Apply(device.DeviceName, contrast, brightness, gammaPercent, force);
            return vibOk || gammaOk;
        }

        public bool ApplyBoost(DisplayDevice device, int boostPercent, bool force)
        {
            if (device == null) return false;
            if (boostPercent < 0) boostPercent = 0;
            if (boostPercent > 100) boostPercent = 100;

            if (!force && device.LastAppliedBoost == boostPercent)
            {
                return true;
            }

            int raw = device.BoostToRaw(boostPercent);
            bool ok = false;

            if (device.Vendor == GpuVendor.Nvidia)
            {
                ok = _nvidia.SetRawLevel(device, raw);
            }
            else if (device.Vendor == GpuVendor.Amd)
            {
                ok = _amd.SetRawLevel(device, raw);
            }
            else if (device.Vendor == GpuVendor.Simulated)
            {
                device.CurrentRaw = raw;
                ok = true;
            }

            if (ok)
            {
                device.LastAppliedBoost = boostPercent;
            }

            return ok;
        }

        public void RestoreOriginalGamma()
        {
            _gammaController.RestoreAllOriginals();
        }

        public void Dispose()
        {
            _gammaController.Dispose();
            _nvidia.Dispose();
            _amd.Dispose();
        }

        private const int ENUM_CURRENT_SETTINGS = -1;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        private static int GetDisplayRefreshRate(string deviceName)
        {
            if (string.IsNullOrEmpty(deviceName)) return 0;
            try
            {
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref dm))
                {
                    return dm.dmDisplayFrequency;
                }
            }
            catch
            {
            }
            return 0;
        }
    }
}
