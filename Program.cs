using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using VibranceMaster.Gpu;
using VibranceMaster.Models;
using VibranceMaster.Services;
using VibranceMaster.UI;

namespace VibranceMaster
{
    public static class Program
    {
        private const string SingleInstanceMutexName = "Local\\VibranceMaster_SingleInstance_Mutex";
        private const string ShowWindowEventName = "Local\\VibranceMaster_ShowWindow_Event";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int awareness);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string appID);

        private static void EnableDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                if (SetProcessDpiAwareness(2) == 0)
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            EnableDpiAwareness();
            try
            {
                SetCurrentProcessExplicitAppUserModelID("VibranceMaster.App.v1.1");
            }
            catch
            {
            }
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle evt = EventWaitHandle.OpenExisting(ShowWindowEventName))
                        {
                            evt.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }

                bool startMinimizedArg = false;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(a, "-m", StringComparison.OrdinalIgnoreCase))
                        {
                            startMinimizedArg = true;
                        }
                    }
                }

                AppSettings settings = AppSettings.Load();
                Loc.SetLanguage(settings.Language);
                VibranceManager vibranceManager = new VibranceManager();
                vibranceManager.Initialize();

                WindowMonitorService monitorService = new WindowMonitorService(vibranceManager, settings);
                TrayIconService trayService = new TrayIconService();

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                MainWindow mainWindow = new MainWindow(vibranceManager, settings, monitorService, trayService);

                trayService.OpenRequested += delegate { mainWindow.ShowAndActivate(); };
                trayService.ToggleMonitoringRequested += delegate { mainWindow.ToggleMonitoring(); };
                trayService.RefreshDisplaysRequested += delegate { mainWindow.RefreshDisplays(); };
                trayService.ProfileToggleRequested += delegate(object sender, ProfileSelectedEventArgs e)
                {
                    if (e != null && e.Profile != null)
                    {
                        mainWindow.ActivateProfile(e.Profile, !e.Profile.Enabled);
                    }
                };
                trayService.ExitRequested += delegate
                {
                    mainWindow.ExitApplication();
                    app.Shutdown();
                };

                mainWindow.Closed += delegate
                {
                    app.Shutdown();
                };

                bool exiting = false;
                EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
                Thread wakeThread = new Thread(delegate()
                {
                    while (!exiting)
                    {
                        try
                        {
                            showEvent.WaitOne();
                            if (exiting) break;
                            mainWindow.Dispatcher.BeginInvoke(new Action(delegate
                            {
                                mainWindow.ShowAndActivate();
                            }));
                        }
                        catch
                        {
                            if (exiting) break;
                        }
                    }
                });
                wakeThread.IsBackground = true;
                wakeThread.Start();

                monitorService.Start();

                bool startInTray = startMinimizedArg && settings.StartMinimized;
                if (!startInTray)
                {
                    mainWindow.Show();
                }

                try
                {
                    app.Run();
                }
                finally
                {
                    exiting = true;
                    try { showEvent.Set(); } catch { }
                    try { showEvent.Dispose(); } catch { }
                }
            }
        }
    }
}
