using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using VibranceMaster.Models;

namespace VibranceMaster.Gpu
{
    public class AmdVibranceBackend : IDisposable
    {
        private const int ADL_OK = 0;
        private const int ADL_DISPLAY_COLOR_SATURATION = 1 << 3;
        private const int ADL_DISPLAY_DISPLAYINFO_DISPLAYCONNECTED = 0x00000001;
        private const int ADL_DISPLAY_DISPLAYINFO_DISPLAYMAPPED = 0x00000002;
        private const int ADL_MAX_PATH = 256;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr ADL_MAIN_MALLOC_CALLBACK(int size);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Create(ADL_MAIN_MALLOC_CALLBACK callback, int iEnumConnectedAdapters, out IntPtr context);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Destroy(IntPtr context);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int lpNumAdapters);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr lpInfo, int iInputSize);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_Active_Get(IntPtr context, int iAdapterIndex, out int lpStatus);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Display_DisplayInfo_Get(IntPtr context, int iAdapterIndex, out int lpNumDisplays, out IntPtr lppInfo, int iForceDetect);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Display_Color_Get(IntPtr context, int iAdapterIndex, int iDisplayIndex, int iColorType,
            out int lpCurrent, out int lpDefault, out int lpMin, out int lpMax, out int lpStep);

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Display_Color_Set(IntPtr context, int iAdapterIndex, int iDisplayIndex, int iColorType, int iCurrent);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct ADLAdapterInfo
        {
            public int Size;
            public int AdapterIndex;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string UDID;
            public int BusNumber;
            public int DeviceNumber;
            public int FunctionNumber;
            public int VendorID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string AdapterName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string DisplayName;
            public int Present;
            public int Exist;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string DriverPath;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string DriverPathExt;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string PNPString;
            public int OSDisplayIndex;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ADLDisplayID
        {
            public int DisplayLogicalIndex;
            public int DisplayPhysicalIndex;
            public int DisplayLogicalAdapterIndex;
            public int DisplayPhysicalAdapterIndex;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct ADLDisplayInfo
        {
            public ADLDisplayID DisplayID;
            public int DisplayControllerIndex;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = ADL_MAX_PATH)]
            public string DisplayManufacturerName;
            public int DisplayType;
            public int DisplayOutputType;
            public int DisplayConnector;
            public int DisplayInfoMask;
            public int DisplayInfoValue;
        }

        private IntPtr _context = IntPtr.Zero;
        private readonly ADL_MAIN_MALLOC_CALLBACK _mallocCallback;

        public bool IsAvailable { get; private set; }
        public string LastError { get; private set; }

        public AmdVibranceBackend()
        {
            _mallocCallback = new ADL_MAIN_MALLOC_CALLBACK(AdlMalloc);
        }

        private static IntPtr AdlMalloc(int size)
        {
            return Marshal.AllocHGlobal(size);
        }

        public bool Initialize()
        {
            try
            {
                int status = ADL2_Main_Control_Create(_mallocCallback, 1, out _context);
                if (status != ADL_OK || _context == IntPtr.Zero)
                {
                    LastError = string.Format("ADL2_Main_Control_Create failed ({0})", status);
                    IsAvailable = false;
                    return false;
                }

                IsAvailable = true;
                return true;
            }
            catch (DllNotFoundException)
            {
                LastError = "atiadlxx.dll not found";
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
            if (!IsAvailable || _context == IntPtr.Zero) return result;

            int numAdapters;
            if (ADL2_Adapter_NumberOfAdapters_Get(_context, out numAdapters) != ADL_OK || numAdapters <= 0)
            {
                return result;
            }

            int structSize = Marshal.SizeOf(typeof(ADLAdapterInfo));
            int totalBytes = structSize * numAdapters;
            IntPtr adapterBuffer = Marshal.AllocHGlobal(totalBytes);

            try
            {
                if (ADL2_Adapter_AdapterInfo_Get(_context, adapterBuffer, totalBytes) != ADL_OK)
                {
                    return result;
                }

                HashSet<string> seenDevices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < numAdapters; i++)
                {
                    IntPtr ptr = new IntPtr(adapterBuffer.ToInt64() + (long)i * structSize);
                    ADLAdapterInfo adapter = (ADLAdapterInfo)Marshal.PtrToStructure(ptr, typeof(ADLAdapterInfo));

                    int isActive;
                    if (ADL2_Adapter_Active_Get(_context, adapter.AdapterIndex, out isActive) != ADL_OK || isActive == 0)
                    {
                        continue;
                    }

                    int numDisplays;
                    IntPtr displayBuffer;
                    if (ADL2_Display_DisplayInfo_Get(_context, adapter.AdapterIndex, out numDisplays, out displayBuffer, 0) != ADL_OK || numDisplays <= 0)
                    {
                        continue;
                    }

                    try
                    {
                        int dispStructSize = Marshal.SizeOf(typeof(ADLDisplayInfo));
                        for (int d = 0; d < numDisplays; d++)
                        {
                            IntPtr dPtr = new IntPtr(displayBuffer.ToInt64() + (long)d * dispStructSize);
                            ADLDisplayInfo disp = (ADLDisplayInfo)Marshal.PtrToStructure(dPtr, typeof(ADLDisplayInfo));

                            int connectedMapped = ADL_DISPLAY_DISPLAYINFO_DISPLAYCONNECTED | ADL_DISPLAY_DISPLAYINFO_DISPLAYMAPPED;
                            if ((disp.DisplayInfoValue & connectedMapped) != connectedMapped)
                            {
                                continue;
                            }

                            int logicalAdapter = disp.DisplayID.DisplayLogicalAdapterIndex;
                            int logicalDisplay = disp.DisplayID.DisplayLogicalIndex;

                            int current, defVal, minVal, maxVal, step;
                            if (ADL2_Display_Color_Get(_context, logicalAdapter, logicalDisplay, ADL_DISPLAY_COLOR_SATURATION,
                                out current, out defVal, out minVal, out maxVal, out step) != ADL_OK)
                            {
                                continue;
                            }

                            string deviceName = !string.IsNullOrEmpty(adapter.DisplayName)
                                ? adapter.DisplayName
                                : string.Format(@"\\.\DISPLAY{0}", adapter.OSDisplayIndex + 1);

                            string key = string.Format("{0}:{1}:{2}", deviceName, logicalAdapter, logicalDisplay);
                            if (seenDevices.Contains(deviceName) || seenDevices.Contains(key))
                            {
                                continue;
                            }
                            seenDevices.Add(deviceName);
                            seenDevices.Add(key);

                            string friendly = !string.IsNullOrEmpty(disp.DisplayName)
                                ? string.Format("{0} ({1})", disp.DisplayName.Trim(), deviceName.Replace(@"\\.\", ""))
                                : string.Format("AMD Display ({0})", deviceName.Replace(@"\\.\", ""));

                            DisplayDevice dev = new DisplayDevice();
                            dev.DeviceName = deviceName;
                            dev.FriendlyName = friendly;
                            dev.Vendor = GpuVendor.Amd;
                            dev.AmdAdapterIndex = logicalAdapter;
                            dev.AmdDisplayIndex = logicalDisplay;
                            dev.MinRaw = minVal;
                            dev.MaxRaw = maxVal;
                            dev.DefaultRaw = defVal;
                            dev.CurrentRaw = current;

                            result.Add(dev);
                        }
                    }
                    finally
                    {
                        if (displayBuffer != IntPtr.Zero)
                        {
                            Marshal.FreeHGlobal(displayBuffer);
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(adapterBuffer);
            }

            return result;
        }

        public bool SetRawLevel(DisplayDevice device, int rawLevel)
        {
            if (!IsAvailable || _context == IntPtr.Zero || device == null || device.Vendor != GpuVendor.Amd) return false;

            if (rawLevel < device.MinRaw) rawLevel = device.MinRaw;
            if (rawLevel > device.MaxRaw) rawLevel = device.MaxRaw;

            try
            {
                int res = ADL2_Display_Color_Set(_context, device.AmdAdapterIndex, device.AmdDisplayIndex,
                    ADL_DISPLAY_COLOR_SATURATION, rawLevel);
                if (res == ADL_OK)
                {
                    device.CurrentRaw = rawLevel;
                    return true;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }

            return false;
        }

        public void Dispose()
        {
            if (IsAvailable && _context != IntPtr.Zero)
            {
                try { ADL2_Main_Control_Destroy(_context); }
                catch { }
                _context = IntPtr.Zero;
                IsAvailable = false;
            }
        }
    }
}
