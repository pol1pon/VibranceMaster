using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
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
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _openItem;
        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _profilesMenuItem;
        private readonly ToolStripMenuItem _toggleMonitoringItem;
        private readonly ToolStripMenuItem _refreshItem;
        private readonly ToolStripMenuItem _exitItem;
        private readonly Icon _trayIcon;
        private bool _lastMonitoringEnabled = true;
        private IList<GameProfile> _lastProfiles;

        public event EventHandler OpenRequested;
        public event EventHandler ToggleMonitoringRequested;
        public event EventHandler RefreshDisplaysRequested;
        public event EventHandler ExitRequested;
        public event EventHandler<ProfileSelectedEventArgs> ProfileToggleRequested;

        public TrayIconService()
        {
            _trayIcon = LoadApplicationIcon();

            DarkFluentMenuRenderer renderer = new DarkFluentMenuRenderer();
            Font menuFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = renderer;
            menu.BackColor = Color.FromArgb(0x13, 0x16, 0x1F);
            menu.ForeColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            menu.Font = menuFont;
            menu.Padding = new Padding(2, 4, 2, 4);
            menu.Opening += delegate { ApplyWindows11MenuStyle(menu); };

            _openItem = new ToolStripMenuItem(Loc.T("TrayOpen"));
            _openItem.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _openItem.Padding = new Padding(0, 3, 0, 3);
            _openItem.Click += delegate { Raise(OpenRequested); };

            _statusItem = new ToolStripMenuItem(Loc.T("TrayStatusDesktop"));
            _statusItem.Enabled = false;
            _statusItem.Padding = new Padding(0, 2, 0, 2);

            _profilesMenuItem = new ToolStripMenuItem(Loc.T("TrayProfiles"));
            _profilesMenuItem.Padding = new Padding(0, 3, 0, 3);
            _profilesMenuItem.DropDown.Renderer = renderer;
            _profilesMenuItem.DropDown.BackColor = Color.FromArgb(0x13, 0x16, 0x1F);
            _profilesMenuItem.DropDown.ForeColor = Color.FromArgb(0xF1, 0xF5, 0xF9);
            _profilesMenuItem.DropDown.Font = menuFont;
            _profilesMenuItem.DropDown.Padding = new Padding(2, 4, 2, 4);
            _profilesMenuItem.DropDown.Opening += delegate { ApplyWindows11MenuStyle(_profilesMenuItem.DropDown); };

            _toggleMonitoringItem = new ToolStripMenuItem(Loc.T("TrayAutoOn"));
            _toggleMonitoringItem.Checked = true;
            _toggleMonitoringItem.Padding = new Padding(0, 3, 0, 3);
            _toggleMonitoringItem.Click += delegate { Raise(ToggleMonitoringRequested); };

            _refreshItem = new ToolStripMenuItem(Loc.T("TrayRefresh"));
            _refreshItem.Padding = new Padding(0, 3, 0, 3);
            _refreshItem.Click += delegate { Raise(RefreshDisplaysRequested); };

            _exitItem = new ToolStripMenuItem(Loc.T("TrayExit"));
            _exitItem.Padding = new Padding(0, 3, 0, 3);
            _exitItem.Click += delegate { Raise(ExitRequested); };

            menu.Items.Add(_openItem);
            menu.Items.Add(_statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_profilesMenuItem);
            menu.Items.Add(_toggleMonitoringItem);
            menu.Items.Add(_refreshItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_exitItem);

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

        public void RefreshLanguage()
        {
            _openItem.Text = Loc.T("TrayOpen");
            _profilesMenuItem.Text = Loc.T("TrayProfiles");
            _toggleMonitoringItem.Text = _lastMonitoringEnabled ? Loc.T("TrayAutoOn") : Loc.T("TrayAutoOff");
            _refreshItem.Text = Loc.T("TrayRefresh");
            _exitItem.Text = Loc.T("TrayExit");
            if (_lastProfiles != null)
            {
                RebuildProfilesMenu(_lastProfiles);
            }
        }

        public void RebuildProfilesMenu(IList<GameProfile> profiles)
        {
            _lastProfiles = profiles;
            _profilesMenuItem.DropDownItems.Clear();

            if (profiles == null || profiles.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem(Loc.T("TrayNoProfiles"));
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
            _lastMonitoringEnabled = monitoringEnabled;
            _statusItem.Text = statusText;
            _toggleMonitoringItem.Checked = monitoringEnabled;
            _toggleMonitoringItem.Text = monitoringEnabled ? Loc.T("TrayAutoOn") : Loc.T("TrayAutoOff");

            string tip = string.Format("VibranceMaster — {0}", statusText);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _notifyIcon.Text = tip;
        }

        public void ShowBalloon(string title, string text)
        {
            try
            {
                _notifyIcon.ShowBalloonTip(1800, title, text, ToolTipIcon.None);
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

        private static void ApplyWindows11MenuStyle(ToolStripDropDown dropDown)
        {
            if (dropDown == null) return;
            try
            {
                if (!dropDown.IsHandleCreated)
                {
                    dropDown.CreateControl();
                }
                IntPtr hwnd = dropDown.Handle;
                if (hwnd == IntPtr.Zero) return;

                int roundPref = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref roundPref, sizeof(int));

                // COLORREF BGR for #2A3142
                int borderColor = 0x0042312A;
                DwmSetWindowAttribute(hwnd, 34, ref borderColor, sizeof(int));
            }
            catch
            {
            }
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

        private class DarkFluentColorTable : ProfessionalColorTable
        {
            private static readonly Color BgMenu = Color.FromArgb(0x13, 0x16, 0x1F);
            private static readonly Color BorderMenu = Color.FromArgb(0x2A, 0x31, 0x42);
            private static readonly Color HoverItem = Color.FromArgb(0x24, 0x2B, 0x3B);
            private static readonly Color SepColor = Color.FromArgb(0x23, 0x28, 0x36);

            public override Color ToolStripDropDownBackground { get { return BgMenu; } }
            public override Color MenuBorder { get { return BorderMenu; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuItemSelected { get { return HoverItem; } }
            public override Color MenuItemSelectedGradientBegin { get { return HoverItem; } }
            public override Color MenuItemSelectedGradientEnd { get { return HoverItem; } }
            public override Color ImageMarginGradientBegin { get { return BgMenu; } }
            public override Color ImageMarginGradientMiddle { get { return BgMenu; } }
            public override Color ImageMarginGradientEnd { get { return BgMenu; } }
            public override Color SeparatorDark { get { return SepColor; } }
            public override Color SeparatorLight { get { return SepColor; } }
            public override Color CheckBackground { get { return Color.Transparent; } }
            public override Color CheckSelectedBackground { get { return Color.Transparent; } }
            public override Color CheckPressedBackground { get { return Color.Transparent; } }
        }

        private class DarkFluentMenuRenderer : ToolStripProfessionalRenderer
        {
            private static readonly Color BgMenu = Color.FromArgb(0x13, 0x16, 0x1F);
            private static readonly Color BorderMenu = Color.FromArgb(0x2A, 0x31, 0x42);
            private static readonly Color HoverBg = Color.FromArgb(0x24, 0x2B, 0x3B);
            private static readonly Color HoverBorder = Color.FromArgb(0x2E, 0x37, 0x4C);
            private static readonly Color SepColor = Color.FromArgb(0x23, 0x28, 0x36);
            private static readonly Color TextNormal = Color.FromArgb(0xF1, 0xF5, 0xF9);
            private static readonly Color TextDisabled = Color.FromArgb(0x6B, 0x7A, 0x90);
            private static readonly Color AccentOrange = Color.FromArgb(0xFF, 0x6B, 0x1A);
            private static readonly Color ArrowColor = Color.FromArgb(0x94, 0xA3, 0xB8);

            public DarkFluentMenuRenderer() : base(new DarkFluentColorTable())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(BgMenu))
                {
                    e.Graphics.FillRectangle(b, e.AffectedBounds);
                }
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                Rectangle r = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
                using (Pen p = new Pen(BorderMenu, 1f))
                {
                    e.Graphics.DrawRectangle(p, r);
                }
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(BgMenu))
                {
                    e.Graphics.FillRectangle(b, e.AffectedBounds);
                }
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected || !e.Item.Enabled) return;

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(4, 1, e.Item.Width - 9, e.Item.Height - 3);
                using (GraphicsPath path = CreateRoundedRect(rect, 5))
                {
                    using (SolidBrush b = new SolidBrush(HoverBg))
                    {
                        e.Graphics.FillPath(b, path);
                    }
                    using (Pen p = new Pen(HoverBorder, 1f))
                    {
                        e.Graphics.DrawPath(p, path);
                    }
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                e.TextColor = e.Item.Enabled ? TextNormal : TextDisabled;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (Pen p = new Pen(SepColor, 1f))
                {
                    e.Graphics.DrawLine(p, 10, y, e.Item.Width - 10, y);
                }
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = e.ImageRectangle;
                float cx = r.Left + r.Width * 0.5f;
                float cy = r.Top + r.Height * 0.5f;
                PointF[] pts = new PointF[]
                {
                    new PointF(cx - 4.0f, cy + 0.2f),
                    new PointF(cx - 1.2f, cy + 3.2f),
                    new PointF(cx + 4.5f, cy - 3.2f)
                };
                using (Pen p = new Pen(AccentOrange, 1.8f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(p, pts);
                }
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = e.ArrowRectangle;
                float cx = r.Left + r.Width * 0.5f;
                float cy = r.Top + r.Height * 0.5f;
                PointF[] pts = new PointF[]
                {
                    new PointF(cx - 2.0f, cy - 3.5f),
                    new PointF(cx + 2.0f, cy),
                    new PointF(cx - 2.0f, cy + 3.5f)
                };
                using (Pen p = new Pen(e.Item.Enabled ? ArrowColor : TextDisabled, 1.5f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(p, pts);
                }
            }

            private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
            {
                int d = radius * 2;
                GraphicsPath path = new GraphicsPath();
                path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
                path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
                path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                return path;
            }
        }
    }
}
