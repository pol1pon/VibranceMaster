using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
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

        // Window Chrome & TitleBar
        private Border _windowRootBorder;
        private ImageSource _appIconSource;
        private Border _titleStatusBadge;
        private Ellipse _titleStatusDot;
        private TextBlock _titleStatusText;
        private Border _titleUpdateBadge;
        private TextBlock _titleUpdateText;
        private Button _maxRestoreBtn;

        // Left Sidebar
        private Border[] _navButtons;
        private Border[] _navIndicators;
        private UIElement[] _navIcons;
        private TextBlock[] _navLabels;
        private Border _sidebarDivider;
        private TextBlock _sidebarContextHeader;
        private ScrollViewer _sidebarListScroll;
        private StackPanel _sidebarListPanel;
        private Border _sidebarUpdateBanner;
        private TextBlock _sidebarUpdateTitle;
        private TextBlock _sidebarUpdateSub;
        private Button _sidebarBottomBtn;
        private TextBlock _sidebarVersionLabel;
        private int _activeTabIndex;

        // Update Checker State
        private bool _updateCheckStarted;
        private string _availableUpdateTag;
        private string _availableUpdateUrl;

        // Main Content Views
        private ContentControl _profilesViewHost;
        private ContentControl _monitorsViewHost;
        private ContentControl _settingsViewHost;
        private int _tabTransitionGeneration;

        // Profiles State
        private GameProfile _selectedProfile;
        private DispatcherTimer _previewTimer;
        private Button _activeTestButton;
        private string _activeTestRestoreText;

        // Monitors State
        private int _selectedMonitorIndex;
        private MonitorSetting _monitorRevertSnapshot;
        private readonly List<IdentifyOverlayWindow> _identifyWindows = new List<IdentifyOverlayWindow>();
        private DispatcherTimer _identifyTimer;

        // Settings State
        private Border _settingsServiceBadge;
        private TextBlock _settingsServiceText;

        private bool _allowClose;
        private bool _shownTrayTipOnce;

        public MainWindow(VibranceManager vibranceManager, AppSettings settings, WindowMonitorService monitorService, TrayIconService trayService)
        {
            _vibranceManager = vibranceManager;
            _settings = settings;
            _monitorService = monitorService;
            _trayService = trayService;

            Title = "VibranceMaster";
            Width = 980;
            Height = 660;
            MinWidth = 880;
            MinHeight = 580;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            Background = Theme.BgWindowBrush;
            Foreground = Theme.TextPrimary;
            Theme.ApplySmoothTypography(this);

            WindowChrome chrome = new WindowChrome();
            chrome.CaptionHeight = 38;
            chrome.ResizeBorderThickness = new Thickness(6);
            chrome.GlassFrameThickness = new Thickness(0);
            chrome.UseAeroCaptionButtons = false;
            chrome.CornerRadius = new CornerRadius(12);
            WindowChrome.SetWindowChrome(this, chrome);

            SourceInitialized += OnSourceInitialized;
            StateChanged += OnWindowStateChanged;
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;

            LoadWindowIcon();
            BuildLayout();

            _monitorService.StateChanged += OnMonitorStateChanged;

            if (_settings.Profiles.Count > 0)
            {
                _selectedProfile = _settings.Profiles[0];
            }

            _trayService.RebuildProfilesMenu(_settings.Profiles);
            SwitchTab(0);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            Theme.AnimateFadeOnly(this, 0.0, 220);
            if (!_updateCheckStarted)
            {
                _updateCheckStarted = true;
                UpdateCheckerService.CheckForUpdatesAsync(delegate(string latestTag, string releaseUrl)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _availableUpdateTag = latestTag;
                        _availableUpdateUrl = string.IsNullOrEmpty(releaseUrl) ? UpdateCheckerService.ReleasesUrl : releaseUrl;
                        UpdateNotificationVisuals();
                    }));
                });
            }
        }

        private void OpenReleasesPage()
        {
            try
            {
                string url = string.IsNullOrEmpty(_availableUpdateUrl) ? UpdateCheckerService.ReleasesUrl : _availableUpdateUrl;
                Process.Start(url);
            }
            catch
            {
            }
        }

        private void UpdateNotificationVisuals()
        {
            bool hasUpdate = !string.IsNullOrEmpty(_availableUpdateTag);
            if (_titleUpdateBadge != null && _titleUpdateText != null)
            {
                _titleUpdateText.Text = hasUpdate ? "↑ " + Loc.F("UpdateBadgeShort", _availableUpdateTag) : string.Empty;
                _titleUpdateBadge.Visibility = hasUpdate ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_sidebarUpdateBanner != null && _sidebarUpdateTitle != null && _sidebarUpdateSub != null)
            {
                _sidebarUpdateTitle.Text = hasUpdate ? "↑ " + Loc.F("UpdateAvailableTitle", _availableUpdateTag) : string.Empty;
                _sidebarUpdateSub.Text = Loc.T("UpdateAvailableSub");
                _sidebarUpdateBanner.Visibility = (hasUpdate && _activeTabIndex == 2) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ApplyLanguageLive()
        {
            BuildLayout();
            SwitchTab(_activeTabIndex);
            UpdateNotificationVisuals();
            _monitorService.EvaluateNow(false);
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

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (src != null)
                {
                    src.AddHook(WndProc);
                }
            }
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            if (_windowRootBorder == null) return;

            if (WindowState == WindowState.Maximized)
            {
                int framePx = GetSystemMetrics(SM_CXSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);
                double scaleX = 1.0;
                double scaleY = 1.0;
                try
                {
                    PresentationSource src = PresentationSource.FromVisual(this);
                    if (src != null && src.CompositionTarget != null)
                    {
                        scaleX = src.CompositionTarget.TransformFromDevice.M11;
                        scaleY = src.CompositionTarget.TransformFromDevice.M22;
                    }
                }
                catch
                {
                }
                double padX = framePx * scaleX;
                double padY = framePx * scaleY;
                _windowRootBorder.BorderThickness = new Thickness(0);
                _windowRootBorder.Padding = new Thickness(padX, padY, padX, padY);
            }
            else
            {
                _windowRootBorder.BorderThickness = new Thickness(1);
                _windowRootBorder.Padding = new Thickness(0);
            }
        }

        private void BuildLayout()
        {
            Grid shell = new Grid();
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 1. Custom TitleBar (38px, #13161F)
            Border titleBar = BuildTitleBar();
            Grid.SetRow(titleBar, 0);
            shell.Children.Add(titleBar);

            // 2. Main Body (Sidebar 220px + Content *)
            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            body.Children.Add(sidebar);

            Grid contentHost = new Grid();
            contentHost.Background = Theme.BgWindow;
            _profilesViewHost = new ContentControl { Visibility = Visibility.Collapsed };
            _monitorsViewHost = new ContentControl { Visibility = Visibility.Collapsed };
            _settingsViewHost = new ContentControl { Visibility = Visibility.Collapsed };
            contentHost.Children.Add(_profilesViewHost);
            contentHost.Children.Add(_monitorsViewHost);
            contentHost.Children.Add(_settingsViewHost);

            Grid.SetColumn(contentHost, 1);
            body.Children.Add(contentHost);

            Grid.SetRow(body, 1);
            shell.Children.Add(body);

            _windowRootBorder = new Border
            {
                Background = Theme.BgWindow,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(WindowState == WindowState.Maximized ? 7 : 1),
                SnapsToDevicePixels = false,
                Child = shell
            };

            Content = _windowRootBorder;
        }

        private Border BuildTitleBar()
        {
            Border bar = new Border
            {
                Background = Theme.BgTitleBar,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Left: Minimalist Title + Version + Divider + Status
            StackPanel left = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 0, 0)
            };

            left.Children.Add(new TextBlock
            {
                Text = "VibranceMaster",
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.BrushFromHex("#94A3B8"),
                VerticalAlignment = VerticalAlignment.Center
            });

            left.Children.Add(new TextBlock
            {
                Text = "v" + UpdateCheckerService.CurrentVersion,
                FontSize = 11.5,
                Foreground = Theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            });

            left.Children.Add(new Border
            {
                Width = 1,
                Height = 12,
                Background = Theme.BrushFromHex("#262D3E"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 12, 0)
            });

            StackPanel badgeContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _titleStatusDot = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = Theme.EmeraldText,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 6, 0)
            };
            _titleStatusText = new TextBlock
            {
                Text = _settings.IsMonitoringEnabled ? Loc.T("TitleStatusActive").Replace("● ", "") : Loc.T("TitleStatusPaused").Replace("● ", ""),
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.EmeraldText,
                VerticalAlignment = VerticalAlignment.Center
            };
            badgeContent.Children.Add(_titleStatusDot);
            badgeContent.Children.Add(_titleStatusText);

            _titleStatusBadge = new Border
            {
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(2, 2, 4, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Child = badgeContent
            };
            WindowChrome.SetIsHitTestVisibleInChrome(_titleStatusBadge, true);
            _titleStatusBadge.MouseLeftButtonDown += delegate { ToggleMonitoring(); };
            left.Children.Add(_titleStatusBadge);

            _titleUpdateText = new TextBlock
            {
                Text = string.Empty,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.AccentOrange,
                VerticalAlignment = VerticalAlignment.Center
            };
            _titleUpdateBadge = new Border
            {
                Background = Theme.AccentOrangeSoftBg,
                BorderBrush = Theme.BrushFromHex("#44FF6B1A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(9, 2.5, 9, 2.5),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = false,
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed,
                Child = _titleUpdateText
            };
            WindowChrome.SetIsHitTestVisibleInChrome(_titleUpdateBadge, true);
            _titleUpdateBadge.MouseLeftButtonDown += delegate { OpenReleasesPage(); };
            left.Children.Add(_titleUpdateBadge);

            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            // Right: Window buttons
            StackPanel right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            Button minBtn = Theme.CreateTitleBarButton("minimize", false);
            WindowChrome.SetIsHitTestVisibleInChrome(minBtn, true);
            minBtn.Click += delegate { WindowState = WindowState.Minimized; };
            right.Children.Add(minBtn);

            _maxRestoreBtn = Theme.CreateTitleBarButton("maximize", false);
            WindowChrome.SetIsHitTestVisibleInChrome(_maxRestoreBtn, true);
            _maxRestoreBtn.Click += delegate
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            };
            right.Children.Add(_maxRestoreBtn);

            Button closeBtn = Theme.CreateTitleBarButton("close", true);
            WindowChrome.SetIsHitTestVisibleInChrome(closeBtn, true);
            closeBtn.Click += delegate { Close(); };
            right.Children.Add(closeBtn);

            Grid.SetColumn(right, 1);
            g.Children.Add(right);

            bar.Child = g;
            UpdateTitleStatusBadge(null, !_settings.IsMonitoringEnabled);
            return bar;
        }

        private Border BuildSidebar()
        {
            Border sidebar = new Border
            {
                Background = Theme.BgSidebar,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0)
            };

            Grid sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Brand
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Nav tabs
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Contextual list
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom action

            // Brand header
            StackPanel brandRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(14, 16, 14, 16)
            };
            UIElement prismLogo = Theme.CreateAnimatedPrismLogo(38);
            if (prismLogo is FrameworkElement)
            {
                ((FrameworkElement)prismLogo).Margin = new Thickness(0, 0, 12, 0);
                ((FrameworkElement)prismLogo).VerticalAlignment = VerticalAlignment.Center;
            }
            brandRow.Children.Add(prismLogo);
            brandRow.Children.Add(new TextBlock
            {
                Text = "VibranceMaster",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(brandRow, 0);
            sideGrid.Children.Add(brandRow);

            // Navigation 3 tabs
            StackPanel navStack = new StackPanel { Margin = new Thickness(10, 0, 10, 8) };
            _navButtons = new Border[3];
            _navIndicators = new Border[3];
            _navIcons = new UIElement[3];
            _navLabels = new TextBlock[3];

            navStack.Children.Add(CreateNavItem(Loc.T("NavProfiles"), "profiles", 0));
            navStack.Children.Add(CreateNavItem(Loc.T("NavMonitors"), "monitors", 1));
            navStack.Children.Add(CreateNavItem(Loc.T("NavSettings"), "settings", 2));
            Grid.SetRow(navStack, 1);
            sideGrid.Children.Add(navStack);

            // Contextual Middle Section
            Grid contextHost = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            contextHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contextHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _sidebarDivider = new Border
            {
                Height = 1,
                Background = Theme.BorderSubtle,
                Margin = new Thickness(14, 0, 14, 12)
            };

            StackPanel contextTop = new StackPanel();
            contextTop.Children.Add(_sidebarDivider);

            _sidebarContextHeader = new TextBlock
            {
                Text = Loc.T("SidebarGamesHeader"),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextMuted,
                Margin = new Thickness(16, 0, 16, 8)
            };
            contextTop.Children.Add(_sidebarContextHeader);
            Grid.SetRow(contextTop, 0);
            contextHost.Children.Add(contextTop);

            Grid listAndInfo = new Grid();
            _sidebarListScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(10, 0, 10, 0)
            };
            _sidebarListScroll.Resources[typeof(ScrollBar)] = Theme.GetDarkScrollBarStyle();
            _sidebarListPanel = new StackPanel();
            _sidebarListScroll.Content = _sidebarListPanel;
            listAndInfo.Children.Add(_sidebarListScroll);

            Grid.SetRow(listAndInfo, 1);
            contextHost.Children.Add(listAndInfo);

            Grid.SetRow(contextHost, 2);
            sideGrid.Children.Add(contextHost);

            // Bottom Action Area (optional Update Banner + Action Button + subtle v1.1.2)
            Border bottomWrap = new Border
            {
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(12, 10, 12, 12)
            };
            StackPanel bottomStack = new StackPanel();

            StackPanel updInner = new StackPanel();
            _sidebarUpdateTitle = new TextBlock
            {
                Text = string.Empty,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.AccentOrange,
                TextWrapping = TextWrapping.Wrap
            };
            _sidebarUpdateSub = new TextBlock
            {
                Text = Loc.T("UpdateAvailableSub"),
                FontSize = 10.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            updInner.Children.Add(_sidebarUpdateTitle);
            updInner.Children.Add(_sidebarUpdateSub);

            _sidebarUpdateBanner = new Border
            {
                Background = Theme.AccentOrangeSoftBg,
                BorderBrush = Theme.BrushFromHex("#44FF6B1A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 10),
                SnapsToDevicePixels = false,
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed,
                Child = updInner
            };
            _sidebarUpdateBanner.MouseLeftButtonDown += delegate { OpenReleasesPage(); };
            bottomStack.Children.Add(_sidebarUpdateBanner);

            _sidebarBottomBtn = Theme.CreateButton(Loc.T("SidebarAddGame"), false);
            _sidebarBottomBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            Theme.AttachOrangeHoverGlow(_sidebarBottomBtn);
            _sidebarBottomBtn.Click += OnSidebarBottomButtonClick;
            bottomStack.Children.Add(_sidebarBottomBtn);

            _sidebarVersionLabel = new TextBlock
            {
                Text = "v" + UpdateCheckerService.CurrentVersion,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
                Visibility = Visibility.Collapsed
            };
            bottomStack.Children.Add(_sidebarVersionLabel);

            bottomWrap.Child = bottomStack;
            Grid.SetRow(bottomWrap, 3);
            sideGrid.Children.Add(bottomWrap);

            sidebar.Child = sideGrid;
            return sidebar;
        }

        private Border CreateNavItem(string title, string iconKey, int index)
        {
            Border item = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                BorderBrush = System.Windows.Media.Brushes.Transparent,
                Padding = new Thickness(0, 8, 8, 8),
                Margin = new Thickness(0, 0, 0, 4),
                Background = System.Windows.Media.Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border indicator = new Border
            {
                Width = 3,
                Height = 18,
                CornerRadius = new CornerRadius(0, 2, 2, 0),
                Background = Theme.AccentOrange,
                Margin = new Thickness(0, 0, 10, 0),
                Visibility = Visibility.Hidden
            };
            Grid.SetColumn(indicator, 0);
            g.Children.Add(indicator);

            UIElement iconEl = Theme.CreateNavIcon(iconKey, Theme.TextSecondary);
            if (iconEl is FrameworkElement)
            {
                ((FrameworkElement)iconEl).VerticalAlignment = VerticalAlignment.Center;
                ((FrameworkElement)iconEl).Margin = new Thickness(0, 0, 10, 0);
            }
            Grid.SetColumn(iconEl, 1);
            g.Children.Add(iconEl);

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
            item.MouseLeftButtonDown += delegate { SwitchTab(index); };

            _navButtons[index] = item;
            _navIndicators[index] = indicator;
            _navIcons[index] = iconEl;
            _navLabels[index] = textTb;

            return item;
        }


        private void OnSidebarBottomButtonClick(object sender, RoutedEventArgs e)
        {
            if (_activeTabIndex == 0)
            {
                AddProfileFromRunning();
            }
            else if (_activeTabIndex == 1)
            {
                RefreshDisplays();
            }
            else
            {
                try
                {
                    Process.Start("https://github.com/pol1pon/VibranceMaster");
                }
                catch
                {
                }
            }
        }

        private void SwitchTab(int index)
        {
            _tabTransitionGeneration++;
            int gen = _tabTransitionGeneration;

            ContentControl[] hosts = new ContentControl[] { _profilesViewHost, _monitorsViewHost, _settingsViewHost };
            ContentControl oldHost = null;
            for (int i = 0; i < hosts.Length; i++)
            {
                if (i != index && hosts[i].Visibility == Visibility.Visible)
                {
                    oldHost = hosts[i];
                }
            }
            ContentControl newHost = hosts[index];

            _activeTabIndex = index;

            for (int i = 0; i < 3; i++)
            {
                bool active = (i == index);
                _navButtons[i].Background = active ? Theme.AccentOrangeSoftBg : System.Windows.Media.Brushes.Transparent;
                _navButtons[i].BorderBrush = active ? Theme.BrushFromHex("#38FF6B1A") : System.Windows.Media.Brushes.Transparent;
                _navIndicators[i].Visibility = active ? Visibility.Visible : Visibility.Hidden;
                Theme.SetNavIconBrush(_navIcons[i], active ? Theme.AccentOrange : Theme.TextSecondary);
                _navLabels[i].Foreground = active ? Theme.AccentOrange : Theme.TextSecondary;
                _navLabels[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
            }

            for (int i = 0; i < hosts.Length; i++)
            {
                if (hosts[i] != oldHost && hosts[i] != newHost)
                {
                    hosts[i].BeginAnimation(UIElement.OpacityProperty, null);
                    hosts[i].Visibility = Visibility.Collapsed;
                }
            }

            newHost.BeginAnimation(UIElement.OpacityProperty, null);
            newHost.RenderTransform = null;
            newHost.IsHitTestVisible = true;

            bool animateTransition = (oldHost != null);
            newHost.Opacity = animateTransition ? 0.0 : 1.0;
            newHost.Visibility = Visibility.Visible;
            Panel.SetZIndex(newHost, 1);

            if (index == 0)
            {
                _sidebarDivider.Visibility = Visibility.Visible;
                _sidebarContextHeader.Visibility = Visibility.Visible;
                _sidebarContextHeader.Text = Loc.T("SidebarGamesHeader");
                _sidebarListScroll.Visibility = Visibility.Visible;
                _sidebarBottomBtn.Content = Loc.T("SidebarAddGame");
                _sidebarVersionLabel.Visibility = Visibility.Collapsed;
                UpdateNotificationVisuals();
                RefreshSidebarForTab();
                RefreshProfileEditor();
            }
            else if (index == 1)
            {
                _sidebarDivider.Visibility = Visibility.Visible;
                _sidebarContextHeader.Visibility = Visibility.Visible;
                _sidebarContextHeader.Text = Loc.T("SidebarDisplaysHeader");
                _sidebarListScroll.Visibility = Visibility.Visible;
                _sidebarBottomBtn.Content = Loc.T("SidebarRefreshDisplays");
                _sidebarVersionLabel.Visibility = Visibility.Collapsed;
                UpdateNotificationVisuals();
                RefreshSidebarForTab();
                RefreshMonitorsView();
            }
            else
            {
                _sidebarDivider.Visibility = Visibility.Collapsed;
                _sidebarContextHeader.Visibility = Visibility.Collapsed;
                _sidebarListScroll.Visibility = Visibility.Collapsed;
                _sidebarBottomBtn.Content = Loc.T("SidebarGitHub");
                _sidebarVersionLabel.Visibility = Visibility.Visible;
                UpdateNotificationVisuals();
                RefreshSettingsView();
            }

            newHost.UpdateLayout();

            if (animateTransition)
            {
                ContentControl capturedOld = oldHost;
                Panel.SetZIndex(capturedOld, 0);
                capturedOld.IsHitTestVisible = false;
                DoubleAnimation fadeOut = new DoubleAnimation(0.0, new Duration(TimeSpan.FromMilliseconds(240)));
                fadeOut.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                fadeOut.Completed += delegate
                {
                    if (capturedOld != hosts[_activeTabIndex])
                    {
                        capturedOld.Visibility = Visibility.Collapsed;
                    }
                };
                capturedOld.BeginAnimation(UIElement.OpacityProperty, fadeOut);

                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
                {
                    if (gen != _tabTransitionGeneration) return;
                    Theme.AnimateFadeRise(newHost, 12.0, 380);
                }));
            }
        }

        private int _contentSwapGeneration;

        private void PrepareContentSwap(ContentControl host)
        {
            if (host == null) return;
            _contentSwapGeneration++;
            host.BeginAnimation(UIElement.OpacityProperty, null);
            host.RenderTransform = null;
            host.Opacity = 0.0;
        }

        private void PlayContentSwap(ContentControl host)
        {
            if (host == null) return;
            host.UpdateLayout();
            int gen = _contentSwapGeneration;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                if (gen != _contentSwapGeneration) return;
                Theme.AnimateFadeRise(host, 12.0, 380);
            }));
        }

        private void RefreshSidebarForTab()
        {
            _sidebarListPanel.Children.Clear();

            if (_activeTabIndex == 0)
            {
                if (_settings.Profiles.Count == 0)
                {
                    _sidebarListPanel.Children.Add(new TextBlock
                    {
                        Text = Loc.T("ProfilesNoProfileSub"),
                        Foreground = Theme.TextMuted,
                        FontSize = 11.5,
                        Margin = new Thickness(6, 10, 6, 0),
                        TextWrapping = TextWrapping.Wrap
                    });
                    return;
                }

                foreach (GameProfile profile in _settings.Profiles)
                {
                    GameProfile captured = profile;
                    bool isSelected = _selectedProfile != null && _selectedProfile.Id == captured.Id;

                    StackPanel textStack = new StackPanel();
                    string displayTitle = string.IsNullOrEmpty(captured.Name) ? captured.ProcessName : captured.Name;
                    textStack.Children.Add(new TextBlock
                    {
                        Text = displayTitle,
                        FontSize = 12.5,
                        FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Medium,
                        Foreground = isSelected ? Theme.TextPrimary : Theme.TextSecondary,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    textStack.Children.Add(new TextBlock
                    {
                        Text = captured.ProcessName + ".exe",
                        FontSize = 11,
                        Foreground = Theme.TextMuted,
                        Margin = new Thickness(0, 2, 0, 0),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });

                    Border item = Theme.CreateSidebarSelectableCard(textStack, isSelected);

                    ContextMenu ctxMenu = Theme.CreateDarkContextMenu();
                    MenuItem miRename = Theme.CreateDarkMenuItem(Loc.T("CtxRename"), false);
                    miRename.Click += delegate { ShowEditProfileDialog(captured); };
                    ctxMenu.Items.Add(miRename);

                    MenuItem miDup = Theme.CreateDarkMenuItem(Loc.T("CtxDuplicate"), false);
                    miDup.Click += delegate { DuplicateProfile(captured); };
                    ctxMenu.Items.Add(miDup);

                    MenuItem miExport = Theme.CreateDarkMenuItem(Loc.T("CtxExport"), false);
                    miExport.Click += delegate { ExportSingleProfileDialog(captured); };
                    ctxMenu.Items.Add(miExport);

                    ctxMenu.Items.Add(Theme.CreateDarkMenuSeparator());

                    MenuItem miDelete = Theme.CreateDarkMenuItem(Loc.T("CtxDelete"), true);
                    miDelete.Click += delegate
                    {
                        _settings.Profiles.Remove(captured);
                        if (_selectedProfile != null && _selectedProfile.Id == captured.Id)
                        {
                            _selectedProfile = _settings.Profiles.Count > 0 ? _settings.Profiles[0] : null;
                        }
                        _settings.Save();
                        _monitorService.EvaluateNow(true);
                        RefreshSidebarForTab();
                        RefreshProfileEditor();
                        _trayService.RebuildProfilesMenu(_settings.Profiles);
                    };
                    ctxMenu.Items.Add(miDelete);
                    item.ContextMenu = ctxMenu;

                    item.MouseLeftButtonDown += delegate
                    {
                        bool changed = _selectedProfile == null || _selectedProfile.Id != captured.Id;
                        _selectedProfile = captured;
                        RefreshSidebarForTab();
                        if (changed)
                        {
                            PrepareContentSwap(_profilesViewHost);
                        }
                        RefreshProfileEditor();
                        if (changed)
                        {
                            PlayContentSwap(_profilesViewHost);
                        }
                    };

                    _sidebarListPanel.Children.Add(item);
                }
            }
            else if (_activeTabIndex == 1)
            {
                for (int i = 0; i < _vibranceManager.Displays.Count; i++)
                {
                    int idx = i;
                    DisplayDevice dev = _vibranceManager.Displays[i];
                    bool isSelected = idx == _selectedMonitorIndex;

                    StackPanel sp = new StackPanel();
                    string title = Loc.F("MonitorsDisplayPrefix", idx + 1) + (dev.IsPrimary ? Loc.T("ProfilesPrimaryTag") : "");
                    sp.Children.Add(new TextBlock
                    {
                        Text = title,
                        FontSize = 12.5,
                        FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Medium,
                        Foreground = isSelected ? Theme.TextPrimary : Theme.TextSecondary,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });

                    string hzText = dev.RefreshRateHz > 0 ? string.Format(" • {0}Hz", dev.RefreshRateHz) : "";
                    sp.Children.Add(new TextBlock
                    {
                        Text = string.Format("{0} • {1}{2}", dev.VendorLabel, dev.ResolutionText, hzText),
                        FontSize = 11,
                        Foreground = Theme.TextMuted,
                        Margin = new Thickness(0, 2, 0, 0),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });

                    Border item = Theme.CreateSidebarSelectableCard(sp, isSelected);
                    item.MouseLeftButtonDown += delegate
                    {
                        bool changed = _selectedMonitorIndex != idx;
                        _selectedMonitorIndex = idx;
                        _monitorRevertSnapshot = null;
                        RefreshSidebarForTab();
                        if (changed)
                        {
                            PrepareContentSwap(_monitorsViewHost);
                        }
                        RefreshMonitorsView();
                        if (changed)
                        {
                            PlayContentSwap(_monitorsViewHost);
                        }
                    };

                    _sidebarListPanel.Children.Add(item);
                }
            }
        }

        // ==================== TAB 1: PROFILES ====================

        private void RefreshProfileEditor()
        {
            if (_selectedProfile == null)
            {
                StackPanel empty = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                empty.Children.Add(new TextBlock
                {
                    Text = Loc.T("ProfilesNoProfileTitle"),
                    FontSize = 16,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                empty.Children.Add(new TextBlock
                {
                    Text = Loc.T("ProfilesNoProfileSub"),
                    FontSize = 12.5,
                    Foreground = Theme.TextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 14)
                });
                Button addExe = Theme.CreateButton(Loc.T("ProfilesAddExe"), false);
                addExe.HorizontalAlignment = HorizontalAlignment.Center;
                addExe.Click += delegate { AddProfileFromExe(); };
                empty.Children.Add(addExe);

                _profilesViewHost.Content = empty;
                return;
            }

            GameProfile profile = _selectedProfile;

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(22, 18, 22, 18)
            };
            scroll.Resources[typeof(ScrollBar)] = Theme.GetDarkScrollBarStyle();

            StackPanel root = new StackPanel();

            // 1. Page Header
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel headerLeft = new StackPanel();
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 0) };
            string gameTitle = string.IsNullOrEmpty(profile.Name) ? profile.ProcessName : profile.Name;
            titleRow.Children.Add(new TextBlock
            {
                Text = gameTitle,
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });

            Button editMetaBtn = Theme.CreateEditIconButton(Loc.T("ProfilesEditTooltip"));
            editMetaBtn.Width = 24;
            editMetaBtn.Height = 24;
            editMetaBtn.Margin = new Thickness(8, 1, 0, 0);
            editMetaBtn.VerticalAlignment = VerticalAlignment.Center;
            editMetaBtn.Click += delegate { ShowEditProfileDialog(profile); };
            titleRow.Children.Add(editMetaBtn);

            headerLeft.Children.Add(titleRow);

            StackPanel metaRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 3, 0, 0)
            };

            StackPanel statusClickArea = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Cursor = Cursors.Hand
            };
            bool isProfileActive = profile.Enabled && _settings.IsMonitoringEnabled;
            System.Windows.Media.Brush statusBrush = isProfileActive
                ? Theme.EmeraldText
                : (profile.Enabled ? Theme.AmberText : Theme.TextMuted);
            string rawStatusText = isProfileActive
                ? Loc.T("ProfilesStatusAuto")
                : (profile.Enabled ? Loc.T("ProfilesStatusPaused") : Loc.T("ProfilesStatusDisabled"));
            rawStatusText = rawStatusText.Replace("● ", "").Replace("○ ", "");

            statusClickArea.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = statusBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 6, 0)
            });
            statusClickArea.Children.Add(new TextBlock
            {
                Text = rawStatusText,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = statusBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            statusClickArea.MouseLeftButtonDown += delegate { ActivateProfile(profile, !profile.Enabled); };
            metaRow.Children.Add(statusClickArea);

            metaRow.Children.Add(new TextBlock
            {
                Text = "•",
                FontSize = 12,
                Foreground = Theme.BrushFromHex("#4A5568"),
                Margin = new Thickness(8, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            metaRow.Children.Add(new TextBlock
            {
                Text = profile.ProcessName + ".exe",
                FontSize = 12,
                Foreground = Theme.BrushFromHex("#8B95A5"),
                VerticalAlignment = VerticalAlignment.Center
            });

            headerLeft.Children.Add(metaRow);

            Grid.SetColumn(headerLeft, 0);
            header.Children.Add(headerLeft);

            // Header Right: Test 3s button only
            StackPanel headerRight = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button testBtn = Theme.CreateButton(Loc.T("ProfilesTest3s"), false);
            testBtn.Click += delegate { StartPreviewTest(profile, testBtn, Loc.T("ProfilesTest3s")); };
            headerRight.Children.Add(testBtn);

            Grid.SetColumn(headerRight, 1);
            header.Children.Add(headerRight);
            root.Children.Add(header);

            // 2. Card 1: Target Displays
            StackPanel targetCardContent = new StackPanel();
            targetCardContent.Children.Add(new TextBlock
            {
                Text = Loc.T("ProfilesTargetDisplays"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(0, 0, 0, 12)
            });

            UniformGrid displaysGrid = new UniformGrid
            {
                Columns = Math.Max(1, Math.Min(2, _vibranceManager.Displays.Count))
            };

            for (int i = 0; i < _vibranceManager.Displays.Count; i++)
            {
                int dispIdx = i;
                DisplayDevice dev = _vibranceManager.Displays[i];
                bool isTargeted = IsDisplayTargeted(profile, dev);

                Border dCard = new Border
                {
                    Background = Theme.BgInput,
                    BorderBrush = Theme.BorderControl,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(12, 10, 12, 10),
                    SnapsToDevicePixels = false,
                    Margin = new Thickness(i % 2 == 0 ? 0 : 6, 0, i % 2 == 1 || i == _vibranceManager.Displays.Count - 1 ? 0 : 6, i >= 2 ? 8 : 0)
                };

                Grid dg = new Grid();
                dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                dg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                UIElement monGlyph = Theme.CreateNavIcon("display", isTargeted ? Theme.TextPrimary : Theme.TextMuted);
                if (monGlyph is FrameworkElement)
                {
                    ((FrameworkElement)monGlyph).VerticalAlignment = VerticalAlignment.Center;
                    ((FrameworkElement)monGlyph).Margin = new Thickness(0, 0, 10, 0);
                }
                Grid.SetColumn(monGlyph, 0);
                dg.Children.Add(monGlyph);

                StackPanel dInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                dInfo.Children.Add(new TextBlock
                {
                    Text = Loc.F("MonitorsDisplayPrefix", dispIdx + 1) + (dev.IsPrimary ? Loc.T("ProfilesPrimaryTag") : ""),
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isTargeted ? Theme.TextPrimary : Theme.TextSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                string hzPart = dev.RefreshRateHz > 0 ? string.Format(" • {0}Hz", dev.RefreshRateHz) : "";
                dInfo.Children.Add(new TextBlock
                {
                    Text = string.Format("{0} • {1}{2}", dev.VendorLabel, dev.ResolutionText, hzPart),
                    FontSize = 11,
                    Foreground = Theme.TextMuted,
                    Margin = new Thickness(0, 2, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                Grid.SetColumn(dInfo, 1);
                dg.Children.Add(dInfo);

                CheckBox targetSwitch = Theme.CreateToggleSwitch(string.Empty, isTargeted);
                targetSwitch.VerticalAlignment = VerticalAlignment.Center;
                targetSwitch.Margin = new Thickness(10, 0, 0, 0);
                targetSwitch.Click += delegate
                {
                    bool on = targetSwitch.IsChecked == true;
                    SetDisplayTargeted(profile, dev, on);
                    _settings.Save();
                    _monitorService.EvaluateNow(true);
                    RefreshProfileEditor();
                };
                Grid.SetColumn(targetSwitch, 2);
                dg.Children.Add(targetSwitch);

                dCard.Child = dg;
                displaysGrid.Children.Add(dCard);
            }

            targetCardContent.Children.Add(displaysGrid);
            Border targetCard = Theme.CreateCard(targetCardContent, new Thickness(16, 14, 16, 14));
            targetCard.Margin = new Thickness(0, 0, 0, 14);
            root.Children.Add(targetCard);

            // 3. Dynamic Color Calibration Cards (per enabled target display)
            List<int> enabledDisplayIndices = new List<int>();
            for (int i = 0; i < _vibranceManager.Displays.Count; i++)
            {
                if (IsDisplayTargeted(profile, _vibranceManager.Displays[i]))
                {
                    enabledDisplayIndices.Add(i);
                }
            }

            if (enabledDisplayIndices.Count == 0)
            {
                Border noDispCard = Theme.CreateCard(new TextBlock
                {
                    Text = Loc.T("ProfilesNoTargetDisplay"),
                    FontSize = 12.5,
                    Foreground = Theme.TextMuted,
                    TextWrapping = TextWrapping.Wrap
                }, new Thickness(16, 14, 16, 14));
                noDispCard.Margin = new Thickness(0, 0, 0, 14);
                root.Children.Add(noDispCard);
            }
            else
            {
                bool showMonitorBadge = enabledDisplayIndices.Count >= 2;
                foreach (int dispIdx in enabledDisplayIndices)
                {
                    DisplayDevice targetDev = _vibranceManager.Displays[dispIdx];
                    MonitorOverride ov = profile.UsePerMonitorOverrides
                        ? GetOrCreateOverride(profile, targetDev.DeviceName, profile)
                        : null;

                    int initBoost = ov != null ? ov.BoostPercent : profile.BoostPercent;
                    int initContrast = ov != null ? ov.Contrast : profile.Contrast;
                    int initBrightness = ov != null ? ov.Brightness : profile.Brightness;
                    int initGamma = ov != null ? ov.GammaPercent : profile.GammaPercent;
                    bool mirrorToBase = !profile.UsePerMonitorOverrides || targetDev.IsPrimary || dispIdx == enabledDisplayIndices[0];

                    StackPanel calContent = new StackPanel();

                    Grid calHeader = new Grid { Margin = new Thickness(0, 0, 0, 14) };
                    calHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    calHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock calTitle = new TextBlock
                    {
                        Text = Loc.T("ProfilesColorCalibration"),
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = Theme.TextPrimary,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(calTitle, 0);
                    calHeader.Children.Add(calTitle);

                    if (showMonitorBadge)
                    {
                        StackPanel badgeInner = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        UIElement dispIcon = Theme.CreateNavIcon("display", Theme.AccentOrange);
                        if (dispIcon is FrameworkElement)
                        {
                            ((FrameworkElement)dispIcon).VerticalAlignment = VerticalAlignment.Center;
                            ((FrameworkElement)dispIcon).Margin = new Thickness(0, 0, 7, 0);
                        }
                        badgeInner.Children.Add(dispIcon);

                        string dispLabel = string.Format("{0}{1} • {2}",
                            Loc.F("MonitorsDisplayPrefix", dispIdx + 1),
                            targetDev.IsPrimary ? Loc.T("ProfilesPrimaryTag") : "",
                            targetDev.ResolutionText);
                        badgeInner.Children.Add(new TextBlock
                        {
                            Text = dispLabel,
                            FontSize = 11.5,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Theme.TextPrimary,
                            VerticalAlignment = VerticalAlignment.Center
                        });

                        Border dispBadge = new Border
                        {
                            Background = Theme.BgInput,
                            BorderBrush = Theme.BrushFromHex("#40FF6B1A"),
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(10),
                            Padding = new Thickness(9, 4, 9, 4),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = badgeInner
                        };
                        Grid.SetColumn(dispBadge, 1);
                        calHeader.Children.Add(dispBadge);
                    }

                    calContent.Children.Add(calHeader);

                    AddVibranceCalibrationSliderRow(calContent,
                        Loc.T("ProfilesVibranceLabel"), Loc.T("ProfilesVibranceSub"),
                        initBoost,
                        targetDev,
                        delegate(int v)
                        {
                            if (ov != null) ov.BoostPercent = v;
                            if (mirrorToBase) profile.BoostPercent = v;
                            OnProfileColorEdited(profile);
                        });

                    AddCalibrationSliderRow(calContent,
                        Loc.T("ProfilesContrastLabel"), Loc.T("ProfilesContrastSub"),
                        -50, 50, initContrast, false,
                        delegate(int v) { return FormatSigned(v); },
                        delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                        delegate(int v)
                        {
                            if (ov != null) ov.Contrast = v;
                            if (mirrorToBase) profile.Contrast = v;
                            OnProfileColorEdited(profile);
                        });

                    AddCalibrationSliderRow(calContent,
                        Loc.T("ProfilesBrightnessLabel"), Loc.T("ProfilesBrightnessSub"),
                        -50, 50, initBrightness, false,
                        delegate(int v) { return FormatSigned(v); },
                        delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                        delegate(int v)
                        {
                            if (ov != null) ov.Brightness = v;
                            if (mirrorToBase) profile.Brightness = v;
                            OnProfileColorEdited(profile);
                        });

                    AddCalibrationSliderRow(calContent,
                        Loc.T("ProfilesGammaLabel"), Loc.T("ProfilesGammaSub"),
                        50, 200, initGamma, false,
                        delegate(int v) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00}", v / 100.0); },
                        delegate(string text, out int parsed) { return TryParseGammaPercent(text, out parsed); },
                        delegate(int v)
                        {
                            if (ov != null) ov.GammaPercent = v;
                            if (mirrorToBase) profile.GammaPercent = v;
                            OnProfileColorEdited(profile);
                        });

                    Border calCard = Theme.CreateCard(calContent, new Thickness(16, 14, 16, 14));
                    calCard.Margin = new Thickness(0, 0, 0, 12);
                    root.Children.Add(calCard);
                }
            }

            scroll.Content = root;
            _profilesViewHost.Content = scroll;
        }

        private void ShowEditProfileDialog(GameProfile profile)
        {
            if (profile == null) return;

            Window dlg = new Window
            {
                Title = Loc.T("DialogEditProfileTitle"),
                Width = 380,
                Height = 230,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = Theme.BgWindow,
                Foreground = Theme.TextPrimary
            };
            Theme.ApplySmoothTypography(dlg);
            dlg.SourceInitialized += delegate { Theme.EnableDarkTitleBar(dlg); };

            StackPanel sp = new StackPanel { Margin = new Thickness(18) };
            sp.Children.Add(new TextBlock { Text = Loc.T("DialogProfileName"), FontSize = 11.5, Foreground = Theme.TextSecondary, Margin = new Thickness(0, 0, 0, 4) });
            TextBox nameTb = Theme.CreateTextBox(profile.Name);
            nameTb.Margin = new Thickness(0, 0, 0, 12);
            sp.Children.Add(nameTb);

            sp.Children.Add(new TextBlock { Text = Loc.T("DialogProcessName"), FontSize = 11.5, Foreground = Theme.TextSecondary, Margin = new Thickness(0, 0, 0, 4) });
            TextBox procTb = Theme.CreateTextBox(profile.ProcessName);
            procTb.Margin = new Thickness(0, 0, 0, 16);
            sp.Children.Add(procTb);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button cancelBtn = Theme.CreateButton(Loc.T("DialogCancel"), false);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate { dlg.DialogResult = false; dlg.Close(); };
            btns.Children.Add(cancelBtn);

            Button okBtn = Theme.CreateButton(Loc.T("DialogSave"), false);
            okBtn.Click += delegate
            {
                profile.Name = nameTb.Text.Trim();
                profile.ProcessName = procTb.Text.Trim();
                _settings.Save();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                RefreshSidebarForTab();
                RefreshProfileEditor();
                dlg.DialogResult = true;
                dlg.Close();
            };
            btns.Children.Add(okBtn);
            sp.Children.Add(btns);

            dlg.Content = sp;
            dlg.ShowDialog();
        }

        private List<GameProfile> GetSiblingProfiles(GameProfile current)
        {
            List<GameProfile> result = new List<GameProfile>();
            if (current == null) return result;
            string key = current.CleanProcessKey;
            foreach (GameProfile p in _settings.Profiles)
            {
                if (string.Equals(p.CleanProcessKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(p);
                }
            }
            if (result.Count == 0) result.Add(current);
            return result;
        }

        private static bool IsDisplayTargeted(GameProfile profile, DisplayDevice dev)
        {
            if (profile.UsePerMonitorOverrides)
            {
                foreach (MonitorOverride ov in profile.MonitorOverrides)
                {
                    if (string.Equals(ov.DeviceName, dev.DeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        return ov.Enabled;
                    }
                }
                return true;
            }
            if (profile.ApplyOnlyOnGameMonitor)
            {
                return dev.IsPrimary;
            }
            return true;
        }

        private void SetDisplayTargeted(GameProfile profile, DisplayDevice dev, bool targeted)
        {
            if (!profile.UsePerMonitorOverrides)
            {
                foreach (DisplayDevice d in _vibranceManager.Displays)
                {
                    MonitorOverride existing = GetOrCreateOverride(profile, d.DeviceName, profile);
                    existing.Enabled = profile.ApplyOnlyOnGameMonitor ? d.IsPrimary : true;
                }
                profile.UsePerMonitorOverrides = true;
            }

            MonitorOverride targetOv = GetOrCreateOverride(profile, dev.DeviceName, profile);
            targetOv.Enabled = targeted;
            targetOv.BoostPercent = profile.BoostPercent;
            targetOv.Contrast = profile.Contrast;
            targetOv.Brightness = profile.Brightness;
            targetOv.GammaPercent = profile.GammaPercent;
        }

        // ==================== TAB 2: MONITORS ====================

        public void RefreshDisplays()
        {
            _vibranceManager.RefreshDisplays();
            if (_selectedMonitorIndex >= _vibranceManager.Displays.Count)
            {
                _selectedMonitorIndex = 0;
            }
            _monitorRevertSnapshot = null;
            RefreshSidebarForTab();
            RefreshMonitorsView();
            RefreshProfileEditor();
            _monitorService.EvaluateNow(true);
        }

        private void RefreshMonitorsView()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(22, 18, 22, 18)
            };
            scroll.Resources[typeof(ScrollBar)] = Theme.GetDarkScrollBarStyle();

            StackPanel root = new StackPanel();

            // Header
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel headerLeft = new StackPanel();
            headerLeft.Children.Add(new TextBlock
            {
                Text = Loc.T("MonitorsTitle"),
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary
            });
            headerLeft.Children.Add(new TextBlock
            {
                Text = Loc.T("MonitorsSubtitle"),
                FontSize = 12,
                Foreground = Theme.TextSecondary,
                Margin = new Thickness(0, 3, 0, 0)
            });
            Grid.SetColumn(headerLeft, 0);
            header.Children.Add(headerLeft);

            int dispCount = _vibranceManager.Displays.Count;

            Button resetAllBtn = Theme.CreateButton(Loc.T("MonitorsResetAll"), false);
            resetAllBtn.VerticalAlignment = VerticalAlignment.Center;
            resetAllBtn.Click += delegate
            {
                foreach (DisplayDevice dev in _vibranceManager.Displays)
                {
                    MonitorSetting ms = _monitorService.GetOrCreateMonitorSetting(dev);
                    ms.DesktopBoostPercent = 0;
                    ms.DesktopContrast = 0;
                    ms.DesktopBrightness = 0;
                    ms.DesktopGammaPercent = 100;
                }
                _monitorRevertSnapshot = null;
                _settings.Save();
                _monitorService.EvaluateNow(true);
                RefreshMonitorsView();
            };

            Grid.SetColumn(resetAllBtn, 1);
            header.Children.Add(resetAllBtn);
            root.Children.Add(header);

            if (dispCount == 0)
            {
                root.Children.Add(Theme.CreateCard(new TextBlock
                {
                    Text = "-",
                    Foreground = Theme.TextMuted,
                    FontSize = 13
                }, new Thickness(16)));
                scroll.Content = root;
                _monitorsViewHost.Content = scroll;
                return;
            }

            if (_selectedMonitorIndex < 0 || _selectedMonitorIndex >= dispCount)
            {
                _selectedMonitorIndex = 0;
            }

            DisplayDevice activeDev = _vibranceManager.Displays[_selectedMonitorIndex];
            MonitorSetting activeMs = _monitorService.GetOrCreateMonitorSetting(activeDev);

            if (_monitorRevertSnapshot == null || !string.Equals(_monitorRevertSnapshot.DeviceName, activeMs.DeviceName, StringComparison.OrdinalIgnoreCase))
            {
                _monitorRevertSnapshot = new MonitorSetting
                {
                    DeviceName = activeMs.DeviceName,
                    FriendlyName = activeMs.FriendlyName,
                    Enabled = activeMs.Enabled,
                    DesktopBoostPercent = activeMs.DesktopBoostPercent,
                    DesktopContrast = activeMs.DesktopContrast,
                    DesktopBrightness = activeMs.DesktopBrightness,
                    DesktopGammaPercent = activeMs.DesktopGammaPercent
                };
            }

            // 1. Separate Top Banner Card for Active Monitor
            Grid bannerGrid = new Grid();
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement bannerIcon = Theme.CreateNavIcon("display", Theme.TextSecondary);
            if (bannerIcon is FrameworkElement)
            {
                ((FrameworkElement)bannerIcon).VerticalAlignment = VerticalAlignment.Center;
                ((FrameworkElement)bannerIcon).Margin = new Thickness(0, 0, 12, 0);
            }
            Grid.SetColumn(bannerIcon, 0);
            bannerGrid.Children.Add(bannerIcon);

            StackPanel bannerText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            string friendly = string.IsNullOrEmpty(activeDev.FriendlyName)
                ? activeDev.DeviceName.Replace(@"\\.\", "")
                : activeDev.FriendlyName;
            string activeTitleText = string.Format("{0}: {1} {2}",
                Loc.F("MonitorsDisplayPrefix", _selectedMonitorIndex + 1),
                friendly,
                activeDev.IsPrimary ? Loc.T("MonitorsPrimaryBadge") : "");
            bannerText.Children.Add(new TextBlock
            {
                Text = activeTitleText.Trim(),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary
            });

            string hzStr = activeDev.RefreshRateHz > 0 ? string.Format(" @ {0}Hz", activeDev.RefreshRateHz) : "";
            string statusDesc = activeMs.Enabled
                ? (activeDev.IsPrimary ? Loc.T("MonitorsStatusPrimary") : Loc.T("MonitorsStatusActive"))
                : Loc.T("ProfilesStatusDisabled").Replace("○ ", "");
            bannerText.Children.Add(new TextBlock
            {
                Text = Loc.F("MonitorsMetaFormat", activeDev.VendorLabel, activeDev.ResolutionText + hzStr, statusDesc),
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                Margin = new Thickness(0, 3, 0, 0)
            });
            Grid.SetColumn(bannerText, 1);
            bannerGrid.Children.Add(bannerText);

            CheckBox activeEnableCb = Theme.CreateToggleSwitch(Loc.T("MonitorsEnableCustom"), activeMs.Enabled);
            activeEnableCb.FontSize = 12;
            activeEnableCb.Foreground = Theme.TextSecondary;
            activeEnableCb.VerticalAlignment = VerticalAlignment.Center;
            activeEnableCb.Margin = new Thickness(12, 0, 0, 0);
            activeEnableCb.Click += delegate
            {
                activeMs.Enabled = activeEnableCb.IsChecked == true;
                _settings.Save();
                _monitorService.EvaluateNow(true);
                RefreshMonitorsView();
            };
            Grid.SetColumn(activeEnableCb, 2);
            bannerGrid.Children.Add(activeEnableCb);

            Border bannerCard = Theme.CreateCard(bannerGrid, new Thickness(16, 12, 16, 12));
            bannerCard.Margin = new Thickness(0, 0, 0, 12);
            root.Children.Add(bannerCard);

            // 2. Separate Baseline Desktop Colors Card
            StackPanel baseCardContent = new StackPanel();
            baseCardContent.Children.Add(new TextBlock
            {
                Text = Loc.T("MonitorsBaselineTitle"),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary
            });
            baseCardContent.Children.Add(new TextBlock
            {
                Text = Loc.T("MonitorsBaselineSub"),
                FontSize = 11,
                Foreground = Theme.TextMuted,
                Margin = new Thickness(0, 2, 0, 14)
            });

            Action applyDesktopIfIdle = delegate
            {
                _settings.Save();
                if (_monitorService.CurrentActiveProfile == null && activeMs.Enabled)
                {
                    _vibranceManager.ApplyColorProfile(activeDev, activeMs.DesktopBoostPercent, activeMs.DesktopContrast, activeMs.DesktopBrightness, activeMs.DesktopGammaPercent, true);
                }
            };

            AddVibranceCalibrationSliderRow(baseCardContent,
                Loc.T("ProfilesVibranceLabel"),
                Loc.T("MonitorsBaselineVibranceSub"),
                activeMs.DesktopBoostPercent,
                activeDev,
                delegate(int v) { activeMs.DesktopBoostPercent = v; applyDesktopIfIdle(); });

            AddCalibrationSliderRow(baseCardContent,
                Loc.T("ProfilesContrastLabel"), Loc.T("ProfilesContrastSub"),
                -50, 50, activeMs.DesktopContrast, false,
                delegate(int v) { return FormatSigned(v); },
                delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                delegate(int v) { activeMs.DesktopContrast = v; applyDesktopIfIdle(); });

            AddCalibrationSliderRow(baseCardContent,
                Loc.T("ProfilesBrightnessLabel"), Loc.T("ProfilesBrightnessSub"),
                -50, 50, activeMs.DesktopBrightness, false,
                delegate(int v) { return FormatSigned(v); },
                delegate(string text, out int parsed) { return TryParseSignedInt(text, -50, 50, out parsed); },
                delegate(int v) { activeMs.DesktopBrightness = v; applyDesktopIfIdle(); });

            AddCalibrationSliderRow(baseCardContent,
                Loc.T("ProfilesGammaLabel"), Loc.T("ProfilesGammaSub"),
                50, 200, activeMs.DesktopGammaPercent, false,
                delegate(int v) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00}", v / 100.0); },
                delegate(string text, out int parsed) { return TryParseGammaPercent(text, out parsed); },
                delegate(int v) { activeMs.DesktopGammaPercent = v; applyDesktopIfIdle(); });

            Border baseCard = Theme.CreateCard(baseCardContent, new Thickness(16, 14, 16, 14));
            baseCard.Margin = new Thickness(0, 0, 0, 14);
            root.Children.Add(baseCard);

            // 3. Bottom Action Bar OUTSIDE the cards
            Grid monActions = new Grid { Margin = new Thickness(0, 2, 0, 0) };
            monActions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            monActions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button revertBtn = Theme.CreateButton(string.Empty, false);
            StackPanel revertContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            UIElement undoIcon = Theme.CreateNavIcon("undo", Theme.TextSecondary);
            if (undoIcon is FrameworkElement)
            {
                ((FrameworkElement)undoIcon).VerticalAlignment = VerticalAlignment.Center;
                ((FrameworkElement)undoIcon).Margin = new Thickness(0, 0, 7, 0);
            }
            revertContent.Children.Add(undoIcon);
            revertContent.Children.Add(new TextBlock
            {
                Text = Loc.T("MonitorsRevertChanges"),
                VerticalAlignment = VerticalAlignment.Center
            });
            revertBtn.Content = revertContent;
            revertBtn.HorizontalAlignment = HorizontalAlignment.Left;
            revertBtn.Click += delegate
            {
                if (_monitorRevertSnapshot != null)
                {
                    activeMs.Enabled = _monitorRevertSnapshot.Enabled;
                    activeMs.DesktopBoostPercent = _monitorRevertSnapshot.DesktopBoostPercent;
                    activeMs.DesktopContrast = _monitorRevertSnapshot.DesktopContrast;
                    activeMs.DesktopBrightness = _monitorRevertSnapshot.DesktopBrightness;
                    activeMs.DesktopGammaPercent = _monitorRevertSnapshot.DesktopGammaPercent;
                    _settings.Save();
                    _monitorService.EvaluateNow(true);
                    RefreshMonitorsView();
                }
            };
            Grid.SetColumn(revertBtn, 0);
            monActions.Children.Add(revertBtn);

            Button identifyBtn = Theme.CreateButton(Loc.T("MonitorsIdentify"), false);
            identifyBtn.Click += delegate { ShowIdentifyOverlays(); };
            Grid.SetColumn(identifyBtn, 1);
            monActions.Children.Add(identifyBtn);

            root.Children.Add(monActions);

            scroll.Content = root;
            _monitorsViewHost.Content = scroll;
        }

        private void ShowIdentifyOverlays()
        {
            CloseIdentifyOverlays();

            System.Windows.Forms.Screen[] screens = System.Windows.Forms.Screen.AllScreens;
            double scaleX = 1.0;
            double scaleY = 1.0;
            try
            {
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    scaleX = src.CompositionTarget.TransformFromDevice.M11;
                    scaleY = src.CompositionTarget.TransformFromDevice.M22;
                }
            }
            catch
            {
            }

            for (int i = 0; i < _vibranceManager.Displays.Count; i++)
            {
                DisplayDevice dev = _vibranceManager.Displays[i];
                System.Drawing.Rectangle bounds = i < screens.Length ? screens[i].WorkingArea : System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
                foreach (System.Windows.Forms.Screen scr in screens)
                {
                    if (string.Equals(scr.DeviceName, dev.DeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        bounds = scr.WorkingArea;
                        break;
                    }
                }

                IdentifyOverlayWindow win = new IdentifyOverlayWindow(i + 1, dev.IsPrimary, bounds, scaleX, scaleY);
                _identifyWindows.Add(win);
                win.Show();
            }

            _identifyTimer = new DispatcherTimer();
            _identifyTimer.Interval = TimeSpan.FromSeconds(2);
            _identifyTimer.Tick += delegate { CloseIdentifyOverlays(); };
            _identifyTimer.Start();
        }

        private void CloseIdentifyOverlays()
        {
            if (_identifyTimer != null)
            {
                _identifyTimer.Stop();
                _identifyTimer = null;
            }
            foreach (IdentifyOverlayWindow w in _identifyWindows)
            {
                try { w.Close(); } catch { }
            }
            _identifyWindows.Clear();
        }

        // ==================== TAB 3: SETTINGS ====================

        private void RefreshSettingsView()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(22, 18, 22, 18)
            };
            scroll.Resources[typeof(ScrollBar)] = Theme.GetDarkScrollBarStyle();

            StackPanel root = new StackPanel();

            // Header
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel headerLeft = new StackPanel();
            headerLeft.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsTitle"),
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary
            });
            headerLeft.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsSubtitle"),
                FontSize = 12,
                Foreground = Theme.TextSecondary,
                Margin = new Thickness(0, 3, 0, 0)
            });
            Grid.SetColumn(headerLeft, 0);
            header.Children.Add(headerLeft);

            StackPanel headerRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _settingsServiceBadge = Theme.CreateStatusBadge(
                _settings.IsMonitoringEnabled ? Loc.T("SettingsServiceRunning") : Loc.T("SettingsServicePaused"),
                _settings.IsMonitoringEnabled);
            _settingsServiceBadge.Margin = new Thickness(0, 0, 10, 0);
            _settingsServiceText = _settingsServiceBadge.Child as TextBlock;
            headerRight.Children.Add(_settingsServiceBadge);

            Button resetSettingsBtn = Theme.CreateButton(Loc.T("SettingsResetSettings"), false);
            resetSettingsBtn.Click += delegate
            {
                _settings.StartMinimized = false;
                _settings.MinimizeToTray = true;
                _settings.RestoreDesktopOnExit = true;
                _settings.KeepVibranceOnAltTab = false;
                _settings.IsMonitoringEnabled = true;
                if (AutoStartService.SetEnabled(false))
                {
                    _settings.AutoStartWithWindows = false;
                }
                _settings.Save();
                _monitorService.EvaluateNow(true);
                RefreshSettingsView();
            };
            headerRight.Children.Add(resetSettingsBtn);

            Grid.SetColumn(headerRight, 1);
            header.Children.Add(headerRight);
            root.Children.Add(header);

            _settings.AutoStartWithWindows = AutoStartService.IsEnabled();

            // 2x2 Grid of Cards
            Grid grid2x2 = new Grid();
            grid2x2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid2x2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            grid2x2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid2x2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid2x2.RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) });
            grid2x2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Card 1: System & Startup (+ Language Switcher)
            StackPanel startupPanel = new StackPanel();
            startupPanel.Children.Add(CreateCardTitle(Loc.T("SettingsSystemTitle")));

            // Language row
            Grid langRow = new Grid { Margin = new Thickness(0, 4, 0, 8) };
            langRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            langRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel langText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            langText.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsLanguage"),
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            langText.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsLanguageSub"),
                FontSize = 11,
                Foreground = Theme.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(langText, 0);
            langRow.Children.Add(langText);

            ComboBox langCombo = Theme.CreateComboBox();
            langCombo.Width = 115;
            langCombo.Items.Add(new ComboBoxItem { Content = "Русский", Tag = "ru" });
            langCombo.Items.Add(new ComboBoxItem { Content = "English", Tag = "en" });
            langCombo.SelectedIndex = (Loc.CurrentLanguage == "en") ? 1 : 0;
            langCombo.SelectionChanged += delegate
            {
                ComboBoxItem sel = langCombo.SelectedItem as ComboBoxItem;
                if (sel != null)
                {
                    string chosenLang = sel.Tag as string;
                    if (!string.IsNullOrEmpty(chosenLang) && !string.Equals(chosenLang, Loc.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
                    {
                        _settings.Language = chosenLang;
                        _settings.Save();
                        Loc.SetLanguage(chosenLang);
                        _trayService.RefreshLanguage();
                        ApplyLanguageLive();
                    }
                }
            };
            Grid.SetColumn(langCombo, 1);
            langRow.Children.Add(langCombo);
            startupPanel.Children.Add(langRow);
            startupPanel.Children.Add(new Border { Height = 1, Background = Theme.BorderSubtle });

            AddSettingRow(startupPanel, Loc.T("SettingsStartWindows"), Loc.T("SettingsStartWindowsSub"), _settings.AutoStartWithWindows, true, delegate(bool val)
            {
                if (AutoStartService.SetEnabled(val))
                {
                    _settings.AutoStartWithWindows = val;
                    _settings.Save();
                }
            });
            AddSettingRow(startupPanel, Loc.T("SettingsStartMinimized"), Loc.T("SettingsStartMinimizedSub"), _settings.StartMinimized, true, delegate(bool val)
            {
                _settings.StartMinimized = val;
                _settings.Save();
            });
            AddSettingRow(startupPanel, Loc.T("SettingsCloseToTray"), Loc.T("SettingsCloseToTraySub"), _settings.MinimizeToTray, false, delegate(bool val)
            {
                _settings.MinimizeToTray = val;
                _settings.Save();
            });
            Border card1 = Theme.CreateCard(startupPanel, new Thickness(16, 14, 16, 14));
            Grid.SetRow(card1, 0);
            Grid.SetColumn(card1, 0);
            grid2x2.Children.Add(card1);

            // Card 2: Auto-Switching Behavior
            StackPanel autoPanel = new StackPanel();
            autoPanel.Children.Add(CreateCardTitle(Loc.T("SettingsAutoSwitchTitle")));

            bool gameMonOnlyInitial = _selectedProfile != null ? _selectedProfile.ApplyOnlyOnGameMonitor : true;
            AddSettingRow(autoPanel, Loc.T("SettingsGameMonitorOnly"), Loc.T("SettingsGameMonitorOnlySub"), gameMonOnlyInitial, true, delegate(bool val)
            {
                if (_selectedProfile != null)
                {
                    _selectedProfile.ApplyOnlyOnGameMonitor = val;
                }
                foreach (GameProfile p in _settings.Profiles)
                {
                    p.ApplyOnlyOnGameMonitor = val;
                }
                _settings.Save();
                _monitorService.EvaluateNow(true);
            });

            bool restoreOnExitOrAltTab = _settings.RestoreDesktopOnExit && !_settings.KeepVibranceOnAltTab;
            AddSettingRow(autoPanel, Loc.T("SettingsRestoreOnExit"), Loc.T("SettingsRestoreOnExitSub"), restoreOnExitOrAltTab, false, delegate(bool val)
            {
                _settings.RestoreDesktopOnExit = val;
                _settings.KeepVibranceOnAltTab = !val;
                _settings.Save();
                _monitorService.EvaluateNow(true);
            });

            Border card2 = Theme.CreateCard(autoPanel, new Thickness(16, 14, 16, 14));
            Grid.SetRow(card2, 0);
            Grid.SetColumn(card2, 2);
            grid2x2.Children.Add(card2);

            // Card 3: Data & Backup Management (full-width bottom row)
            StackPanel dataPanel = new StackPanel();
            dataPanel.Children.Add(CreateCardTitle(Loc.T("SettingsDataTitle")));

            Grid backupBtnGrid = new Grid { Margin = new Thickness(0, 4, 0, 10) };
            backupBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            backupBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            backupBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button exportAllBtn = Theme.CreateButton(Loc.T("SettingsExportAll"), false);
            exportAllBtn.FontSize = 11.5;
            exportAllBtn.Padding = new Thickness(8, 7, 8, 7);
            exportAllBtn.Click += delegate { ExportAllProfilesDialog(); };
            Grid.SetColumn(exportAllBtn, 0);
            backupBtnGrid.Children.Add(exportAllBtn);

            Button importAllBtn = Theme.CreateButton(Loc.T("SettingsImportBackup"), false);
            importAllBtn.FontSize = 11.5;
            importAllBtn.Padding = new Thickness(8, 7, 8, 7);
            importAllBtn.Click += delegate { ImportProfilesFromFileDialog(); };
            Grid.SetColumn(importAllBtn, 2);
            backupBtnGrid.Children.Add(importAllBtn);
            dataPanel.Children.Add(backupBtnGrid);

            // 2-line Open AppData Folder button
            Button openFolderBtn = Theme.CreateButton(string.Empty, false);
            openFolderBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            openFolderBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
            openFolderBtn.Padding = new Thickness(12, 8, 12, 8);
            openFolderBtn.Margin = new Thickness(0, 0, 0, 10);

            StackPanel folderBtnContent = new StackPanel { Orientation = Orientation.Horizontal };
            folderBtnContent.Children.Add(new TextBlock
            {
                Text = "📁",
                FontSize = 14,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            });
            StackPanel folderText = new StackPanel();
            folderText.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsOpenAppData"),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            folderText.Children.Add(new TextBlock
            {
                Text = "%AppData%\\VibranceMaster",
                FontSize = 10.5,
                Foreground = Theme.TextMuted
            });
            folderBtnContent.Children.Add(folderText);
            openFolderBtn.Content = folderBtnContent;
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
            dataPanel.Children.Add(openFolderBtn);

            dataPanel.Children.Add(new TextBlock
            {
                Text = Loc.T("SettingsAutoSaveFooter"),
                FontSize = 11,
                Foreground = Theme.TextMuted,
                TextWrapping = TextWrapping.Wrap
            });

            Border card3 = Theme.CreateCard(dataPanel, new Thickness(16, 14, 16, 14));
            Grid.SetRow(card3, 2);
            Grid.SetColumn(card3, 0);
            Grid.SetColumnSpan(card3, 3);
            grid2x2.Children.Add(card3);

            root.Children.Add(grid2x2);

            scroll.Content = root;
            _settingsViewHost.Content = scroll;
        }

        private static TextBlock CreateCardTitle(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(0, 0, 0, 12)
            };
        }

        private static void AddSettingRow(Panel parent, string title, string subtitle, bool initial, bool withDivider, Action<bool> onChanged)
        {
            Grid row = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            textStack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            textStack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(textStack, 0);
            row.Children.Add(textStack);

            CheckBox sw = Theme.CreateToggleSwitch(string.Empty, initial);
            sw.VerticalAlignment = VerticalAlignment.Center;
            sw.Click += delegate { onChanged(sw.IsChecked == true); };
            Grid.SetColumn(sw, 1);
            row.Children.Add(sw);

            parent.Children.Add(row);

            if (withDivider)
            {
                parent.Children.Add(new Border { Height = 1, Background = Theme.BorderSubtle });
            }
        }

        // ==================== SHARED SLIDER BUILDERS ====================

        private delegate string ValueFormatter(int value);
        private delegate bool ValueParser(string text, out int parsedValue);
        private delegate void ValueChangedCallback(int value);

        private void AddVibranceCalibrationSliderRow(
            Panel parent,
            string title,
            string subtitle,
            int initial,
            DisplayDevice dev,
            ValueChangedCallback onChanged)
        {
            Grid row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });

            StackPanel labelCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            labelCol.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            labelCol.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 0)
            });
            Grid.SetColumn(labelCol, 0);
            row.Children.Add(labelCol);

            TextBox valInput;
            Border boxHost = Theme.CreateVibranceNumericBox(out valInput);
            Func<int, string> formatNum = delegate(int v)
            {
                string formatted = dev != null ? dev.FormatNativeValue(v) : FormatPrimaryNativeBoost(v);
                return formatted.Replace("%", "");
            };
            valInput.Text = formatNum(initial);

            Slider slider = Theme.CreateSlider(0, 100, initial, true, false);
            bool syncing = false;

            slider.ValueChanged += delegate
            {
                if (syncing) return;
                int val = (int)Math.Round(slider.Value);
                syncing = true;
                valInput.Text = formatNum(val);
                syncing = false;
                onChanged(val);
            };

            Action commitInput = delegate
            {
                if (syncing) return;
                int parsed;
                bool ok = dev != null
                    ? TryParseDeviceNativeBoost(dev, valInput.Text, out parsed)
                    : TryParsePrimaryNativeBoost(valInput.Text, out parsed);
                if (ok)
                {
                    if (parsed < 0) parsed = 0;
                    if (parsed > 100) parsed = 100;
                    slider.Value = parsed;
                }
                syncing = true;
                valInput.Text = formatNum((int)Math.Round(slider.Value));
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
                    valInput.Text = formatNum((int)Math.Round(slider.Value));
                    syncing = false;
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
            };

            Grid.SetColumn(slider, 1);
            Grid.SetColumn(boxHost, 3);
            row.Children.Add(slider);
            row.Children.Add(boxHost);

            parent.Children.Add(row);
        }

        private static Slider AddCalibrationSliderRow(
            Panel parent,
            string title,
            string subtitle,
            int min,
            int max,
            int initial,
            bool useOrangeFill,
            ValueFormatter formatter,
            ValueParser parser,
            ValueChangedCallback onChanged)
        {
            Grid row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });

            StackPanel labelCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            labelCol.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.TextPrimary
            });
            labelCol.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 0)
            });
            Grid.SetColumn(labelCol, 0);
            row.Children.Add(labelCol);

            TextBox valInput = Theme.CreateNumericBox(formatter(initial));
            valInput.Width = 64;
            Slider slider = Theme.CreateSlider(min, max, initial, useOrangeFill, false);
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

        // ==================== ACTIONS & STATE ====================

        public void ToggleMonitoring()
        {
            _settings.IsMonitoringEnabled = !_settings.IsMonitoringEnabled;
            _settings.Save();
            _monitorService.EvaluateNow(true);
            UpdateTitleStatusBadge(null, !_settings.IsMonitoringEnabled);
            if (_activeTabIndex == 0) RefreshProfileEditor();
            if (_activeTabIndex == 2) RefreshSettingsView();
        }

        public void ShowAndActivate()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
            Theme.AnimateFadeOnly(this, 0.0, 220);
        }

        public void ExitApplication()
        {
            StopPreviewTest();
            CloseIdentifyOverlays();
            _allowClose = true;
            Close();
        }

        public void ActivateProfile(GameProfile profile, bool enable)
        {
            if (profile == null) return;
            _settings.SetProfileEnabled(profile, enable);
            _settings.Save();
            _monitorService.EvaluateNow(true);
            RefreshSidebarForTab();
            if (_activeTabIndex == 0) RefreshProfileEditor();
            _trayService.RebuildProfilesMenu(_settings.Profiles);
        }

        private void OnProfileColorEdited(GameProfile profile)
        {
            _settings.Save();
            RefreshSidebarForTab();
            if (_monitorService.CurrentActiveProfile != null && _monitorService.CurrentActiveProfile.Id == profile.Id)
            {
                _monitorService.EvaluateNow(true);
            }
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
            RefreshSidebarForTab();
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

        private void StartPreviewTest(GameProfile profile, Button testBtn, string restoreText)
        {
            StopPreviewTest();

            _activeTestButton = testBtn;
            _activeTestRestoreText = restoreText;
            _activeTestButton.Content = Loc.T("ProfilesTesting");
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

        private void StartMonitorPreviewTest(DisplayDevice dev, MonitorSetting ms, Button testBtn)
        {
            StopPreviewTest();

            _activeTestButton = testBtn;
            _activeTestRestoreText = Loc.T("ProfilesTest3s");
            _activeTestButton.Content = Loc.T("ProfilesTesting");
            _activeTestButton.IsEnabled = false;

            _monitorService.SetPreviewMode(true);
            _vibranceManager.ApplyColorProfile(dev, ms.DesktopBoostPercent, ms.DesktopContrast, ms.DesktopBrightness, ms.DesktopGammaPercent, true);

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
                _activeTestButton.Content = string.IsNullOrEmpty(_activeTestRestoreText) ? Loc.T("ProfilesTest3s") : _activeTestRestoreText;
                _activeTestButton.IsEnabled = true;
                _activeTestButton = null;
            }
            _monitorService.SetPreviewMode(false);
        }

        private void ApplyMonitorBaselineToNewProfile(GameProfile profile)
        {
            if (profile == null) return;
            profile.ApplyOnlyOnGameMonitor = true;
            profile.UsePerMonitorOverrides = true;
            profile.MonitorOverrides.Clear();

            if (_vibranceManager.Displays.Count == 0)
            {
                profile.BoostPercent = 0;
                profile.Contrast = 0;
                profile.Brightness = 0;
                profile.GammaPercent = 100;
                return;
            }

            DisplayDevice primaryDev = _vibranceManager.Displays[0];
            MonitorSetting primaryMs = _monitorService.GetOrCreateMonitorSetting(primaryDev);
            profile.BoostPercent = primaryMs.DesktopBoostPercent;
            profile.Contrast = primaryMs.DesktopContrast;
            profile.Brightness = primaryMs.DesktopBrightness;
            profile.GammaPercent = primaryMs.DesktopGammaPercent;

            for (int i = 0; i < _vibranceManager.Displays.Count; i++)
            {
                DisplayDevice dev = _vibranceManager.Displays[i];
                MonitorSetting ms = _monitorService.GetOrCreateMonitorSetting(dev);
                MonitorOverride ov = new MonitorOverride();
                ov.DeviceName = dev.DeviceName;
                ov.Enabled = (i == 0);
                ov.BoostPercent = ms.DesktopBoostPercent;
                ov.Contrast = ms.DesktopContrast;
                ov.Brightness = ms.DesktopBrightness;
                ov.GammaPercent = ms.DesktopGammaPercent;
                profile.MonitorOverrides.Add(ov);
            }
        }

        private void AddProfileFromExe()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = Loc.T("ProfilesAddExe");
            dlg.Filter = "Executables (*.exe)|*.exe|All Files (*.*)|*.*";
            if (dlg.ShowDialog(this) == true)
            {
                string fullPath = dlg.FileName;
                string procName = System.IO.Path.GetFileNameWithoutExtension(fullPath);

                GameProfile p = new GameProfile();
                p.Name = procName;
                p.ProcessName = procName;
                p.ExecutablePath = fullPath;
                ApplyMonitorBaselineToNewProfile(p);

                _settings.Profiles.Add(p);
                _settings.SetProfileEnabled(p, true);
                _selectedProfile = p;
                _settings.Save();
                RefreshSidebarForTab();
                RefreshProfileEditor();
                _trayService.RebuildProfilesMenu(_settings.Profiles);
                _monitorService.EvaluateNow(true);
            }
        }

        private void AddProfileFromRunning()
        {
            ProcessPickerWindow picker = new ProcessPickerWindow();
            picker.Owner = this;
            if (picker.ShowDialog() == true)
            {
                GameProfile p = null;
                if (!string.IsNullOrEmpty(picker.SelectedExePath))
                {
                    string procName = System.IO.Path.GetFileNameWithoutExtension(picker.SelectedExePath);
                    p = new GameProfile();
                    p.Name = procName;
                    p.ProcessName = procName;
                    p.ExecutablePath = picker.SelectedExePath;
                    ApplyMonitorBaselineToNewProfile(p);
                }
                else if (picker.SelectedApp != null)
                {
                    RunningAppInfo app = picker.SelectedApp;
                    p = new GameProfile();
                    p.Name = string.IsNullOrEmpty(app.WindowTitle) ? app.ProcessName : app.WindowTitle;
                    p.ProcessName = app.ProcessName;
                    p.ExecutablePath = app.ExecutablePath ?? string.Empty;
                    ApplyMonitorBaselineToNewProfile(p);
                }

                if (p != null)
                {
                    _settings.Profiles.Add(p);
                    _settings.SetProfileEnabled(p, true);
                    _selectedProfile = p;
                    _settings.Save();
                    RefreshSidebarForTab();
                    RefreshProfileEditor();
                    _trayService.RebuildProfilesMenu(_settings.Profiles);
                    _monitorService.EvaluateNow(true);
                }
            }
        }

        private void OnMonitorStateChanged(object sender, MonitorStateChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                UpdateTitleStatusBadge(e.ActiveProfile, e.IsPaused);

                string trayStatus;
                if (e.IsPaused)
                {
                    trayStatus = Loc.T("TitleStatusPaused").Replace("● ", "");
                }
                else if (e.ActiveProfile != null)
                {
                    trayStatus = string.IsNullOrEmpty(e.ActiveProfile.Name) ? e.ActiveProfile.ProcessName : e.ActiveProfile.Name;
                }
                else
                {
                    trayStatus = Loc.T("TrayStatusDesktop");
                }
                _trayService.UpdateStatus(trayStatus, _settings.IsMonitoringEnabled);
            }));
        }

        private void UpdateTitleStatusBadge(GameProfile activeProfile, bool isPaused)
        {
            if (_titleStatusBadge == null || _titleStatusDot == null || _titleStatusText == null) return;

            if (isPaused)
            {
                _titleStatusDot.Fill = Theme.AmberText;
                _titleStatusText.Text = Loc.T("TitleStatusPaused").Replace("● ", "");
                _titleStatusText.Foreground = Theme.AmberText;
            }
            else if (activeProfile != null)
            {
                string game = string.IsNullOrEmpty(activeProfile.Name) ? activeProfile.ProcessName : activeProfile.Name;
                _titleStatusDot.Fill = Theme.EmeraldText;
                _titleStatusText.Text = Loc.T("TitleStatusActive").Replace("● ", "") + " · " + game;
                _titleStatusText.Foreground = Theme.EmeraldText;
            }
            else
            {
                _titleStatusDot.Fill = Theme.EmeraldText;
                _titleStatusText.Text = Loc.T("TitleStatusActive").Replace("● ", "");
                _titleStatusText.Foreground = Theme.EmeraldText;
            }

            if (_settingsServiceBadge != null && _settingsServiceText != null)
            {
                _settingsServiceText.Text = isPaused ? Loc.T("SettingsServicePaused") : Loc.T("SettingsServiceRunning");
                _settingsServiceText.Foreground = isPaused ? Theme.AmberText : Theme.EmeraldText;
                _settingsServiceBadge.Background = isPaused ? Theme.AmberBg : Theme.EmeraldBg;
                _settingsServiceBadge.BorderBrush = isPaused ? Theme.BrushFromHex("#33FBBF24") : Theme.EmeraldBorder;
            }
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
            dlg.Title = Loc.T("ProfilesExportPreset");
            dlg.Filter = "VibranceMaster Profile (*.json)|*.json";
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
                    MessageBox.Show(Loc.T("DialogExportSuccess") + "\n" + dlg.FileName, "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void ExportAllProfilesDialog()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = Loc.T("SettingsExportAll");
            dlg.Filter = "VibranceMaster Backup (*.json)|*.json";
            dlg.FileName = "vibrancemaster_backup.json";

            if (dlg.ShowDialog(this) == true)
            {
                if (_settings.ExportAllProfiles(dlg.FileName))
                {
                    MessageBox.Show(Loc.T("DialogExportSuccess") + "\n" + dlg.FileName, "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void ImportProfilesFromFileDialog()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = Loc.T("SettingsImportBackup");
            dlg.Filter = "Profile Files (*.json)|*.json|All Files (*.*)|*.*";

            if (dlg.ShowDialog(this) == true)
            {
                List<GameProfile> imported = AppSettings.ImportProfilesFromFile(dlg.FileName);
                if (imported.Count == 0)
                {
                    MessageBox.Show(Loc.T("DialogErrorTitle"), "VibranceMaster", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (GameProfile p in imported)
                {
                    p.Enabled = false;
                    _settings.Profiles.Add(p);
                }

                _selectedProfile = imported[0];
                _settings.Save();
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
                    _trayService.ShowBalloon("VibranceMaster", Loc.T("StatusTrayActive"));
                }
                return;
            }

            StopPreviewTest();
            CloseIdentifyOverlays();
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

        // ==================== WIN32 MAXIMIZE / TASKBAR BOUNDS ====================

        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        private const uint ABM_GETTASKBARPOS = 0x00000005;
        private const int ABE_LEFT = 0;
        private const int ABE_TOP = 1;
        private const int ABE_RIGHT = 2;
        private const int ABE_BOTTOM = 3;
        private const int SM_CXSIZEFRAME = 32;
        private const int SM_CXPADDEDBORDER = 92;

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("shell32.dll", SetLastError = true)]
        private static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uCallbackMessage;
            public int uEdge;
            public RECT rc;
            public int lParam;
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_GETMINMAXINFO)
            {
                WmGetMinMaxInfo(hwnd, lParam);
                handled = true;
            }
            return IntPtr.Zero;
        }

        private static void WmGetMinMaxInfo(IntPtr hwnd, IntPtr lParam)
        {
            MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);

            if (monitor != IntPtr.Zero)
            {
                MONITORINFO monitorInfo = new MONITORINFO();
                monitorInfo.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (GetMonitorInfo(monitor, ref monitorInfo))
                {
                    RECT rcWork = monitorInfo.rcWork;
                    RECT rcMonitor = monitorInfo.rcMonitor;

                    int workLeft = rcWork.left;
                    int workTop = rcWork.top;
                    int workRight = rcWork.right;
                    int workBottom = rcWork.bottom;

                    try
                    {
                        APPBARDATA abd = new APPBARDATA();
                        abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                        if (SHAppBarMessage(ABM_GETTASKBARPOS, ref abd) != IntPtr.Zero)
                        {
                            if (abd.rc.left >= rcMonitor.left - 10 &&
                                abd.rc.right <= rcMonitor.right + 10 &&
                                abd.rc.top >= rcMonitor.top - 10 &&
                                abd.rc.bottom <= rcMonitor.bottom + 10)
                            {
                                if (abd.uEdge == ABE_TOP || (abd.rc.top <= rcMonitor.top + 4 && abd.rc.bottom < rcMonitor.top + 140))
                                {
                                    workTop = Math.Max(workTop, abd.rc.bottom);
                                }
                                else if (abd.uEdge == ABE_BOTTOM)
                                {
                                    workBottom = Math.Min(workBottom, abd.rc.top);
                                }
                                else if (abd.uEdge == ABE_LEFT)
                                {
                                    workLeft = Math.Max(workLeft, abd.rc.right);
                                }
                                else if (abd.uEdge == ABE_RIGHT)
                                {
                                    workRight = Math.Min(workRight, abd.rc.left);
                                }
                            }
                        }
                    }
                    catch
                    {
                    }

                    int framePx = GetSystemMetrics(SM_CXSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);
                    mmi.ptMaxPosition.x = (workLeft - rcMonitor.left) - framePx;
                    mmi.ptMaxPosition.y = (workTop - rcMonitor.top) - framePx;
                    mmi.ptMaxSize.x = (workRight - workLeft) + (2 * framePx);
                    mmi.ptMaxSize.y = (workBottom - workTop) + (2 * framePx);
                }
            }

            Marshal.StructureToPtr(mmi, lParam, true);
        }
    }

    internal sealed class IdentifyOverlayWindow : Window
    {
        public IdentifyOverlayWindow(int displayNumber, bool isPrimary, System.Drawing.Rectangle workingArea, double scaleX, double scaleY)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            IsHitTestVisible = false;
            Width = 150;
            Height = 150;

            double areaLeft = workingArea.Left * scaleX;
            double areaTop = workingArea.Top * scaleY;
            double areaWidth = workingArea.Width * scaleX;
            double areaHeight = workingArea.Height * scaleY;

            Left = areaLeft + (areaWidth - Width) / 2.0;
            Top = areaTop + (areaHeight - Height) / 2.0;

            StackPanel sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(new TextBlock
            {
                Text = displayNumber.ToString(CultureInfo.InvariantCulture),
                FontSize = 54,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            if (isPrimary)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "PRIMARY",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.AccentOrange,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, -4, 0, 0)
                });
            }

            Content = new Border
            {
                Background = Theme.BrushFromHex("#E013161F"),
                BorderBrush = Theme.AccentOrange,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(16),
                Child = sp
            };
        }
    }
}
