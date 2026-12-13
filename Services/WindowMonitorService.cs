using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using VibranceMaster.Gpu;
using VibranceMaster.Models;

namespace VibranceMaster.Services
{
    public class RunningAppInfo
    {
        public string ProcessName { get; set; }
        public string WindowTitle { get; set; }
        public string ExecutablePath { get; set; }

        public string DisplayLabel
        {
            get
            {
                if (!string.IsNullOrEmpty(WindowTitle))
                {
                    return string.Format("{0}  ({1}.exe)", WindowTitle, ProcessName);
                }
                return string.Format("{0}.exe", ProcessName);
            }
        }
    }

    public class MonitorStateChangedEventArgs : EventArgs
    {
        public GameProfile ActiveProfile { get; set; }
        public string ActiveProcessName { get; set; }
        public string ActiveMonitorDevice { get; set; }
        public bool IsPaused { get; set; }
    }

    public class WindowMonitorService : IDisposable
    {
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFOEX
        {
            public int Size;
            public RECT Monitor;
            public RECT WorkArea;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
        }

        private readonly VibranceManager _vibranceManager;
        private readonly AppSettings _settings;
        private readonly DispatcherTimer _fallbackTimer;
        private readonly WinEventDelegate _winEventProc;
        private IntPtr _hookHandle = IntPtr.Zero;

        private GameProfile _lastActiveProfile;
        private string _lastActiveMonitor;
        private bool _isPreviewActive;

        public event EventHandler<MonitorStateChangedEventArgs> StateChanged;

        public GameProfile CurrentActiveProfile { get { return _lastActiveProfile; } }

        public WindowMonitorService(VibranceManager vibranceManager, AppSettings settings)
        {
            _vibranceManager = vibranceManager;
            _settings = settings;
            _winEventProc = new WinEventDelegate(OnForegroundChanged);

            _fallbackTimer = new DispatcherTimer();
            _fallbackTimer.Interval = TimeSpan.FromMilliseconds(1000);
            _fallbackTimer.Tick += delegate { EvaluateNow(false); };
        }

        public void Start()
        {
            if (_hookHandle == IntPtr.Zero)
            {
                _hookHandle = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero, _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);
            }
            _fallbackTimer.Start();
            EvaluateNow(true);
        }

        public void Stop()
        {
            _fallbackTimer.Stop();
            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWinEvent(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        public void SetPreviewMode(bool active)
        {
            _isPreviewActive = active;
            if (!active)
            {
                EvaluateNow(true);
            }
        }

        private void OnForegroundChanged(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            EvaluateNow(false);
        }

        public void EvaluateNow(bool forceApply)
        {
            if (_isPreviewActive) return;

            if (!_settings.IsMonitoringEnabled)
            {
                _lastActiveProfile = null;
                ApplyDesktopLevels(forceApply);
                RaiseStateChanged(null, string.Empty, string.Empty, true);
                return;
            }

            IntPtr hwnd = GetForegroundWindow();
            string procName = string.Empty;
            string exePath = string.Empty;
            string monitorDevice = string.Empty;

            if (hwnd != IntPtr.Zero)
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid != 0)
                {
                    GetProcessIdentity(pid, out procName, out exePath);
                }
                monitorDevice = GetWindowMonitorDeviceName(hwnd);
            }

            GameProfile matched = FindMatchingProfile(procName, exePath);

            // Optional: Keep vibrance on Alt+Tab if a previously matched game is still running
            if (matched == null && _settings.KeepVibranceOnAltTab && _lastActiveProfile != null && _lastActiveProfile.Enabled)
            {
                if (IsProcessRunning(_lastActiveProfile.ProcessName))
                {
                    matched = _lastActiveProfile;
                    if (string.IsNullOrEmpty(monitorDevice))
                    {
                        monitorDevice = _lastActiveMonitor;
                    }
                }
            }

            _lastActiveProfile = matched;
            _lastActiveMonitor = monitorDevice;

            if (matched != null)
            {
                ApplyProfileLevels(matched, monitorDevice, forceApply);
            }
            else
            {
                ApplyDesktopLevels(forceApply);
            }

            RaiseStateChanged(matched, procName, monitorDevice, false);
        }

