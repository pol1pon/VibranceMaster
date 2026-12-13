using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using VibranceMaster.Services;

namespace VibranceMaster.UI
{
    public class ProcessPickerWindow : Window
    {
        private readonly ListBox _listBox;
        private readonly TextBox _searchBox;
        private List<RunningAppInfo> _allApps;

        public RunningAppInfo SelectedApp { get; private set; }

        public ProcessPickerWindow()
        {
            Title = "Выбрать запущенное приложение";
            Width = 480;
            Height = 460;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Theme.BgWindow;
            Foreground = Theme.TextPrimary;
            ResizeMode = ResizeMode.CanResize;
            Theme.ApplySmoothTypography(this);
            SourceInitialized += delegate { Theme.EnableDarkTitleBar(this); };

            Grid root = new Grid();
            root.Margin = new Thickness(16);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock title = new TextBlock();
            title.Text = "Выберите игру или приложение из списка активных окон:";
            title.Foreground = Theme.TextSecondary;
            title.FontSize = 13;
            title.Margin = new Thickness(0, 0, 0, 10);
            Grid.SetRow(title, 0);
            root.Children.Add(title);

            Grid searchRow = new Grid();
            searchRow.Margin = new Thickness(0, 0, 0, 10);
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _searchBox = Theme.CreateTextBox(string.Empty);
            _searchBox.ToolTip = "Поиск по названию окна или процессу";
            _searchBox.TextChanged += delegate { ApplyFilter(); };
            Grid.SetColumn(_searchBox, 0);
            searchRow.Children.Add(_searchBox);

            Button refreshBtn = Theme.CreateButton("Обновить", false);
            refreshBtn.Margin = new Thickness(8, 0, 0, 0);
            refreshBtn.Click += delegate { LoadProcesses(); };
            Grid.SetColumn(refreshBtn, 1);
            searchRow.Children.Add(refreshBtn);

            Grid.SetRow(searchRow, 1);
            root.Children.Add(searchRow);

            _listBox = new ListBox();
            _listBox.Background = Theme.BgCard;
            _listBox.Foreground = Theme.TextPrimary;
            _listBox.BorderBrush = Theme.BorderSubtle;
            _listBox.BorderThickness = new Thickness(1);
            _listBox.Padding = new Thickness(4);
            _listBox.MouseDoubleClick += delegate { ConfirmSelection(); };
            Grid.SetRow(_listBox, 2);
            root.Children.Add(_listBox);

            StackPanel btnRow = new StackPanel();
            btnRow.Orientation = Orientation.Horizontal;
            btnRow.HorizontalAlignment = HorizontalAlignment.Right;
            btnRow.Margin = new Thickness(0, 12, 0, 0);

            Button cancelBtn = Theme.CreateButton("Отмена", false);
            cancelBtn.Click += delegate { DialogResult = false; Close(); };

            Button addBtn = Theme.CreateButton("Добавить профиль", true);
            addBtn.Margin = new Thickness(8, 0, 0, 0);
            addBtn.Click += delegate { ConfirmSelection(); };

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(addBtn);
            Grid.SetRow(btnRow, 3);
            root.Children.Add(btnRow);

            Content = root;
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
                item.Padding = new Thickness(8, 6, 8, 6);
                item.Foreground = Theme.TextPrimary;

                StackPanel sp = new StackPanel();
                TextBlock main = new TextBlock { Text = app.WindowTitle, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary };
                TextBlock sub = new TextBlock { Text = app.ProcessName + ".exe", FontSize = 11.5, Foreground = Theme.TextSecondary };
                sp.Children.Add(main);
                sp.Children.Add(sub);

                item.Content = sp;
                _listBox.Items.Add(item);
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
