using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;
using VibranceMaster.Services;

namespace VibranceMaster.UI
{
    public class ProcessPickerWindow : Window
    {
        private readonly ListBox _listBox;
        private readonly TextBox _searchBox;
        private List<RunningAppInfo> _allApps;

        public RunningAppInfo SelectedApp { get; private set; }
        public string SelectedExePath { get; private set; }

        public ProcessPickerWindow()
        {
            Title = Loc.T("PickerTitle");
            Width = 500;
            Height = 480;
            MinWidth = 420;
            MinHeight = 380;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            Background = Theme.BgWindow;
            Foreground = Theme.TextPrimary;
            ResizeMode = ResizeMode.CanResize;
            Theme.ApplySmoothTypography(this);
            try
            {
                System.Drawing.Icon appIcon = TrayIconService.LoadApplicationIcon();
                if (appIcon != null)
                {
                    Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                        appIcon.Handle,
                        Int32Rect.Empty,
                        System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                }
            }
            catch
            {
            }
            SourceInitialized += delegate { Theme.EnableDarkTitleBar(this); };
            Loaded += delegate
            {
                Theme.AnimateFadeOnly(this, 0.0, 150);
                _searchBox.Focus();
            };

            WindowChrome chrome = new WindowChrome();
            chrome.CaptionHeight = 38;
            chrome.ResizeBorderThickness = new Thickness(5);
            chrome.GlassFrameThickness = new Thickness(0);
            chrome.CornerRadius = new CornerRadius(12);
            WindowChrome.SetWindowChrome(this, chrome);

            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                    Close();
                }
            };

            Border outerBorder = new Border();
            outerBorder.Background = Theme.BgWindow;
            outerBorder.BorderBrush = Theme.BorderSubtle;
            outerBorder.BorderThickness = new Thickness(1);

            Grid shell = new Grid();
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Custom 38px Fluent TitleBar
            Border titleBar = new Border();
            titleBar.Background = Theme.BgTitleBar;
            titleBar.BorderBrush = Theme.BorderSubtle;
            titleBar.BorderThickness = new Thickness(0, 0, 0, 1);

            Grid titleGrid = new Grid();
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleLeft = new StackPanel();
            titleLeft.Orientation = Orientation.Horizontal;
            titleLeft.VerticalAlignment = VerticalAlignment.Center;
            titleLeft.Margin = new Thickness(14, 0, 0, 0);

            Border dot = new Border();
            dot.Width = 8;
            dot.Height = 8;
            dot.CornerRadius = new CornerRadius(4);
            dot.Background = Theme.AccentOrange;
            dot.Margin = new Thickness(0, 0, 9, 0);
            dot.VerticalAlignment = VerticalAlignment.Center;
            titleLeft.Children.Add(dot);

            TextBlock titleText = new TextBlock();
            titleText.Text = Loc.T("PickerTitle");
            titleText.Foreground = Theme.TextPrimary;
            titleText.FontSize = 12.5;
            titleText.FontWeight = FontWeights.SemiBold;
            titleText.VerticalAlignment = VerticalAlignment.Center;
            titleLeft.Children.Add(titleText);

            Grid.SetColumn(titleLeft, 0);
            titleGrid.Children.Add(titleLeft);

            Button closeBtn = Theme.CreateTitleBarButton("\u2715", true);
            WindowChrome.SetIsHitTestVisibleInChrome(closeBtn, true);
            closeBtn.Click += delegate { DialogResult = false; Close(); };
            Grid.SetColumn(closeBtn, 1);
            titleGrid.Children.Add(closeBtn);

            titleBar.Child = titleGrid;
            Grid.SetRow(titleBar, 0);
            shell.Children.Add(titleBar);

            // Main content area
            Grid root = new Grid();
            root.Margin = new Thickness(16);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock subtitle = new TextBlock();
            subtitle.Text = Loc.T("PickerSubtitle");
            subtitle.Foreground = Theme.TextSecondary;
            subtitle.FontSize = 12.5;
            subtitle.Margin = new Thickness(0, 0, 0, 10);
            Grid.SetRow(subtitle, 0);
            root.Children.Add(subtitle);