        public void ApplyDesktopLevels(bool forceApply)
        {
            foreach (DisplayDevice dev in _vibranceManager.Displays)
            {
                MonitorSetting ms = GetOrCreateMonitorSetting(dev);
                if (!ms.Enabled) continue;

                _vibranceManager.ApplyColorProfile(
                    dev,
                    ms.DesktopBoostPercent,
                    ms.DesktopContrast,
                    ms.DesktopBrightness,
                    ms.DesktopGammaPercent,
                    forceApply);
            }
        }

        public void ApplyProfileLevels(GameProfile profile, string gameMonitorDevice, bool forceApply)
        {
            foreach (DisplayDevice dev in _vibranceManager.Displays)
            {
                MonitorSetting ms = GetOrCreateMonitorSetting(dev);
                if (!ms.Enabled) continue;

                int targetBoost = ms.DesktopBoostPercent;
                int targetContrast = ms.DesktopContrast;
                int targetBrightness = ms.DesktopBrightness;
                int targetGamma = ms.DesktopGammaPercent;

                if (profile.UsePerMonitorOverrides)
                {
                    MonitorOverride ov = FindOverride(profile, dev.DeviceName);
                    if (ov != null && ov.Enabled)
                    {
                        targetBoost = ov.BoostPercent;
                        targetContrast = ov.Contrast;
                        targetBrightness = ov.Brightness;
                        targetGamma = ov.GammaPercent;
                    }
                    else if (ov == null)
                    {
                        targetBoost = profile.BoostPercent;
                        targetContrast = profile.Contrast;
                        targetBrightness = profile.Brightness;
                        targetGamma = profile.GammaPercent;
                    }
                }
                else if (profile.ApplyOnlyOnGameMonitor && !string.IsNullOrEmpty(gameMonitorDevice))
                {
                    if (string.Equals(dev.DeviceName, gameMonitorDevice, StringComparison.OrdinalIgnoreCase))
                    {
                        targetBoost = profile.BoostPercent;
                        targetContrast = profile.Contrast;
                        targetBrightness = profile.Brightness;
                        targetGamma = profile.GammaPercent;
                    }
                }
                else
                {
                    targetBoost = profile.BoostPercent;
                    targetContrast = profile.Contrast;
                    targetBrightness = profile.Brightness;
                    targetGamma = profile.GammaPercent;
                }

                _vibranceManager.ApplyColorProfile(
                    dev,
                    targetBoost,
                    targetContrast,
                    targetBrightness,
                    targetGamma,
                    forceApply);
            }
        }

