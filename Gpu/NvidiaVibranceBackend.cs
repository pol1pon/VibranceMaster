using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using VibranceMaster.Models;

namespace VibranceMaster.Gpu
{
    public class NvidiaVibranceBackend : IDisposable
    {
        private const int NVAPI_OK = 0;
        private const int NVAPI_END_ENUMERATION = -7;

        private const uint ID_Initialize = 0x0150E828;
        private const uint ID_Unload = 0xD22BDD7E;
        private const uint ID_EnumNvidiaDisplayHandle = 0x9ABDD40D;
        private const uint ID_GetAssociatedNvidiaDisplayName = 0x22A78B05;
        private const uint ID_GetDVCInfo = 0x4085DE45;
        private const uint ID_SetDVCLevel = 0x172409B4;
        private const uint ID_GetDVCInfoEx = 0x0E45002D;
        private const uint ID_SetDVCLevelEx = 0x4A82C2B1;

        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr NvAPI_QueryInterface(uint id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_Initialize_Delegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_Unload_Delegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_EnumNvidiaDisplayHandle_Delegate(int thisEnum, out IntPtr pNvDispHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_GetAssociatedNvidiaDisplayName_Delegate(IntPtr nvDispHandle, StringBuilder szDisplayName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_GetDVCInfo_Delegate(IntPtr hNvDisplay, uint outputId, ref NV_DISPLAY_DVC_INFO pDVCInfo);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_SetDVCLevel_Delegate(IntPtr hNvDisplay, uint outputId, int level);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_GetDVCInfoEx_Delegate(IntPtr hNvDisplay, uint outputId, ref NV_DISPLAY_DVC_INFO_EX pDVCInfo);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvAPI_SetDVCLevelEx_Delegate(IntPtr hNvDisplay, uint outputId, ref NV_DISPLAY_DVC_INFO_EX pDVCInfo);

        [StructLayout(LayoutKind.Sequential)]
        private struct NV_DISPLAY_DVC_INFO
        {
            public uint Version;
            public int CurrentLevel;
            public int MinLevel;
            public int MaxLevel;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NV_DISPLAY_DVC_INFO_EX
        {
            public uint Version;
            public int CurrentLevel;
            public int MinLevel;
            public int MaxLevel;
            public int DefaultLevel;
        }

        private NvAPI_Initialize_Delegate _initialize;
        private NvAPI_Unload_Delegate _unload;
        private NvAPI_EnumNvidiaDisplayHandle_Delegate _enumDisplays;
        private NvAPI_GetAssociatedNvidiaDisplayName_Delegate _getDisplayName;
        private NvAPI_GetDVCInfo_Delegate _getDvcInfo;
        private NvAPI_SetDVCLevel_Delegate _setDvcLevel;
        private NvAPI_GetDVCInfoEx_Delegate _getDvcInfoEx;
        private NvAPI_SetDVCLevelEx_Delegate _setDvcLevelEx;

        public bool IsAvailable { get; private set; }
        public string LastError { get; private set; }

        public bool Initialize()
        {
            try
            {
                _initialize = GetDelegate<NvAPI_Initialize_Delegate>(ID_Initialize);
                _unload = GetDelegate<NvAPI_Unload_Delegate>(ID_Unload);
                _enumDisplays = GetDelegate<NvAPI_EnumNvidiaDisplayHandle_Delegate>(ID_EnumNvidiaDisplayHandle);
                _getDisplayName = GetDelegate<NvAPI_GetAssociatedNvidiaDisplayName_Delegate>(ID_GetAssociatedNvidiaDisplayName);
                _getDvcInfo = GetDelegate<NvAPI_GetDVCInfo_Delegate>(ID_GetDVCInfo);
                _setDvcLevel = GetDelegate<NvAPI_SetDVCLevel_Delegate>(ID_SetDVCLevel);
                _getDvcInfoEx = GetDelegate<NvAPI_GetDVCInfoEx_Delegate>(ID_GetDVCInfoEx);
                _setDvcLevelEx = GetDelegate<NvAPI_SetDVCLevelEx_Delegate>(ID_SetDVCLevelEx);

                if (_initialize == null || _enumDisplays == null)
                {
                    LastError = "NVAPI entry points not found";
                    return false;
                }

                int status = _initialize();
                if (status != NVAPI_OK)
                {
                    LastError = string.Format("NvAPI_Initialize failed ({0})", status);
                    return false;
                }

                IsAvailable = true;
                return true;
            }
            catch (DllNotFoundException)
            {
                LastError = "nvapi64.dll not found";
                IsAvailable = false;
                return false;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                IsAvailable = false;
                return false;
            }
        }

        public List<DisplayDevice> EnumerateDisplays()
        {
            List<DisplayDevice> result = new List<DisplayDevice>();
            if (!IsAvailable || _enumDisplays == null) return result;

            int index = 0;
            while (true)
            {
                IntPtr handle;
                int status = _enumDisplays(index, out handle);
                if (status == NVAPI_END_ENUMERATION || status != NVAPI_OK)
                {
                    break;
                }

                string displayName = string.Format(@"\\.\DISPLAY{0}", index + 1);
                if (_getDisplayName != null)
                {
                    StringBuilder sb = new StringBuilder(64);
                    if (_getDisplayName(handle, sb) == NVAPI_OK && sb.Length > 0)
                    {
                        displayName = sb.ToString();
                    }
                }

                DisplayDevice dev = new DisplayDevice();
                dev.DeviceName = displayName;
                dev.FriendlyName = string.Format("NVIDIA Display ({0})", displayName.Replace(@"\\.\", ""));
                dev.Vendor = GpuVendor.Nvidia;
                dev.NvidiaHandle = handle;

                bool gotInfo = false;

                // Try DVC Info Ex first
                if (_getDvcInfoEx != null && _setDvcLevelEx != null)
                {
                    NV_DISPLAY_DVC_INFO_EX infoEx = new NV_DISPLAY_DVC_INFO_EX();
                    infoEx.Version = (uint)(Marshal.SizeOf(typeof(NV_DISPLAY_DVC_INFO_EX)) | (1 << 16));
                    if (_getDvcInfoEx(handle, 0, ref infoEx) == NVAPI_OK && infoEx.MaxLevel > infoEx.MinLevel)
                    {
                        dev.NvidiaUseEx = true;
                        dev.MinRaw = infoEx.MinLevel;
                        dev.MaxRaw = infoEx.MaxLevel;
                        dev.DefaultRaw = infoEx.DefaultLevel;
                        dev.CurrentRaw = infoEx.CurrentLevel;
                        gotInfo = true;
                    }
                }

                // Fallback to classic DVC Info
                if (!gotInfo && _getDvcInfo != null && _setDvcLevel != null)
                {
                    NV_DISPLAY_DVC_INFO info = new NV_DISPLAY_DVC_INFO();
                    info.Version = (uint)(Marshal.SizeOf(typeof(NV_DISPLAY_DVC_INFO)) | (1 << 16));
                    if (_getDvcInfo(handle, 0, ref info) == NVAPI_OK && info.MaxLevel > info.MinLevel)
                    {
                        dev.NvidiaUseEx = false;
                        dev.MinRaw = info.MinLevel;
                        dev.MaxRaw = info.MaxLevel;
                        dev.DefaultRaw = 0;
                        dev.CurrentRaw = info.CurrentLevel;
                        gotInfo = true;
                    }
                }

                if (gotInfo)
                {
                    result.Add(dev);
                }

                index++;
                if (index > 32) break;
            }

            return result;
        }

        public bool SetRawLevel(DisplayDevice device, int rawLevel)
        {
            if (!IsAvailable || device == null || device.Vendor != GpuVendor.Nvidia) return false;

            if (rawLevel < device.MinRaw) rawLevel = device.MinRaw;
            if (rawLevel > device.MaxRaw) rawLevel = device.MaxRaw;

            try
            {
                if (device.NvidiaUseEx && _setDvcLevelEx != null && _getDvcInfoEx != null)
                {
                    NV_DISPLAY_DVC_INFO_EX infoEx = new NV_DISPLAY_DVC_INFO_EX();
                    infoEx.Version = (uint)(Marshal.SizeOf(typeof(NV_DISPLAY_DVC_INFO_EX)) | (1 << 16));
                    if (_getDvcInfoEx(device.NvidiaHandle, 0, ref infoEx) == NVAPI_OK)
                    {
                        infoEx.CurrentLevel = rawLevel;
                        int res = _setDvcLevelEx(device.NvidiaHandle, 0, ref infoEx);
                        if (res == NVAPI_OK)
                        {
                            device.CurrentRaw = rawLevel;
                            return true;
                        }
                    }
                }

                if (_setDvcLevel != null)
                {
                    int res = _setDvcLevel(device.NvidiaHandle, 0, rawLevel);
                    if (res == NVAPI_OK)
                    {
                        device.CurrentRaw = rawLevel;
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }

            return false;
        }

        private static T GetDelegate<T>(uint id) where T : class
        {
            IntPtr ptr = NvAPI_QueryInterface(id);
            if (ptr == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(ptr, typeof(T)) as T;
        }

        public void Dispose()
        {
            if (IsAvailable && _unload != null)
            {
                try { _unload(); }
                catch { }
                IsAvailable = false;
            }
        }
    }
}