            Grid searchRow = new Grid();
            searchRow.Margin = new Thickness(0, 0, 0, 10);
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _searchBox = Theme.CreateTextBox(string.Empty);
            _searchBox.ToolTip = Loc.T("PickerSearchTooltip");
            _searchBox.TextChanged += delegate { ApplyFilter(); };
            Grid.SetColumn(_searchBox, 0);
            searchRow.Children.Add(_searchBox);

            Button refreshBtn = Theme.CreateButton(Loc.T("PickerRefresh"), false);
            refreshBtn.Margin = new Thickness(8, 0, 0, 0);
            refreshBtn.Click += delegate { LoadProcesses(); };
            Grid.SetColumn(refreshBtn, 1);
            searchRow.Children.Add(refreshBtn);

            Grid.SetRow(searchRow, 1);
            root.Children.Add(searchRow);

            _listBox = new ListBox();
            Theme.ApplyDarkListBoxStyle(_listBox);
            _listBox.MouseDoubleClick += delegate { ConfirmSelection(); };
            _listBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    ConfirmSelection();
                }
            };
            Grid.SetRow(_listBox, 2);
            root.Children.Add(_listBox);

            Grid btnGrid = new Grid();
            btnGrid.Margin = new Thickness(0, 12, 0, 0);
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button browseExeBtn = Theme.CreateButton(Loc.T("PickerBrowseExe"), false);
            browseExeBtn.Click += delegate
            {
                Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
                dlg.Filter = "Executable (*.exe)|*.exe";
                dlg.CheckFileExists = true;
                if (dlg.ShowDialog(this) == true)
                {
                    SelectedExePath = dlg.FileName;
                    DialogResult = true;
                    Close();
                }
            };
            Grid.SetColumn(browseExeBtn, 0);
            btnGrid.Children.Add(browseExeBtn);

            StackPanel btnRow = new StackPanel();
            btnRow.Orientation = Orientation.Horizontal;
            btnRow.HorizontalAlignment = HorizontalAlignment.Right;

            Button cancelBtn = Theme.CreateButton(Loc.T("PickerCancel"), false);
            cancelBtn.Click += delegate { DialogResult = false; Close(); };

            Button addBtn = Theme.CreateButton(Loc.T("PickerAdd"), true);
            addBtn.Margin = new Thickness(8, 0, 0, 0);
            addBtn.Click += delegate { ConfirmSelection(); };

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(addBtn);
            Grid.SetColumn(btnRow, 2);
            btnGrid.Children.Add(btnRow);

            Grid.SetRow(btnGrid, 3);
            root.Children.Add(btnGrid);

            Grid.SetRow(root, 1);
            shell.Children.Add(root);

            outerBorder.Child = shell;
            Content = outerBorder;
            LoadProcesses();
        }

        private void LoadProcesses()
        {
            _allApps = WindowMonitorService.GetRunningWindowedProcesses();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            _listBox.Items.Clear();
            string query = (_searchBox.Text ?? string.Empty).Trim().ToLowerInvariant();

            if (_allApps == null) return;

            foreach (RunningAppInfo app in _allApps)
            {
                if (!string.IsNullOrEmpty(query))
                {
                    bool match = (app.WindowTitle != null && app.WindowTitle.ToLowerInvariant().Contains(query)) ||
                                 (app.ProcessName != null && app.ProcessName.ToLowerInvariant().Contains(query));
                    if (!match) continue;
                }

                ListBoxItem item = new ListBoxItem();
                item.Tag = app;

                StackPanel sp = new StackPanel();
                TextBlock main = new TextBlock
                {
                    Text = app.WindowTitle,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.TextPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                TextBlock sub = new TextBlock
                {
                    Text = app.ProcessName + ".exe",
                    FontSize = 11.5,
                    Foreground = Theme.TextSecondary,
                    Margin = new Thickness(0, 2, 0, 0)
                };
                sp.Children.Add(main);
                sp.Children.Add(sub);

                item.Content = sp;
                _listBox.Items.Add(item);
            }

            if (_listBox.Items.Count > 0)
            {
                _listBox.SelectedIndex = 0;
            }
        }

        private void ConfirmSelection()
        {
            ListBoxItem selected = _listBox.SelectedItem as ListBoxItem;
            if (selected == null) return;
            SelectedApp = selected.Tag as RunningAppInfo;
            if (SelectedApp != null)
            {
                DialogResult = true;
                Close();
            }
        }
    }
}
