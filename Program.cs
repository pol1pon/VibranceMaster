using System;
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

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "VibranceMaster уже запущен (проверьте системный трей).",
                        "VibranceMaster",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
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

                monitorService.Start();

                if (!(startMinimizedArg || settings.StartMinimized))
                {
                    mainWindow.Show();
                }

                app.Run();
            }
        }
    }
}
