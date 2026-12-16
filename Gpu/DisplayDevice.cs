using System;
using VibranceMaster.Models;

namespace VibranceMaster.Gpu
{
    public class DisplayDevice
    {
        public string DeviceName { get; set; }
        public string FriendlyName { get; set; }
        public string ResolutionText { get; set; }
        public int RefreshRateHz { get; set; }
        public bool IsPrimary { get; set; }
        public GpuVendor Vendor { get; set; }

        // Native driver handle/identifiers
        public IntPtr NvidiaHandle { get; set; }
        public bool NvidiaUseEx { get; set; }
        public int AmdAdapterIndex { get; set; }
        public int AmdDisplayIndex { get; set; }

        // Raw driver range
        public int MinRaw { get; set; }
        public int MaxRaw { get; set; }
        public int DefaultRaw { get; set; }
        public int CurrentRaw { get; set; }

        // Last applied boost percent cache (-1 = unknown)
        public int LastAppliedBoost { get; set; }

        public DisplayDevice()
        {
            DeviceName = string.Empty;
            FriendlyName = string.Empty;
            ResolutionText = string.Empty;
            Vendor = GpuVendor.Unknown;
            LastAppliedBoost = -1;
        }

        /// <summary>
        /// Converts normalized BoostPercent (0 = default, 100 = max) to raw driver level.
        /// </summary>
        public int BoostToRaw(int boostPercent)
        {
            if (boostPercent < 0) boostPercent = 0;
            if (boostPercent > 100) boostPercent = 100;

            int range = MaxRaw - DefaultRaw;
            if (range <= 0) return DefaultRaw;

            return DefaultRaw + (int)Math.Round((boostPercent / 100.0) * range);
        }

        /// <summary>
        /// Converts raw driver level to normalized BoostPercent (0..100).
        /// </summary>
        public int RawToBoost(int rawLevel)
        {
            int range = MaxRaw - DefaultRaw;
            if (range <= 0) return 0;

            double ratio = (double)(rawLevel - DefaultRaw) / range;
            int pct = (int)Math.Round(ratio * 100.0);
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;
            return pct;
        }

        /// <summary>
        /// Formats a BoostPercent (0..100) into the native label users expect:
        /// NVIDIA: "50%" .. "100%" (Digital Vibrance)
        /// AMD: "100" .. "200" (Saturation)
        /// </summary>
        public string FormatNativeValue(int boostPercent)
        {
            if (boostPercent < 0) boostPercent = 0;
            if (boostPercent > 100) boostPercent = 100;

            if (Vendor == GpuVendor.Nvidia)
            {
                int nvPct = 50 + (int)Math.Round(boostPercent * 0.5);
                return string.Format("{0}%", nvPct);
            }
            if (Vendor == GpuVendor.Amd)
            {
                int raw = BoostToRaw(boostPercent);
                return string.Format("{0}", raw);
            }
            return string.Format("{0}%", 50 + (int)Math.Round(boostPercent * 0.5));
        }

        public string VendorLabel
        {
            get
            {
                switch (Vendor)
                {
                    case GpuVendor.Nvidia: return "NVIDIA";
                    case GpuVendor.Amd: return "AMD";
                    case GpuVendor.Simulated: return "DEMO";
                    default: return "GPU";
                }
            }
        }
    }
}
