using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using VibranceMaster.Models;

namespace VibranceMaster.Services
{
    public class ProfileSelectedEventArgs : EventArgs
    {
        public GameProfile Profile { get; set; }
    }

    public class TrayIconService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _profilesMenuItem;
        private readonly ToolStripMenuItem _toggleMonitoringItem;
        private readonly Icon _trayIcon;

        public event EventHandler OpenRequested;
        public event EventHandler ToggleMonitoringRequested;
        public event EventHandler RefreshDisplaysRequested;
        public event EventHandler ExitRequested;
        public event EventHandler<ProfileSelectedEventArgs> ProfileToggleRequested;

        public TrayIconService()
        {
            _trayIcon = LoadApplicationIcon();

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem openItem = new ToolStripMenuItem("Открыть VibranceMaster");
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += delegate { Raise(OpenRequested); };

            _statusItem = new ToolStripMenuItem("Режим: Рабочий стол");
            _statusItem.Enabled = false;

            _profilesMenuItem = new ToolStripMenuItem("Профили игр");

            _toggleMonitoringItem = new ToolStripMenuItem("Автопереключение: Вкл");
            _toggleMonitoringItem.Checked = true;
            _toggleMonitoringItem.Click += delegate { Raise(ToggleMonitoringRequested); };

            ToolStripMenuItem refreshItem = new ToolStripMenuItem("Обновить мониторы");
            refreshItem.Click += delegate { Raise(RefreshDisplaysRequested); };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += delegate { Raise(ExitRequested); };

            menu.Items.Add(openItem);
            menu.Items.Add(_statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_profilesMenuItem);
            menu.Items.Add(_toggleMonitoringItem);
            menu.Items.Add(refreshItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _trayIcon;
            _notifyIcon.Text = "VibranceMaster";
            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate { Raise(OpenRequested); };
            _notifyIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Raise(OpenRequested);
                }
            };
        }

        public void RebuildProfilesMenu(IList<GameProfile> profiles)
        {
            _profilesMenuItem.DropDownItems.Clear();

            if (profiles == null || profiles.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("(Нет профилей)");
                empty.Enabled = false;
                _profilesMenuItem.DropDownItems.Add(empty);
                return;
            }

            foreach (GameProfile p in profiles)
            {
                GameProfile captured = p;
                string label = string.IsNullOrEmpty(captured.Name) ? captured.ProcessName : captured.Name;
                ToolStripMenuItem item = new ToolStripMenuItem(string.Format("{0}  ({1})", label, captured.ProcessName));
                item.Checked = captured.Enabled;
                item.Click += delegate
                {
                    EventHandler<ProfileSelectedEventArgs> handler = ProfileToggleRequested;
                    if (handler != null)
                    {
                        ProfileSelectedEventArgs args = new ProfileSelectedEventArgs();
                        args.Profile = captured;
                        handler(this, args);
                    }
                };
                _profilesMenuItem.DropDownItems.Add(item);
            }
        }

        public void UpdateStatus(string statusText, bool monitoringEnabled)
        {
            _statusItem.Text = statusText;
            _toggleMonitoringItem.Checked = monitoringEnabled;
            _toggleMonitoringItem.Text = monitoringEnabled ? "Автопереключение: Вкл" : "Автопереключение: Выкл";

            string tip = string.Format("VibranceMaster — {0}", statusText);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _notifyIcon.Text = tip;
        }

        public void ShowBalloon(string title, string text)
        {
            try
            {
                _notifyIcon.ShowBalloonTip(1800, title, text, ToolTipIcon.Info);
            }
            catch
            {
            }
        }

        public static Icon LoadApplicationIcon()
        {
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath))
                {
                    Icon extracted = Icon.ExtractAssociatedIcon(exePath);
                    if (extracted != null)
                    {
                        return extracted;
                    }
                }
            }
            catch
            {
            }
            return SystemIcons.Application;
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            if (_trayIcon != null)
            {
                _trayIcon.Dispose();
            }
        }
    }
}
