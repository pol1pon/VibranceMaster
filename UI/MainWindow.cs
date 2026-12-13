using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using VibranceMaster.Gpu;
using VibranceMaster.Models;
using VibranceMaster.Services;

namespace VibranceMaster.UI
{
    public class MainWindow : Window
    {
        private readonly VibranceManager _vibranceManager;
        private readonly AppSettings _settings;
        private readonly WindowMonitorService _monitorService;
        private readonly TrayIconService _trayService;

        // Sidebar navigation & status
        private ImageSource _appIconSource;
        private Border[] _navButtons;
        private Border[] _navIndicators;
        private TextBlock[] _navLabels;
        private TextBlock _sidebarGpuText;
        private Ellipse _statusDot;
        private TextBlock _statusLabel;
        private CheckBox _masterToggleSwitch;

        // Views
        private UIElement _profilesView;
        private UIElement _monitorsView;
        private UIElement _settingsView;

        // Profiles tab
        private StackPanel _profileListPanel;
        private ContentControl _profileEditorHost;
        private GameProfile _selectedProfile;
        private DispatcherTimer _previewTimer;
        private Button _activeTestButton;

        // Monitors tab
        private TextBlock _gpuBackendLabel;
        private StackPanel _monitorsListPanel;

        private bool _allowClose;
        private bool _shownTrayTipOnce;

        public MainWindow(VibranceManager vibranceManager, AppSettings settings, WindowMonitorService monitorService, TrayIconService trayService)
        {
            _vibranceManager = vibranceManager;
            _settings = settings;
            _monitorService = monitorService;
            _trayService = trayService;

            Title = "VibranceMaster";
            Width = 840;
            Height = 540;
            MinWidth = 740;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.BgWindowBrush;
            Foreground = Theme.TextPrimary;
            Theme.ApplySmoothTypography(this);

            SourceInitialized += delegate { Theme.EnableDarkTitleBar(this); };
            Loaded += delegate { Theme.AnimateFadeOnly(this, 0.0, 170); };
            Closing += OnWindowClosing;

            LoadWindowIcon();
            BuildLayout();

            _monitorService.StateChanged += OnMonitorStateChanged;

            if (_settings.Profiles.Count > 0)
            {
                _selectedProfile = _settings.Profiles[0];
            }

            RefreshProfileList();
            RefreshProfileEditor();
            RefreshMonitorsList();
            _trayService.RebuildProfilesMenu(_settings.Profiles);
            SwitchTab(0);
        }

        private void LoadWindowIcon()
        {
            try
            {
                using (Icon ico = TrayIconService.LoadApplicationIcon())
                {
                    _appIconSource = Imaging.CreateBitmapSourceFromHIcon(
                        ico.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    Icon = _appIconSource;
                }
            }
            catch
            {
            }
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) }); // RustTweaker-style left sidebar
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Main content

            // 1. Left Navigation Sidebar
            Border sidebar = new Border
            {
                Background = Theme.BgSidebar,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(12, 16, 12, 14)
            };

            Grid sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Vertical nav list
            StackPanel navStack = new StackPanel();
            _navButtons = new Border[3];
            _navIndicators = new Border[3];
            _navLabels = new TextBlock[3];

            navStack.Children.Add(CreateNavItem("Игры", "◈", 0));
            navStack.Children.Add(CreateNavItem("Мониторы", "◫", 1));
            navStack.Children.Add(CreateNavItem("Настройки", "⚙", 2));

            Grid.SetRow(navStack, 0);
            sideGrid.Children.Add(navStack);

            // Bottom sidebar status + Auto toggle card
            StackPanel statusStack = new StackPanel();

            _sidebarGpuText = new TextBlock
            {
                Text = _vibranceManager.GetBackendStatusText(),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.AccentOrangeLight,
                Margin = new Thickness(0, 0, 0, 6)
            };
            statusStack.Children.Add(_sidebarGpuText);

            StackPanel statusRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            _statusDot = new Ellipse { Width = 7, Height = 7, Fill = Theme.TextMuted, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            _statusLabel = new TextBlock
            {
                Text = "Рабочий стол",
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 112
            };
            statusRow.Children.Add(_statusDot);
            statusRow.Children.Add(_statusLabel);
            statusStack.Children.Add(statusRow);

            _masterToggleSwitch = Theme.CreateToggleSwitch("Авто", _settings.IsMonitoringEnabled);
            _masterToggleSwitch.FontSize = 12.5;
            _masterToggleSwitch.Click += delegate { ToggleMonitoring(); };
            statusStack.Children.Add(_masterToggleSwitch);

            Border statusCard = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(11, 10, 11, 10),
                Child = statusStack
            };
            Grid.SetRow(statusCard, 1);
            sideGrid.Children.Add(statusCard);

            sidebar.Child = sideGrid;
            Grid.SetColumn(sidebar, 0);
            root.Children.Add(sidebar);

            // 2. Main Content Host
            Grid contentHost = new Grid { Margin = new Thickness(16) };
            _profilesView = BuildProfilesView();
            _monitorsView = BuildMonitorsView();
            _settingsView = BuildSettingsView();

            contentHost.Children.Add(_profilesView);
            contentHost.Children.Add(_monitorsView);
            contentHost.Children.Add(_settingsView);

            Grid.SetColumn(contentHost, 1);
            root.Children.Add(contentHost);