        public MonitorSetting GetOrCreateMonitorSetting(DisplayDevice dev)
        {
            foreach (MonitorSetting ms in _settings.Monitors)
            {
                if (string.Equals(ms.DeviceName, dev.DeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return ms;
                }
            }

            MonitorSetting created = new MonitorSetting();
            created.DeviceName = dev.DeviceName;
            created.FriendlyName = dev.FriendlyName;
            created.Enabled = true;
            created.DesktopBoostPercent = dev.RawToBoost(dev.CurrentRaw);
            _settings.Monitors.Add(created);
            return created;
        }

        private static MonitorOverride FindOverride(GameProfile profile, string deviceName)
        {
            if (profile.MonitorOverrides == null) return null;
            foreach (MonitorOverride ov in profile.MonitorOverrides)
            {
                if (string.Equals(ov.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return ov;
                }
            }
            return null;
        }

        private GameProfile FindMatchingProfile(string procName, string exePath)
        {
            if (string.IsNullOrEmpty(procName)) return null;

            foreach (GameProfile profile in _settings.Profiles)
            {
                if (!profile.Enabled) continue;

                if (!string.IsNullOrEmpty(profile.ExecutablePath) && !string.IsNullOrEmpty(exePath))
                {
                    if (string.Equals(profile.ExecutablePath, exePath, StringComparison.OrdinalIgnoreCase))
                    {
                        return profile;
                    }
                }

                if (!string.IsNullOrEmpty(profile.ProcessName))
                {
                    string cleanTarget = profile.ProcessName.Trim();
                    if (cleanTarget.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        cleanTarget = cleanTarget.Substring(0, cleanTarget.Length - 4);
                    }

                    if (string.Equals(cleanTarget, procName, StringComparison.OrdinalIgnoreCase))
                    {
                        return profile;
                    }
                }
            }

            return null;
        }

        private static bool IsProcessRunning(string processName)
        {
            if (string.IsNullOrEmpty(processName)) return false;
            string clean = processName.Trim();
            if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                clean = clean.Substring(0, clean.Length - 4);
            }
            try
            {
                Process[] procs = Process.GetProcessesByName(clean);
                return procs != null && procs.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static void GetProcessIdentity(uint pid, out string processName, out string exePath)
        {
            processName = string.Empty;
            exePath = string.Empty;

            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new StringBuilder(1024);
                    uint size = (uint)sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref size))
                    {
                        exePath = sb.ToString();
                        processName = Path.GetFileNameWithoutExtension(exePath);
                        return;
                    }
                }
                finally
                {
                    CloseHandle(hProc);
                }
            }

            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    processName = p.ProcessName;
                }
            }
            catch
            {
                // Process may have exited
            }
        }

        private static string GetWindowMonitorDeviceName(IntPtr hwnd)
        {
            try
            {
                IntPtr hMon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                if (hMon == IntPtr.Zero) return string.Empty;

                MONITORINFOEX mi = new MONITORINFOEX();
                mi.Size = Marshal.SizeOf(typeof(MONITORINFOEX));
                if (GetMonitorInfo(hMon, ref mi))
                {
                    return mi.DeviceName ?? string.Empty;
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        public static List<RunningAppInfo> GetRunningWindowedProcesses()
        {
            List<RunningAppInfo> list = new List<RunningAppInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int selfPid = Process.GetCurrentProcess().Id;

            try
            {
                Process[] all = Process.GetProcesses();
                foreach (Process p in all)
                {
                    try
                    {
                        if (p.Id == selfPid) continue;
                        if (p.MainWindowHandle == IntPtr.Zero) continue;
                        if (string.IsNullOrEmpty(p.MainWindowTitle)) continue;

                        string procName = p.ProcessName;
                        if (seen.Contains(procName)) continue;
                        seen.Add(procName);

                        string exePath = string.Empty;
                        string dummy;
                        GetProcessIdentity((uint)p.Id, out dummy, out exePath);

                        RunningAppInfo info = new RunningAppInfo();
                        info.ProcessName = procName;
                        info.WindowTitle = p.MainWindowTitle;
                        info.ExecutablePath = exePath;
                        list.Add(info);
                    }
                    catch
                    {
                    }
                    finally
                    {
                        p.Dispose();
                    }
                }
            }
            catch
            {
            }

            list.Sort(delegate(RunningAppInfo a, RunningAppInfo b)
            {
                return string.Compare(a.WindowTitle, b.WindowTitle, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        private void RaiseStateChanged(GameProfile activeProfile, string procName, string monitorDevice, bool isPaused)
        {
            EventHandler<MonitorStateChangedEventArgs> handler = StateChanged;
            if (handler != null)
            {
                MonitorStateChangedEventArgs args = new MonitorStateChangedEventArgs();
                args.ActiveProfile = activeProfile;
                args.ActiveProcessName = procName;
                args.ActiveMonitorDevice = monitorDevice;
                args.IsPaused = isPaused;
                handler(this, args);
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