            Content = root;
        }

        private Border CreateNavItem(string title, string glyph, int index)
        {
            Border item = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 9, 10, 9),
                Margin = new Thickness(0, 0, 0, 6),
                BorderThickness = new Thickness(1),
                BorderBrush = System.Windows.Media.Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border indicator = new Border
            {
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(1.5),
                Background = Theme.AccentOrange,
                Margin = new Thickness(0, 0, 9, 0),
                Visibility = Visibility.Hidden
            };
            Grid.SetColumn(indicator, 0);
            g.Children.Add(indicator);

            TextBlock iconTb = new TextBlock
            {
                Text = glyph,
                FontSize = 13.5,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(iconTb, 1);
            g.Children.Add(iconTb);

            TextBlock textTb = new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(textTb, 2);
            g.Children.Add(textTb);

            item.Child = g;
            item.Tag = iconTb;
            item.MouseLeftButtonDown += delegate { SwitchTab(index); };

            _navButtons[index] = item;
            _navIndicators[index] = indicator;
            _navLabels[index] = textTb;

            return item;
        }

        private void SwitchTab(int index)
        {
            _profilesView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            _monitorsView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            _settingsView.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

            for (int i = 0; i < 3; i++)
            {
                bool active = (i == index);
                _navButtons[i].Background = active ? Theme.GlassActiveNavBrush : System.Windows.Media.Brushes.Transparent;
                _navButtons[i].BorderBrush = active ? Theme.BrushFromHex("#44FF6B1A") : System.Windows.Media.Brushes.Transparent;
                _navIndicators[i].Visibility = active ? Visibility.Visible : Visibility.Hidden;
                _navLabels[i].Foreground = active ? Theme.TextPrimary : Theme.TextSecondary;
                _navLabels[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;

                TextBlock iconTb = _navButtons[i].Tag as TextBlock;
                if (iconTb != null)
                {
                    iconTb.Foreground = active ? Theme.AccentOrange : Theme.TextMuted;
                }
            }

            if (index == 1)
            {
                RefreshMonitorsList();
            }

            UIElement activeView = index == 0 ? _profilesView : (index == 1 ? _monitorsView : _settingsView);
            Theme.AnimateFadeSlide(activeView, 10.0, 175);
        }

        // ==================== TAB 1: PROFILES ====================

        private UIElement BuildProfilesView()
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(222) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Profiles Card
            Border leftCard = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11)
            };

            Grid leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid addRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button addExeBtn = Theme.CreateButton("+ .exe", true);
            addExeBtn.Click += delegate { AddProfileFromExe(); };
            Grid.SetColumn(addExeBtn, 0);
            addRow.Children.Add(addExeBtn);

            Button addRunningBtn = Theme.CreateButton("+ Окно", false);
            addRunningBtn.Click += delegate { AddProfileFromRunning(); };
            Grid.SetColumn(addRunningBtn, 2);
            addRow.Children.Add(addRunningBtn);

            Grid.SetRow(addRow, 0);
            leftGrid.Children.Add(addRow);

            ScrollViewer listScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _profileListPanel = new StackPanel();
            listScroll.Content = _profileListPanel;

            Grid.SetRow(listScroll, 1);
            leftGrid.Children.Add(listScroll);

            Button importSidebarBtn = Theme.CreateGhostButton("Импорт (.json)", Theme.TextSecondary);
            importSidebarBtn.Margin = new Thickness(0, 10, 0, 0);
            importSidebarBtn.Click += delegate { ImportProfilesFromFileDialog(); };
            Grid.SetRow(importSidebarBtn, 2);
            leftGrid.Children.Add(importSidebarBtn);

            leftCard.Child = leftGrid;
            Grid.SetColumn(leftCard, 0);
            grid.Children.Add(leftCard);

            // Right Editor Card
            Border editorCard = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16)
            };
            _profileEditorHost = new ContentControl();
            editorCard.Child = _profileEditorHost;
            Grid.SetColumn(editorCard, 2);
            grid.Children.Add(editorCard);

            return grid;
        }

        private void RefreshProfileList()
        {
            _profileListPanel.Children.Clear();

            if (_settings.Profiles.Count == 0)
            {
                _profileListPanel.Children.Add(new TextBlock
                {
                    Text = "Нет профилей.\nДобавьте .exe или окно.",
                    Foreground = Theme.TextMuted,
                    FontSize = 12,
                    Margin = new Thickness(4, 12, 4, 0)
                });
                return;
            }

            Dictionary<string, int> procCounts = new Dictionary<string, int>();
            foreach (GameProfile p in _settings.Profiles)
            {
                string key = p.CleanProcessKey;
                if (string.IsNullOrEmpty(key)) continue;
                int cnt;
                procCounts.TryGetValue(key, out cnt);
                procCounts[key] = cnt + 1;
            }

            foreach (GameProfile profile in _settings.Profiles)
            {
                GameProfile captured = profile;
                bool isSelected = _selectedProfile != null && _selectedProfile.Id == captured.Id;

                Border item = new Border
                {
                    Background = isSelected ? Theme.BgHover : System.Windows.Media.Brushes.Transparent,
                    BorderBrush = isSelected ? Theme.BrushFromHex("#55FF6B1A") : System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(9, 7.5, 9, 7.5),
                    Margin = new Thickness(0, 0, 0, 4),
                    Cursor = Cursors.Hand
                };

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Compact orange/slate active indicator dot (clickable)
                Border dotBtn = new Border
                {
                    Width = 14,
                    Height = 14,
                    CornerRadius = new CornerRadius(7),
                    Background = captured.Enabled ? Theme.AccentOrangeSoftBg : Theme.BgInput,
                    BorderBrush = captured.Enabled ? Theme.AccentOrange : Theme.BorderSubtle,
                    BorderThickness = new Thickness(1.5),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = "Включить / отключить пресет"
                };
                if (captured.Enabled)
                {
                    dotBtn.Child = new Ellipse
                    {
                        Width = 6,
                        Height = 6,
                        Fill = Theme.AccentOrange,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                dotBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    ActivateProfile(captured, !captured.Enabled);
                };
                Grid.SetColumn(dotBtn, 0);
                row.Children.Add(dotBtn);

                StackPanel textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                textStack.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrEmpty(captured.Name) ? captured.ProcessName : captured.Name,
                    FontSize = 12.5,
                    FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = captured.Enabled ? Theme.TextPrimary : Theme.TextSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                int siblingCount = 0;
                procCounts.TryGetValue(captured.CleanProcessKey, out siblingCount);
                string subText = siblingCount > 1
                    ? string.Format("{0}.exe · {1} прес.", captured.ProcessName, siblingCount)
                    : captured.ProcessName + ".exe";

                textStack.Children.Add(new TextBlock
                {
                    Text = subText,
                    FontSize = 10.5,
                    Foreground = Theme.TextMuted,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                Grid.SetColumn(textStack, 1);
                row.Children.Add(textStack);

                TextBlock valTag = new TextBlock
                {
                    Text = FormatPrimaryNativeBoost(captured.BoostPercent),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = captured.Enabled ? Theme.AccentOrangeLight : Theme.TextMuted,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(6, 0, 0, 0)
                };
                Grid.SetColumn(valTag, 2);
                row.Children.Add(valTag);

                item.Child = row;
                item.MouseLeftButtonDown += delegate
                {
                    bool changed = _selectedProfile == null || _selectedProfile.Id != captured.Id;
                    _selectedProfile = captured;
                    RefreshProfileList();
                    RefreshProfileEditor();
                    if (changed)
                    {
                        Theme.AnimateFadeOnly(_profileEditorHost, 0.3, 135);
                    }
                };

                _profileListPanel.Children.Add(item);
            }
        }

        private void RefreshProfileEditor()
        {
            if (_selectedProfile == null)
            {
                _profileEditorHost.Content = new TextBlock
                {
                    Text = "Выберите профиль слева или добавьте игру.",
                    Foreground = Theme.TextMuted,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                return;
            }

            GameProfile profile = _selectedProfile;

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel stack = new StackPanel();

            // 1. Name + Process inline row
            Grid metaGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(165) });

            StackPanel nameCol = new StackPanel();
            nameCol.Children.Add(new TextBlock { Text = "Название пресета", FontSize = 11, Foreground = Theme.TextMuted, Margin = new Thickness(0, 0, 0, 4) });
            TextBox nameBox = Theme.CreateTextBox(profile.Name);
            nameBox.TextChanged += delegate
            {
                profile.Name = nameBox.Text;
                _settings.Save();
                RefreshProfileList();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
            };
            nameCol.Children.Add(nameBox);
            Grid.SetColumn(nameCol, 0);
            metaGrid.Children.Add(nameCol);

            StackPanel procCol = new StackPanel();
            procCol.Children.Add(new TextBlock { Text = "Процесс (.exe)", FontSize = 11, Foreground = Theme.TextMuted, Margin = new Thickness(0, 0, 0, 4) });
            TextBox procBox = Theme.CreateTextBox(profile.ProcessName);
            procBox.TextChanged += delegate
            {
                profile.ProcessName = procBox.Text.Trim();
                _settings.Save();
                RefreshProfileList();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
            };
            procCol.Children.Add(procBox);
            Grid.SetColumn(procCol, 2);
            metaGrid.Children.Add(procCol);

            stack.Children.Add(metaGrid);

            // 2. Four orange glass sliders with editable numeric inputs
            Slider vibSlider = AddSliderRow(stack, "Насыщенность", 0, 100, profile.BoostPercent,
                delegate(int v) { return FormatPrimaryNativeBoost(v); },
                delegate(string text, out int parsed) { return TryParsePrimaryNativeBoost(text, out parsed); },
                delegate(int v)
                {
                    profile.BoostPercent = v;
                    OnProfileColorEdited(profile);
                });

            Slider contrastSlider = AddSliderRow(stack, "Контраст", -50, 50, profile.Contrast,
                delegate(int v) { return FormatSigned(v); },
                delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                delegate(int v)
                {
                    profile.Contrast = v;
                    OnProfileColorEdited(profile);
                });

            Slider brightnessSlider = AddSliderRow(stack, "Яркость", -50, 50, profile.Brightness,
                delegate(int v) { return FormatSigned(v); },
                delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                delegate(int v)
                {
                    profile.Brightness = v;
                    OnProfileColorEdited(profile);
                });

            Slider gammaSlider = AddSliderRow(stack, "Гамма", 50, 200, profile.GammaPercent,
                delegate(int v) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00}", v / 100.0); },
                delegate(string text, out int parsed) { return TryParseGammaPercent(text, out parsed); },
                delegate(int v)
                {
                    profile.GammaPercent = v;
                    OnProfileColorEdited(profile);
                });

            stack.Children.Add(new Border { Height = 1, Background = Theme.BorderSubtle, Margin = new Thickness(0, 8, 0, 14) });

            // 3. Pill Toggle Switches
            WrapPanel checksRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };

            CheckBox onlyGameMonCb = Theme.CreateToggleSwitch("Только монитор игры", profile.ApplyOnlyOnGameMonitor);
            onlyGameMonCb.IsEnabled = !profile.UsePerMonitorOverrides;
            onlyGameMonCb.Margin = new Thickness(0, 0, 20, 6);
            onlyGameMonCb.Click += delegate
            {
                profile.ApplyOnlyOnGameMonitor = onlyGameMonCb.IsChecked == true;
                _settings.Save();
                _monitorService.EvaluateNow(true);
            };
            checksRow.Children.Add(onlyGameMonCb);

            CheckBox perMonCb = Theme.CreateToggleSwitch("По мониторам", profile.UsePerMonitorOverrides);
            perMonCb.Margin = new Thickness(0, 0, 0, 6);
            perMonCb.Click += delegate
            {
                profile.UsePerMonitorOverrides = perMonCb.IsChecked == true;
                _settings.Save();
                _monitorService.EvaluateNow(true);
                RefreshProfileEditor();
            };
            checksRow.Children.Add(perMonCb);
            stack.Children.Add(checksRow);

            // Optional per-monitor overrides
            if (profile.UsePerMonitorOverrides)
            {
                Border ovBox = new Border
                {
                    Background = Theme.BgInput,
                    BorderBrush = Theme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(11),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 14)
                };
                StackPanel ovPanel = new StackPanel();
                foreach (DisplayDevice dev in _vibranceManager.Displays)
                {
                    DisplayDevice cDev = dev;
                    MonitorOverride ov = GetOrCreateOverride(profile, cDev.DeviceName, profile);

                    Grid og = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                    og.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
                    og.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    og.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                    og.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

                    CheckBox mCb = Theme.CreateToggleSwitch(cDev.DeviceName.Replace(@"\\.\", ""), ov.Enabled);
                    mCb.FontSize = 12;
                    mCb.Click += delegate
                    {
                        ov.Enabled = mCb.IsChecked == true;
                        _settings.Save();
                        _monitorService.EvaluateNow(true);
                    };
                    Grid.SetColumn(mCb, 0);
                    og.Children.Add(mCb);

                    TextBox mInput = Theme.CreateNumericBox(cDev.FormatNativeValue(ov.BoostPercent));
                    mInput.Foreground = Theme.AccentOrangeLight;
                    Slider mSlider = Theme.CreateSlider(0, 100, ov.BoostPercent);
                    bool syncingOv = false;

                    mSlider.ValueChanged += delegate
                    {
                        if (syncingOv) return;
                        int val = (int)Math.Round(mSlider.Value);
                        ov.BoostPercent = val;
                        ov.Contrast = profile.Contrast;
                        ov.Brightness = profile.Brightness;
                        ov.GammaPercent = profile.GammaPercent;
                        syncingOv = true;
                        mInput.Text = cDev.FormatNativeValue(val);
                        syncingOv = false;
                        _settings.Save();
                        _monitorService.EvaluateNow(true);
                    };

                    Action commitOvInput = delegate
                    {
                        if (syncingOv) return;
                        int parsed;
                        if (TryParseDeviceNativeBoost(cDev, mInput.Text, out parsed))
                        {
                            mSlider.Value = parsed;
                        }
                        syncingOv = true;
                        mInput.Text = cDev.FormatNativeValue((int)Math.Round(mSlider.Value));
                        syncingOv = false;
                    };

                    mInput.LostFocus += delegate { commitOvInput(); };
                    mInput.KeyDown += delegate(object sender, KeyEventArgs e)
                    {
                        if (e.Key == Key.Enter)
                        {
                            commitOvInput();
                            Keyboard.ClearFocus();
                            e.Handled = true;
                        }
                    };

                    Grid.SetColumn(mSlider, 1);
                    Grid.SetColumn(mInput, 3);
                    og.Children.Add(mSlider);
                    og.Children.Add(mInput);
                    ovPanel.Children.Add(og);
                }
                ovBox.Child = ovPanel;
                stack.Children.Add(ovBox);
            }

            // 4. Clean Glass Action Row
            Grid actionsRow = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            actionsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            WrapPanel leftActions = new WrapPanel { Orientation = Orientation.Horizontal };

            Button saveBtn = Theme.CreateButton("Сохранить", true);
            saveBtn.Margin = new Thickness(0, 0, 6, 6);
            saveBtn.Click += delegate
            {
                bool ok = _settings.Save();
                _monitorService.EvaluateNow(true);
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                FlashButtonFeedback(saveBtn, ok ? "Сохранено ✓" : "Ошибка", ok ? Theme.GreenBg : Theme.RedBg, ok ? Theme.GreenText : Theme.RedText, "Сохранить");
            };
            leftActions.Children.Add(saveBtn);

            Button testBtn = Theme.CreateButton("Тест 3с", false);
            testBtn.Margin = new Thickness(0, 0, 6, 6);
            testBtn.Click += delegate { StartPreviewTest(profile, testBtn); };
            leftActions.Children.Add(testBtn);

            Button exportBtn = Theme.CreateGhostButton("Экспорт", Theme.TextPrimary);
            exportBtn.ToolTip = "Сохранить этот профиль в .json файл";
            exportBtn.Margin = new Thickness(0, 0, 6, 6);
            exportBtn.Click += delegate { ExportSingleProfileDialog(profile); };
            leftActions.Children.Add(exportBtn);

            Button dupBtn = Theme.CreateGhostButton("+ Копия", Theme.AccentOrangeLight);
            dupBtn.ToolTip = "Создать ещё один профиль для этой же игры";
            dupBtn.Margin = new Thickness(0, 0, 6, 6);
            dupBtn.Click += delegate { DuplicateProfile(profile); };
            leftActions.Children.Add(dupBtn);

            Button resetBtn = Theme.CreateGhostButton("Сброс", Theme.TextSecondary);
            resetBtn.Margin = new Thickness(0, 0, 6, 6);
            resetBtn.Click += delegate
            {
                vibSlider.Value = 0;
                contrastSlider.Value = 0;
                brightnessSlider.Value = 0;
                gammaSlider.Value = 100;
            };
            leftActions.Children.Add(resetBtn);

            Grid.SetColumn(leftActions, 0);
            actionsRow.Children.Add(leftActions);

            Button delBtn = Theme.CreateGhostButton("Удалить", Theme.RedText);
            delBtn.VerticalAlignment = VerticalAlignment.Top;
            delBtn.Click += delegate
            {
                _settings.Profiles.Remove(profile);
                _selectedProfile = _settings.Profiles.Count > 0 ? _settings.Profiles[0] : null;
                _settings.Save();
                _monitorService.EvaluateNow(true);
                RefreshProfileList();
                RefreshProfileEditor();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
            };
            Grid.SetColumn(delBtn, 1);
            actionsRow.Children.Add(delBtn);

            stack.Children.Add(actionsRow);

            scroll.Content = stack;
            _profileEditorHost.Content = scroll;
        }

        private delegate string ValueFormatter(int value);
        private delegate bool ValueParser(string text, out int parsedValue);
        private delegate void ValueChangedCallback(int value);

        private static Slider AddSliderRow(Panel parent, string label, int min, int max, int initial, ValueFormatter formatter, ValueParser parser, ValueChangedCallback onChanged)
        {
            Grid row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(112) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(lbl, 0);
            row.Children.Add(lbl);

            TextBox valInput = Theme.CreateNumericBox(formatter(initial));
            valInput.ToolTip = "Введите значение и нажмите Enter";
            Slider slider = Theme.CreateSlider(min, max, initial);
            bool syncing = false;

            slider.ValueChanged += delegate
            {
                if (syncing) return;
                int val = (int)Math.Round(slider.Value);
                syncing = true;
                valInput.Text = formatter(val);
                syncing = false;
                onChanged(val);
            };

            Action commitInput = delegate
            {
                if (syncing) return;
                int parsed;
                if (parser(valInput.Text, out parsed))
                {
                    if (parsed < min) parsed = min;
                    if (parsed > max) parsed = max;
                    slider.Value = parsed;
                }
                syncing = true;
                valInput.Text = formatter((int)Math.Round(slider.Value));
                syncing = false;
            };

            valInput.LostFocus += delegate { commitInput(); };
            valInput.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    commitInput();
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    syncing = true;
                    valInput.Text = formatter((int)Math.Round(slider.Value));
                    syncing = false;
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
            };

            Grid.SetColumn(slider, 1);
            Grid.SetColumn(valInput, 3);
            row.Children.Add(slider);
            row.Children.Add(valInput);

            parent.Children.Add(row);
            return slider;
        }

        private void OnProfileColorEdited(GameProfile profile)
        {
            _settings.Save();
            RefreshProfileList();
            if (_monitorService.CurrentActiveProfile != null && _monitorService.CurrentActiveProfile.Id == profile.Id)
            {
                _monitorService.EvaluateNow(true);
            }
        }

        public void ActivateProfile(GameProfile profile, bool enable)
        {
            if (profile == null) return;
            _settings.SetProfileEnabled(profile, enable);
            _settings.Save();
            _monitorService.EvaluateNow(true);
            RefreshProfileList();
            _trayService.RebuildProfilesMenu(_settings.Profiles);
        }

        private void DuplicateProfile(GameProfile source)
        {
            if (source == null) return;
            string baseName = string.IsNullOrEmpty(source.Name) ? source.ProcessName : source.Name;
            GameProfile copy = source.Duplicate(baseName + " (2)");
            int idx = _settings.Profiles.IndexOf(source);
            if (idx >= 0 && idx < _settings.Profiles.Count - 1)
            {
                _settings.Profiles.Insert(idx + 1, copy);
            }
            else
            {
                _settings.Profiles.Add(copy);
            }

            _selectedProfile = copy;
            _settings.Save();
            RefreshProfileList();
            RefreshProfileEditor();
            _trayService.RebuildProfilesMenu(_settings.Profiles);
        }

        private static MonitorOverride GetOrCreateOverride(GameProfile profile, string deviceName, GameProfile defaults)
        {
            foreach (MonitorOverride ov in profile.MonitorOverrides)
            {
                if (string.Equals(ov.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return ov;
                }
            }

            MonitorOverride created = new MonitorOverride();
            created.DeviceName = deviceName;
            created.Enabled = true;
            created.BoostPercent = defaults.BoostPercent;
            created.Contrast = defaults.Contrast;
            created.Brightness = defaults.Brightness;
            created.GammaPercent = defaults.GammaPercent;
            profile.MonitorOverrides.Add(created);
            return created;
        }

        private void StartPreviewTest(GameProfile profile, Button testBtn)
        {
            StopPreviewTest();

            _activeTestButton = testBtn;
            _activeTestButton.Content = "Тест...";
            _activeTestButton.IsEnabled = false;

            _monitorService.SetPreviewMode(true);
            string previewMonitor = string.Empty;
            if (profile.ApplyOnlyOnGameMonitor && _vibranceManager.Displays.Count > 0)
            {
                previewMonitor = _vibranceManager.Displays[0].DeviceName;
            }
            _monitorService.ApplyProfileLevels(profile, previewMonitor, true);

            _previewTimer = new DispatcherTimer();
            _previewTimer.Interval = TimeSpan.FromSeconds(3);
            _previewTimer.Tick += delegate { StopPreviewTest(); };
            _previewTimer.Start();
        }

        private void StopPreviewTest()
        {
            if (_previewTimer != null)
            {
                _previewTimer.Stop();
                _previewTimer = null;
            }
            if (_activeTestButton != null)
            {
                _activeTestButton.Content = "Тест 3с";
                _activeTestButton.IsEnabled = true;
                _activeTestButton = null;
            }
            _monitorService.SetPreviewMode(false);
        }

        private void AddProfileFromExe()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "Выберите .exe игры";
            dlg.Filter = "Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
            if (dlg.ShowDialog(this) == true)
            {
                string fullPath = dlg.FileName;
                string procName = System.IO.Path.GetFileNameWithoutExtension(fullPath);

                GameProfile p = new GameProfile();
                p.Name = procName;
                p.ProcessName = procName;
                p.ExecutablePath = fullPath;
                p.BoostPercent = 100;
                p.ApplyOnlyOnGameMonitor = true;

                _settings.Profiles.Add(p);
                _settings.SetProfileEnabled(p, true);
                _selectedProfile = p;
                _settings.Save();
                RefreshProfileList();
                RefreshProfileEditor();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                _monitorService.EvaluateNow(true);
            }
        }

        private void AddProfileFromRunning()
        {
            ProcessPickerWindow picker = new ProcessPickerWindow();
            picker.Owner = this;
            if (picker.ShowDialog() == true && picker.SelectedApp != null)
            {
                RunningAppInfo app = picker.SelectedApp;

                GameProfile p = new GameProfile();
                p.Name = string.IsNullOrEmpty(app.WindowTitle) ? app.ProcessName : app.WindowTitle;
                p.ProcessName = app.ProcessName;
                p.ExecutablePath = app.ExecutablePath ?? string.Empty;
                p.BoostPercent = 100;
                p.ApplyOnlyOnGameMonitor = true;

                _settings.Profiles.Add(p);
                _settings.SetProfileEnabled(p, true);
                _selectedProfile = p;
                _settings.Save();
                RefreshProfileList();
                RefreshProfileEditor();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                _monitorService.EvaluateNow(true);
            }
        }

        // ==================== TAB 2: MONITORS ====================

        private UIElement BuildMonitorsView()
        {
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid top = new Grid { Margin = new Thickness(2, 0, 2, 12) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _gpuBackendLabel = new TextBlock
            {
                Text = "Мониторы · " + _vibranceManager.GetBackendStatusText(),
                Foreground = Theme.TextPrimary,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_gpuBackendLabel, 0);
            top.Children.Add(_gpuBackendLabel);

            Button refreshBtn = Theme.CreateButton("Обновить", false);
            refreshBtn.Click += delegate { RefreshDisplays(); };
            Grid.SetColumn(refreshBtn, 1);
            top.Children.Add(refreshBtn);

            Grid.SetRow(top, 0);
            grid.Children.Add(top);

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _monitorsListPanel = new StackPanel();
            scroll.Content = _monitorsListPanel;

            Grid.SetRow(scroll, 1);
            grid.Children.Add(scroll);

            return grid;
        }

        private void RefreshMonitorsList()
        {
            _monitorsListPanel.Children.Clear();
            if (_gpuBackendLabel != null)
            {
                _gpuBackendLabel.Text = "Мониторы · " + _vibranceManager.GetBackendStatusText();
            }
            if (_sidebarGpuText != null)
            {
                _sidebarGpuText.Text = _vibranceManager.GetBackendStatusText();
            }

            foreach (DisplayDevice dev in _vibranceManager.Displays)
            {
                DisplayDevice cDev = dev;
                MonitorSetting ms = _monitorService.GetOrCreateMonitorSetting(cDev);

                StackPanel block = new StackPanel();

                Grid header = new Grid { Margin = new Thickness(0, 0, 0, 12) };
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel info = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = cDev.DeviceName.Replace(@"\\.\", "") + (cDev.IsPrimary ? "  (Основной)" : ""),
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.TextPrimary,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                System.Windows.Media.Brush vFg = cDev.Vendor == GpuVendor.Nvidia
                    ? Theme.NvidiaGreen
                    : (cDev.Vendor == GpuVendor.Amd ? Theme.AmdRed : Theme.TextSecondary);
                info.Children.Add(Theme.CreateBadge(cDev.VendorLabel, Theme.BgCardAlt, vFg));

                if (!string.IsNullOrEmpty(cDev.ResolutionText))
                {
                    info.Children.Add(new TextBlock
                    {
                        Text = cDev.ResolutionText,
                        FontSize = 11.5,
                        Foreground = Theme.TextMuted,
                        Margin = new Thickness(8, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }

                Grid.SetColumn(info, 0);
                header.Children.Add(info);

                StackPanel rightHead = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                CheckBox manageCb = Theme.CreateToggleSwitch("Управлять", ms.Enabled);
                manageCb.Margin = new Thickness(0, 0, 12, 0);
                manageCb.Click += delegate
                {
                    ms.Enabled = manageCb.IsChecked == true;
                    _settings.Save();
                    _monitorService.EvaluateNow(true);
                };
                rightHead.Children.Add(manageCb);

                Slider sVib = null, sCon = null, sBri = null, sGam = null;

                Button resetBtn = Theme.CreateGhostButton("Сброс", Theme.TextSecondary);
                resetBtn.Padding = new Thickness(9, 3.5, 9, 3.5);
                resetBtn.FontSize = 11.5;
                resetBtn.Click += delegate
                {
                    if (sVib != null) sVib.Value = 0;
                    if (sCon != null) sCon.Value = 0;
                    if (sBri != null) sBri.Value = 0;
                    if (sGam != null) sGam.Value = 100;
                };
                rightHead.Children.Add(resetBtn);

                Grid.SetColumn(rightHead, 1);
                header.Children.Add(rightHead);
                block.Children.Add(header);

                Action applyDesktopIfIdle = delegate
                {
                    _settings.Save();
                    if (_monitorService.CurrentActiveProfile == null && ms.Enabled)
                    {
                        _vibranceManager.ApplyColorProfile(cDev, ms.DesktopBoostPercent, ms.DesktopContrast, ms.DesktopBrightness, ms.DesktopGammaPercent, true);
                    }
                };

                sVib = AddSliderRow(block, "Насыщенность", 0, 100, ms.DesktopBoostPercent,
                    delegate(int v) { return cDev.FormatNativeValue(v); },
                    delegate(string text, out int parsed) { return TryParseDeviceNativeBoost(cDev, text, out parsed); },
                    delegate(int v) { ms.DesktopBoostPercent = v; applyDesktopIfIdle(); });

                sCon = AddSliderRow(block, "Контраст", -50, 50, ms.DesktopContrast,
                    delegate(int v) { return FormatSigned(v); },
                    delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                    delegate(int v) { ms.DesktopContrast = v; applyDesktopIfIdle(); });

                sBri = AddSliderRow(block, "Яркость", -50, 50, ms.DesktopBrightness,
                    delegate(int v) { return FormatSigned(v); },
                    delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                    delegate(int v) { ms.DesktopBrightness = v; applyDesktopIfIdle(); });

                sGam = AddSliderRow(block, "Гамма", 50, 200, ms.DesktopGammaPercent,
                    delegate(int v) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00}", v / 100.0); },
                    delegate(string text, out int parsed) { return TryParseGammaPercent(text, out parsed); },
                    delegate(int v) { ms.DesktopGammaPercent = v; applyDesktopIfIdle(); });

                Border card = new Border
                {
                    Background = Theme.BgCard,
                    BorderBrush = Theme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(16, 14, 16, 6),
                    Margin = new Thickness(0, 0, 0, 12),
                    Child = block
                };
                _monitorsListPanel.Children.Add(card);
            }
        }

        // ==================== TAB 3: SETTINGS ====================

        private UIElement BuildSettingsView()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel root = new StackPanel();

            root.Children.Add(new TextBlock
            {
                Text = "Настройки приложения",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(2, 0, 0, 12)
            });

            _settings.AutoStartWithWindows = AutoStartService.IsEnabled();

            StackPanel togglesCardStack = new StackPanel();

            AddSettingRow(togglesCardStack, "Автозапуск вместе с Windows", _settings.AutoStartWithWindows, true, delegate(bool val)
            {
                if (AutoStartService.SetEnabled(val))
                {
                    _settings.AutoStartWithWindows = val;
                    _settings.Save();
                }
            });

            AddSettingRow(togglesCardStack, "Запускать свёрнутым в системный трей", _settings.StartMinimized, true, delegate(bool val)
            {
                _settings.StartMinimized = val;
                _settings.Save();
            });

            AddSettingRow(togglesCardStack, "Сворачивать в трей при закрытии окна", _settings.MinimizeToTray, true, delegate(bool val)
            {
                _settings.MinimizeToTray = val;
                _settings.Save();
            });

            AddSettingRow(togglesCardStack, "Восстанавливать рабочий стол при выходе", _settings.RestoreDesktopOnExit, true, delegate(bool val)
            {
                _settings.RestoreDesktopOnExit = val;
                _settings.Save();
            });

            AddSettingRow(togglesCardStack, "Не сбрасывать при Alt+Tab, пока игра запущена", _settings.KeepVibranceOnAltTab, false, delegate(bool val)
            {
                _settings.KeepVibranceOnAltTab = val;
                _settings.Save();
                _monitorService.EvaluateNow(true);
            });

            Border togglesCard = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 4, 16, 4),
                Margin = new Thickness(0, 0, 0, 14),
                Child = togglesCardStack
            };
            root.Children.Add(togglesCard);

            // Backup & Config Card
            StackPanel cfgStack = new StackPanel();
            WrapPanel cfgRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };

            Button exportAllBtn = Theme.CreateButton("Экспорт всех профилей", true);
            exportAllBtn.Margin = new Thickness(0, 0, 8, 6);
            exportAllBtn.Click += delegate { ExportAllProfilesDialog(); };
            cfgRow.Children.Add(exportAllBtn);

            Button importAllBtn = Theme.CreateButton("Импорт из .json", false);
            importAllBtn.Margin = new Thickness(0, 0, 8, 6);
            importAllBtn.Click += delegate { ImportProfilesFromFileDialog(); };
            cfgRow.Children.Add(importAllBtn);

            Button openFolderBtn = Theme.CreateGhostButton("Папка настроек", Theme.TextSecondary);
            openFolderBtn.Margin = new Thickness(0, 0, 0, 6);
            openFolderBtn.Click += delegate
            {
                try
                {
                    if (!Directory.Exists(AppSettings.SettingsDirectory)) Directory.CreateDirectory(AppSettings.SettingsDirectory);
                    Process.Start("explorer.exe", AppSettings.SettingsDirectory);
                }
                catch
                {
                }
            };
            cfgRow.Children.Add(openFolderBtn);
            cfgStack.Children.Add(cfgRow);

            cfgStack.Children.Add(new TextBlock
            {
                Text = AppSettings.SettingsFilePath,
                FontSize = 11,
                Foreground = Theme.TextMuted
            });

            Border cfgCard = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 14, 16, 12),
                Child = cfgStack
            };
            root.Children.Add(cfgCard);

            scroll.Content = root;
            return scroll;
        }

        private static void AddSettingRow(Panel parent, string label, bool initial, bool withDivider, Action<bool> onChanged)
        {
            Grid row = new Grid { Margin = new Thickness(0, 10, 0, 10) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(lbl, 0);
            row.Children.Add(lbl);

            CheckBox sw = Theme.CreateToggleSwitch(string.Empty, initial);
            sw.Click += delegate { onChanged(sw.IsChecked == true); };
            Grid.SetColumn(sw, 1);
            row.Children.Add(sw);

            parent.Children.Add(row);

            if (withDivider)
            {
                parent.Children.Add(new Border { Height = 1, Background = Theme.BorderSubtle });
            }
        }

        // ==================== ACTIONS & STATE ====================

        public void ToggleMonitoring()
        {
            _settings.IsMonitoringEnabled = !_settings.IsMonitoringEnabled;
            _settings.Save();
            if (_masterToggleSwitch != null)
            {
                _masterToggleSwitch.IsChecked = _settings.IsMonitoringEnabled;
            }
            _monitorService.EvaluateNow(true);
        }

        public void RefreshDisplays()
        {
            _vibranceManager.RefreshDisplays();
            RefreshMonitorsList();
            RefreshProfileEditor();
            _monitorService.EvaluateNow(true);
        }

        public void ShowAndActivate()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
            Theme.AnimateFadeOnly(this, 0.0, 160);
        }

        public void ExitApplication()
        {
            StopPreviewTest();
            _allowClose = true;
            Close();
        }

        private void OnMonitorStateChanged(object sender, MonitorStateChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                string status;
                if (e.IsPaused)
                {
                    _statusDot.Fill = Theme.AmberText;
                    _statusLabel.Text = "Пауза";
                    _statusLabel.Foreground = Theme.AmberText;
                    status = "Пауза";
                }
                else if (e.ActiveProfile != null)
                {
                    string name = string.IsNullOrEmpty(e.ActiveProfile.Name) ? e.ActiveProfile.ProcessName : e.ActiveProfile.Name;
                    _statusDot.Fill = Theme.AccentOrange;
                    _statusLabel.Text = name;
                    _statusLabel.Foreground = Theme.AccentOrangeLight;
                    status = name;
                }
                else
                {
                    _statusDot.Fill = Theme.TextMuted;
                    _statusLabel.Text = "Рабочий стол";
                    _statusLabel.Foreground = Theme.TextSecondary;
                    status = "Рабочий стол";
                }

                _trayService.UpdateStatus(status, _settings.IsMonitoringEnabled);
            }));
        }

        private string FormatPrimaryNativeBoost(int boostPercent)
        {
            if (_vibranceManager.Displays.Count > 0)
            {
                return _vibranceManager.Displays[0].FormatNativeValue(boostPercent);
            }
            return string.Format("{0}%", 50 + (int)Math.Round(boostPercent * 0.5));
        }

        private static void FlashButtonFeedback(Button btn, string tempText, System.Windows.Media.Brush tempBg, System.Windows.Media.Brush tempFg, string restoreText)
        {
            System.Windows.Media.Brush origBg = btn.Background;
            System.Windows.Media.Brush origFg = btn.Foreground;
            System.Windows.Media.Brush origBorder = btn.BorderBrush;

            btn.Content = tempText;
            btn.Background = tempBg;
            btn.Foreground = tempFg;
            btn.BorderBrush = tempFg;

            DispatcherTimer t = new DispatcherTimer();
            t.Interval = TimeSpan.FromMilliseconds(1400);
            t.Tick += delegate
            {
                t.Stop();
                btn.Content = restoreText;
                btn.Background = origBg;
                btn.Foreground = origFg;
                btn.BorderBrush = origBorder;
            };
            t.Start();
        }

        private void ExportSingleProfileDialog(GameProfile profile)
        {
            if (profile == null) return;
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "Сохранить профиль в файл";
            dlg.Filter = "Профиль VibranceMaster (*.json)|*.json";
            string safeName = string.IsNullOrEmpty(profile.Name) ? profile.ProcessName : profile.Name;
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                safeName = safeName.Replace(c, '_');
            }
            dlg.FileName = safeName + ".json";

            if (dlg.ShowDialog(this) == true)
            {
                if (AppSettings.ExportSingleProfile(profile, dlg.FileName))
                {
                    MessageBox.Show("Профиль сохранён:\n" + dlg.FileName, "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void ExportAllProfilesDialog()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "Экспорт всех профилей и настроек";
            dlg.Filter = "Конфигурация VibranceMaster (*.json)|*.json";
            dlg.FileName = "vibrancemaster_backup.json";

            if (dlg.ShowDialog(this) == true)
            {
                if (_settings.ExportAllProfiles(dlg.FileName))
                {
                    MessageBox.Show("Все профили экспортированы:\n" + dlg.FileName, "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void ImportProfilesFromFileDialog()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "Импорт профиля или резервной копии (.json)";
            dlg.Filter = "Файлы профилей (*.json)|*.json|Все файлы (*.*)|*.*";

            if (dlg.ShowDialog(this) == true)
            {
                List<GameProfile> imported = AppSettings.ImportProfilesFromFile(dlg.FileName);
                if (imported.Count == 0)
                {
                    MessageBox.Show("Не удалось найти профили в выбранном файле.", "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (GameProfile p in imported)
                {
                    p.Enabled = false;
                    _settings.Profiles.Add(p);
                }

                _selectedProfile = imported[0];
                _settings.Save();
                RefreshProfileList();
                RefreshProfileEditor();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                SwitchTab(0);
            }
        }

        private bool TryParsePrimaryNativeBoost(string text, out int boostPercent)
        {
            if (_vibranceManager.Displays.Count > 0)
            {
                return TryParseDeviceNativeBoost(_vibranceManager.Displays[0], text, out boostPercent);
            }
            return TryParseNvidiaBoost(text, out boostPercent);
        }

        private static bool TryParseDeviceNativeBoost(DisplayDevice dev, string text, out int boostPercent)
        {
            boostPercent = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            string clean = text.Trim().Replace("%", "").Replace(',', '.');
            double val;
            if (!double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
            {
                return false;
            }

            if (dev != null && dev.Vendor == GpuVendor.Amd)
            {
                int boost = (int)Math.Round(val - 100.0);
                if (boost < 0) boost = 0;
                if (boost > 100) boost = 100;
                boostPercent = boost;
                return true;
            }

            return TryParseNvidiaBoost(clean, out boostPercent);
        }

        private static bool TryParseNvidiaBoost(string text, out int boostPercent)
        {
            boostPercent = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string clean = text.Trim().Replace("%", "").Replace(',', '.');
            double val;
            if (!double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
            {
                return false;
            }
            int boost = (int)Math.Round((val - 50.0) * 2.0);
            if (boost < 0) boost = 0;
            if (boost > 100) boost = 100;
            boostPercent = boost;
            return true;
        }

        private static bool TryParseSignedInt(string text, int min, int max, out int result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string clean = text.Trim().Replace("+", "").Replace(',', '.');
            double val;
            if (!double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
            {
                return false;
            }
            int r = (int)Math.Round(val);
            if (r < min) r = min;
            if (r > max) r = max;
            result = r;
            return true;
        }

        private static bool TryParseGammaPercent(string text, out int gammaPercent)
        {
            gammaPercent = 100;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string clean = text.Trim().Replace("%", "").Replace(',', '.');
            double val;
            if (!double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
            {
                return false;
            }
            int pct = val <= 5.0 ? (int)Math.Round(val * 100.0) : (int)Math.Round(val);
            if (pct < 50) pct = 50;
            if (pct > 200) pct = 200;
            gammaPercent = pct;
            return true;
        }

        private static string FormatSigned(int v)
        {
            if (v > 0) return "+" + v.ToString();
            return v.ToString();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowClose && _settings.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                if (!_shownTrayTipOnce)
                {
                    _shownTrayTipOnce = true;
                    _trayService.ShowBalloon("VibranceMaster", "Свёрнуто в системный трей.");
                }
                return;
            }

            StopPreviewTest();
            _monitorService.Stop();
            if (_settings.RestoreDesktopOnExit)
            {
                _monitorService.ApplyDesktopLevels(true);
                _vibranceManager.RestoreOriginalGamma();
            }
            _settings.Save();
            _trayService.Dispose();
            _vibranceManager.Dispose();
        }
    }
}
