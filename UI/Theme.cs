using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace VibranceMaster.UI
{
    public static class Theme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static readonly FontFamily AppFont = new FontFamily("Segoe UI Variable Text, Segoe UI");

        // Windows 11 Fluent UI Dark Palette
        public static readonly SolidColorBrush BgWindow = BrushFromHex("#0F1117");
        public static readonly Brush BgWindowBrush = BgWindow;
        public static readonly SolidColorBrush BgSidebar = BrushFromHex("#13161F");
        public static readonly SolidColorBrush BgTitleBar = BrushFromHex("#13161F");
        public static readonly SolidColorBrush BgCard = BrushFromHex("#171B26");
        public static readonly SolidColorBrush BgCardAlt = BrushFromHex("#1E2330");
        public static readonly SolidColorBrush BgInput = BrushFromHex("#1E2330");
        public static readonly SolidColorBrush BgNumericInput = BrushFromHex("#12151E");
        public static readonly SolidColorBrush BgHover = BrushFromHex("#262C3C");

        public static readonly SolidColorBrush BorderSubtle = BrushFromHex("#262D3E");
        public static readonly SolidColorBrush BorderControl = BrushFromHex("#323B50");
        public static readonly SolidColorBrush BorderAccent = BrushFromHex("#FF6B1A");

        public static readonly SolidColorBrush TextPrimary = BrushFromHex("#F1F5F9");
        public static readonly SolidColorBrush TextSecondary = BrushFromHex("#8B95A5");
        public static readonly SolidColorBrush TextMuted = BrushFromHex("#5A6475");

        // Primary Accent (Vibrant Orange)
        public static readonly SolidColorBrush AccentOrange = BrushFromHex("#FF6B1A");
        public static readonly SolidColorBrush AccentOrangeHover = BrushFromHex("#FF7D36");
        public static readonly SolidColorBrush AccentOrangeLight = BrushFromHex("#FF944D");
        public static readonly SolidColorBrush AccentOrangeSoftBg = BrushFromHex("#1FFF6B1A");
        public static readonly SolidColorBrush AccentBlue = BrushFromHex("#38BDF8");

        // Semantic Status Colors
        public static readonly SolidColorBrush EmeraldText = BrushFromHex("#34D399");
        public static readonly SolidColorBrush EmeraldBg = BrushFromHex("#1F34D399");
        public static readonly SolidColorBrush EmeraldBorder = BrushFromHex("#3334D399");
        public static readonly SolidColorBrush GreenText = EmeraldText;
        public static readonly SolidColorBrush GreenBg = EmeraldBg;

        public static readonly SolidColorBrush AmberText = BrushFromHex("#FBBF24");
        public static readonly SolidColorBrush AmberBg = BrushFromHex("#1CFBBF24");
        public static readonly SolidColorBrush RedText = BrushFromHex("#FB7185");
        public static readonly SolidColorBrush RedBg = BrushFromHex("#1CFB7185");
        public static readonly SolidColorBrush CloseHoverBg = BrushFromHex("#E81123");

        public static readonly SolidColorBrush NvidiaGreen = BrushFromHex("#76B900");
        public static readonly SolidColorBrush AmdRed = BrushFromHex("#EF4444");
        public static readonly SolidColorBrush SliderTrackBg = BrushFromHex("#2A3142");
        public static readonly SolidColorBrush SliderSecondaryFill = BrushFromHex("#5A6475");

        private static ControlTemplate _cachedSecondaryButtonTemplate;
        private static ControlTemplate _cachedGhostButtonTemplate;
        private static ControlTemplate _cachedTitleBarButtonTemplate;
        private static ControlTemplate _cachedTitleBarCloseButtonTemplate;
        private static ControlTemplate _cachedTextBoxTemplate;
        private static ControlTemplate _cachedNumericBoxTemplate;
        private static ControlTemplate _cachedToggleSwitchTemplate;
        private static ControlTemplate _cachedInteractiveSliderTemplate;
        private static ControlTemplate _cachedComboBoxTemplate;
        private static Style _cachedComboBoxItemStyle;
        private static ControlTemplate _cachedDarkContextMenuTemplate;
        private static ControlTemplate _cachedDarkMenuItemTemplate;
        private static ControlTemplate _cachedDarkMenuSeparatorTemplate;
        private static ControlTemplate _cachedEditIconButtonTemplate;
        private static ControlTemplate _cachedAnimatedGlowButtonTemplate;
        private static Style _cachedDarkScrollBarStyle;

        public static Color ColorFromHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            SolidColorBrush b = new SolidColorBrush(ColorFromHex(hex));
            b.Freeze();
            return b;
        }

        public static void ApplySmoothTypography(Window window)
        {
            if (window == null) return;
            window.FontFamily = AppFont;
            window.UseLayoutRounding = true;
            window.SnapsToDevicePixels = false;
            TextOptions.SetTextFormattingMode(window, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(window, TextRenderingMode.Grayscale);
            TextOptions.SetTextHintingMode(window, TextHintingMode.Auto);
            RenderOptions.SetBitmapScalingMode(window, BitmapScalingMode.HighQuality);
            RenderOptions.SetEdgeMode(window, EdgeMode.Unspecified);
        }

        public static void EnableDarkTitleBar(Window window)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;
                int dark = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
                }
            }
            catch
            {
            }
        }

        public static Border CreateCard(UIElement child, Thickness padding)
        {
            Border wrapper = new Border();
            wrapper.Background = Brushes.Transparent;
            wrapper.BorderThickness = new Thickness(0);
            wrapper.SnapsToDevicePixels = false;

            Grid root = new Grid();
            root.Background = Brushes.Transparent;
            root.SnapsToDevicePixels = false;

            Rectangle bgRect = new Rectangle();
            bgRect.RadiusX = 10;
            bgRect.RadiusY = 10;
            bgRect.Fill = BgCard;
            bgRect.Stroke = BorderSubtle;
            bgRect.StrokeThickness = 1;
            bgRect.IsHitTestVisible = false;
            bgRect.SnapsToDevicePixels = false;
            root.Children.Add(bgRect);

            Border padBox = new Border();
            padBox.Padding = padding;
            padBox.Background = Brushes.Transparent;
            padBox.Child = child;
            root.Children.Add(padBox);

            wrapper.Child = root;
            return wrapper;
        }

        public static Border CreateStatusBadge(string text, bool isEmerald)
        {
            if (isEmerald)
            {
                return CreateBadge(text, EmeraldBg, EmeraldText, EmeraldBorder);
            }
            return CreateBadge(text, BgInput, TextSecondary, BorderControl);
        }

        public static Border CreateBadge(string text, Brush bg, Brush fg)
        {
            return CreateBadge(text, bg, fg, BorderSubtle);
        }

        public static Border CreateBadge(string text, Brush bg, Brush fg, Brush border)
        {
            Border b = new Border();
            b.Background = bg;
            b.BorderBrush = border ?? BorderSubtle;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(10);
            b.Padding = new Thickness(9, 3, 9, 3);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.SnapsToDevicePixels = false;

            TextBlock tb = new TextBlock();
            tb.Text = text ?? string.Empty;
            tb.Foreground = fg ?? TextPrimary;
            tb.FontSize = 11;
            tb.FontWeight = FontWeights.SemiBold;
            b.Child = tb;
            return b;
        }

        public static Button CreateButton(string text, bool primary)
        {
            Button btn = new Button();
            btn.Content = text ?? string.Empty;
            btn.Foreground = TextPrimary;
            btn.Background = BgInput;
            btn.BorderBrush = BorderControl;
            btn.BorderThickness = new Thickness(1);
            btn.Padding = new Thickness(13, 6, 13, 6);
            btn.FontSize = 12.5;
            btn.FontWeight = primary ? FontWeights.SemiBold : FontWeights.Medium;
            btn.Cursor = Cursors.Hand;
            btn.Template = GetSecondaryButtonTemplate();
            return btn;
        }

        public static Border CreateSidebarSelectableCard(UIElement innerContent, bool isSelected)
        {
            Color selBg = ColorFromHex("#1CFF6B1A");
            Color selBorder = ColorFromHex("#77FF6B1A");
            Color idleBg = ColorFromHex("#00FF6B1A");
            Color idleBorder = ColorFromHex("#00FF6B1A");
            Color hoverBg = ColorFromHex("#16FF6B1A");
            Color hoverBorder = ColorFromHex("#66FF6B1A");

            SolidColorBrush bgBrush = new SolidColorBrush(isSelected ? selBg : idleBg);
            SolidColorBrush borderBrush = new SolidColorBrush(isSelected ? selBorder : idleBorder);

            DropShadowEffect glow = new DropShadowEffect();
            glow.Color = ColorFromHex("#FF6B1A");
            glow.BlurRadius = 11;
            glow.ShadowDepth = 0;
            glow.Opacity = isSelected ? 0.24 : 0.0;

            Border card = new Border();
            card.Background = Brushes.Transparent;
            card.BorderThickness = new Thickness(0);
            card.Margin = new Thickness(0, 0, 0, 5);
            card.Cursor = Cursors.Hand;
            card.SnapsToDevicePixels = false;

            Grid outer = new Grid();
            outer.Background = Brushes.Transparent;
            outer.SnapsToDevicePixels = false;

            Rectangle bgRect = new Rectangle();
            bgRect.RadiusX = 8;
            bgRect.RadiusY = 8;
            bgRect.Fill = bgBrush;
            bgRect.Stroke = borderBrush;
            bgRect.StrokeThickness = 1;
            bgRect.IsHitTestVisible = false;
            bgRect.SnapsToDevicePixels = false;
            bgRect.Effect = glow;
            outer.Children.Add(bgRect);

            Grid grid = new Grid();
            grid.Margin = new Thickness(10, 8, 10, 8);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border accentBar = new Border();
            accentBar.Width = 3;
            accentBar.Height = 20;
            accentBar.CornerRadius = new CornerRadius(1.5);
            accentBar.Background = AccentOrange;
            accentBar.Margin = new Thickness(0, 0, 9, 0);
            accentBar.VerticalAlignment = VerticalAlignment.Center;
            accentBar.Opacity = isSelected ? 1.0 : 0.0;
            Grid.SetColumn(accentBar, 0);
            grid.Children.Add(accentBar);

            if (innerContent != null)
            {
                Grid.SetColumn(innerContent, 1);
                grid.Children.Add(innerContent);
            }

            outer.Children.Add(grid);
            card.Child = outer;

            if (!isSelected)
            {
                card.MouseEnter += delegate
                {
                    Duration dur = new Duration(TimeSpan.FromMilliseconds(220));
                    CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                    ColorAnimation bgAnim = new ColorAnimation(hoverBg, dur);
                    bgAnim.EasingFunction = ease;
                    bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, bgAnim);

                    ColorAnimation bdAnim = new ColorAnimation(hoverBorder, dur);
                    bdAnim.EasingFunction = ease;
                    borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, bdAnim);

                    DoubleAnimation glowAnim = new DoubleAnimation(0.26, dur);
                    glowAnim.EasingFunction = ease;
                    glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);

                    DoubleAnimation barAnim = new DoubleAnimation(0.65, dur);
                    barAnim.EasingFunction = ease;
                    accentBar.BeginAnimation(UIElement.OpacityProperty, barAnim);
                };

                card.MouseLeave += delegate
                {
                    Duration dur = new Duration(TimeSpan.FromMilliseconds(260));
                    CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                    ColorAnimation bgAnim = new ColorAnimation(idleBg, dur);
                    bgAnim.EasingFunction = ease;
                    bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, bgAnim);

                    ColorAnimation bdAnim = new ColorAnimation(idleBorder, dur);
                    bdAnim.EasingFunction = ease;
                    borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, bdAnim);

                    DoubleAnimation glowAnim = new DoubleAnimation(0.0, dur);
                    glowAnim.EasingFunction = ease;
                    glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);

                    DoubleAnimation barAnim = new DoubleAnimation(0.0, dur);
                    barAnim.EasingFunction = ease;
                    accentBar.BeginAnimation(UIElement.OpacityProperty, barAnim);
                };
            }

            return card;
        }

        public static void AttachOrangeHoverGlow(Button btn)
        {
            if (btn == null) return;

            Color baseBg = ColorFromHex("#1E2330");
            Color baseBorder = ColorFromHex("#323B50");
            Color baseFg = ColorFromHex("#F1F5F9");
            Color hoverBg = ColorFromHex("#28FF6B1A");
            Color hoverBorder = ColorFromHex("#FF6B1A");
            Color hoverFg = ColorFromHex("#FFB07A");

            SolidColorBrush bgBrush = new SolidColorBrush(baseBg);
            SolidColorBrush borderBrush = new SolidColorBrush(baseBorder);
            SolidColorBrush fgBrush = new SolidColorBrush(baseFg);

            DropShadowEffect glow = new DropShadowEffect();
            glow.Color = ColorFromHex("#FF6B1A");
            glow.BlurRadius = 12;
            glow.ShadowDepth = 0;
            glow.Opacity = 0.0;

            btn.Background = bgBrush;
            btn.BorderBrush = borderBrush;
            btn.Foreground = fgBrush;
            btn.Effect = glow;
            btn.Template = GetAnimatedGlowButtonTemplate();

            btn.MouseEnter += delegate
            {
                Duration dur = new Duration(TimeSpan.FromMilliseconds(220));
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                ColorAnimation bgAnim = new ColorAnimation(hoverBg, dur);
                bgAnim.EasingFunction = ease;
                bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, bgAnim);

                ColorAnimation bdAnim = new ColorAnimation(hoverBorder, dur);
                bdAnim.EasingFunction = ease;
                borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, bdAnim);

                ColorAnimation fgAnim = new ColorAnimation(hoverFg, dur);
                fgAnim.EasingFunction = ease;
                fgBrush.BeginAnimation(SolidColorBrush.ColorProperty, fgAnim);

                DoubleAnimation glowAnim = new DoubleAnimation(0.42, dur);
                glowAnim.EasingFunction = ease;
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);
            };

            btn.MouseLeave += delegate
            {
                Duration dur = new Duration(TimeSpan.FromMilliseconds(260));
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                ColorAnimation bgAnim = new ColorAnimation(baseBg, dur);
                bgAnim.EasingFunction = ease;
                bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, bgAnim);

                ColorAnimation bdAnim = new ColorAnimation(baseBorder, dur);
                bdAnim.EasingFunction = ease;
                borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, bdAnim);

                ColorAnimation fgAnim = new ColorAnimation(baseFg, dur);
                fgAnim.EasingFunction = ease;
                fgBrush.BeginAnimation(SolidColorBrush.ColorProperty, fgAnim);

                DoubleAnimation glowAnim = new DoubleAnimation(0.0, dur);
                glowAnim.EasingFunction = ease;
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);
            };
        }

        public static Button CreateGhostButton(string text, Brush fg)
        {
            Button btn = new Button();
            btn.Content = text ?? string.Empty;
            btn.Foreground = fg ?? TextSecondary;
            btn.Background = Brushes.Transparent;
            btn.BorderBrush = BorderSubtle;
            btn.BorderThickness = new Thickness(1);
            btn.Padding = new Thickness(11, 5.5, 11, 5.5);
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.Medium;
            btn.Cursor = Cursors.Hand;
            btn.Template = GetGhostButtonTemplate();
            return btn;
        }

        public static Button CreateEditIconButton(string tooltip)
        {
            Button btn = new Button();
            btn.Width = 28;
            btn.Height = 28;
            btn.Background = BgInput;
            btn.BorderBrush = BorderControl;
            btn.BorderThickness = new Thickness(1);
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            if (!string.IsNullOrEmpty(tooltip))
            {
                btn.ToolTip = tooltip;
            }
            btn.Template = GetEditIconButtonTemplate();

            Viewbox vb = new Viewbox();
            vb.Width = 14;
            vb.Height = 14;
            vb.Stretch = Stretch.Uniform;
            vb.SnapsToDevicePixels = true;

            Canvas c = new Canvas();
            c.Width = 24;
            c.Height = 24;
            c.SnapsToDevicePixels = true;

            Path p = new Path();
            p.Data = Geometry.Parse("M 17,3 A 2.83,2.83 0 1 1 21,7 L 7.5,20.5 L 2,22 L 3.5,16.5 Z M 15,5 L 19,9");
            p.Stroke = BrushFromHex("#E2E8F0");
            p.StrokeThickness = 1.6;
            p.StrokeLineJoin = PenLineJoin.Round;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            p.SnapsToDevicePixels = true;

            c.Children.Add(p);
            vb.Child = c;
            btn.Content = vb;
            return btn;
        }

        public static ContextMenu CreateDarkContextMenu()
        {
            ContextMenu cm = new ContextMenu();
            cm.Background = Brushes.Transparent;
            cm.BorderThickness = new Thickness(0);
            cm.HasDropShadow = false;
            cm.FocusVisualStyle = null;
            cm.Template = GetDarkContextMenuTemplate();
            return cm;
        }

        public static MenuItem CreateDarkMenuItem(string text, bool isDanger)
        {
            MenuItem mi = new MenuItem();
            mi.Header = text ?? string.Empty;
            mi.Foreground = isDanger ? RedText : TextPrimary;
            mi.FontSize = 12.5;
            mi.FontWeight = FontWeights.Medium;
            mi.Cursor = Cursors.Hand;
            mi.FocusVisualStyle = null;
            mi.Template = GetDarkMenuItemTemplate();
            return mi;
        }

        public static Separator CreateDarkMenuSeparator()
        {
            Separator sep = new Separator();
            sep.Template = GetDarkMenuSeparatorTemplate();
            return sep;
        }

        public static Button CreateTitleBarButton(string kind, bool isClose)
        {
            Button btn = new Button();
            btn.Width = 46;
            btn.Height = 38;
            btn.Foreground = TextSecondary;
            btn.Background = Brushes.Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.Template = isClose ? GetTitleBarCloseButtonTemplate() : GetTitleBarButtonTemplate();

            string geomData;
            string key = (kind ?? string.Empty).Trim().ToLowerInvariant();
            if (key == "minimize" || key == "\u2014" || key == "-")
            {
                geomData = "M 0,5 L 10,5";
            }
            else if (key == "maximize" || key == "\u25a1")
            {
                geomData = "M 0.5,0.5 L 9.5,0.5 L 9.5,9.5 L 0.5,9.5 Z";
            }
            else if (key == "close" || key == "\u2715" || key == "x" || isClose)
            {
                geomData = "M 0.5,0.5 L 9.5,9.5 M 9.5,0.5 L 0.5,9.5";
            }
            else
            {
                btn.Content = kind ?? string.Empty;
                return btn;
            }

            Canvas iconCanvas = new Canvas();
            iconCanvas.Width = 10;
            iconCanvas.Height = 10;
            iconCanvas.SnapsToDevicePixels = true;
            iconCanvas.UseLayoutRounding = true;

            Path path = new Path();
            path.Data = Geometry.Parse(geomData);
            path.StrokeThickness = 1.1;
            path.StrokeStartLineCap = PenLineCap.Round;
            path.StrokeEndLineCap = PenLineCap.Round;
            path.StrokeLineJoin = PenLineJoin.Miter;
            path.SnapsToDevicePixels = true;

            Binding strokeBind = new Binding("Foreground");
            strokeBind.RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1);
            path.SetBinding(Shape.StrokeProperty, strokeBind);

            iconCanvas.Children.Add(path);
            btn.Content = iconCanvas;
            return btn;
        }

        public static UIElement CreateNavIcon(string iconKey, Brush strokeBrush)
        {
            string key = (iconKey ?? string.Empty).Trim().ToLowerInvariant();
            double dim = 18.0;
            if (key == "display") dim = 16.0;
            else if (key == "undo") dim = 14.0;

            Viewbox vb = new Viewbox();
            vb.Width = dim;
            vb.Height = dim;
            vb.Stretch = Stretch.Uniform;
            vb.SnapsToDevicePixels = true;
            vb.UseLayoutRounding = true;
            vb.VerticalAlignment = VerticalAlignment.Center;

            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;
            canvas.SnapsToDevicePixels = true;

            string geomData;
            if (key == "profiles")
            {
                geomData =
                    "M 3,5 A 2,2 0 0 1 5,3 L 9,3 A 2,2 0 0 1 11,5 L 11,9 A 2,2 0 0 1 9,11 L 5,11 A 2,2 0 0 1 3,9 Z " +
                    "M 13,5 A 2,2 0 0 1 15,3 L 19,3 A 2,2 0 0 1 21,5 L 21,9 A 2,2 0 0 1 19,11 L 15,11 A 2,2 0 0 1 13,9 Z " +
                    "M 3,15 A 2,2 0 0 1 5,13 L 9,13 A 2,2 0 0 1 11,15 L 11,19 A 2,2 0 0 1 9,21 L 5,21 A 2,2 0 0 1 3,19 Z " +
                    "M 13,15 A 2,2 0 0 1 15,13 L 19,13 A 2,2 0 0 1 21,15 L 21,19 A 2,2 0 0 1 19,21 L 15,21 A 2,2 0 0 1 13,19 Z";
            }
            else if (key == "monitors" || key == "display")
            {
                geomData = "M 3,6 A 2,2 0 0 1 5,4 L 19,4 A 2,2 0 0 1 21,6 L 21,14 A 2,2 0 0 1 19,16 L 5,16 A 2,2 0 0 1 3,14 Z M 12,16 L 12,20 M 8,20 L 16,20";
            }
            else if (key == "undo")
            {
                geomData = "M 9,14 L 4,9 L 9,4 M 4,9 L 14.5,9 A 5.5,5.5 0 0 1 14.5,20 L 11,20";
            }
            else
            {
                geomData =
                    "M 12,15 A 3,3 0 1 0 12,9 A 3,3 0 1 0 12,15 Z " +
                    "M 19.4,15 A 1.65,1.65 0 0 0 19.73,16.82 L 19.79,16.88 A 2,2 0 0 1 16.96,19.71 L 16.9,19.65 A 1.65,1.65 0 0 0 15.08,19.32 A 1.65,1.65 0 0 0 14.08,20.83 L 14.08,21 A 2,2 0 0 1 10.08,21 L 10.08,20.91 A 1.65,1.65 0 0 0 9,19.4 A 1.65,1.65 0 0 0 7.18,19.73 L 7.12,19.79 A 2,2 0 0 1 4.29,16.96 L 4.35,16.9 A 1.65,1.65 0 0 0 4.68,15.08 A 1.65,1.65 0 0 0 3.17,14.08 L 3,14.08 A 2,2 0 0 1 3,10.08 L 3.09,10.08 A 1.65,1.65 0 0 0 4.6,9 A 1.65,1.65 0 0 0 4.27,7.18 L 4.21,7.12 A 2,2 0 0 1 7.04,4.29 L 7.1,4.35 A 1.65,1.65 0 0 0 8.92,4.68 L 9,4.68 A 1.65,1.65 0 0 0 10,3.17 L 10,3 A 2,2 0 0 1 14,3 L 14,3.09 A 1.65,1.65 0 0 0 15,4.6 A 1.65,1.65 0 0 0 16.82,4.27 L 16.88,4.21 A 2,2 0 0 1 19.71,7.04 L 19.65,7.1 A 1.65,1.65 0 0 0 19.32,8.92 L 19.32,9 A 1.65,1.65 0 0 0 20.83,10 L 21,10 A 2,2 0 0 1 21,14 L 20.91,14 A 1.65,1.65 0 0 0 19.4,15 Z";
            }

            Path path = new Path();
            path.Data = Geometry.Parse(geomData);
            path.Stroke = strokeBrush ?? TextSecondary;
            path.StrokeThickness = 1.6;
            path.StrokeLineJoin = PenLineJoin.Round;
            path.StrokeStartLineCap = PenLineCap.Round;
            path.StrokeEndLineCap = PenLineCap.Round;
            path.SnapsToDevicePixels = true;

            canvas.Children.Add(path);
            vb.Child = canvas;
            vb.Tag = path;
            return vb;
        }

        public static void SetNavIconBrush(UIElement icon, Brush brush)
        {
            Viewbox vb = icon as Viewbox;
            if (vb == null) return;
            Path path = vb.Tag as Path;
            if (path != null)
            {
                path.Stroke = brush;
            }
        }

        public static UIElement CreateAnimatedPrismLogo(double size)
        {
            Border frame = new Border();
            frame.Width = size;
            frame.Height = size;
            frame.CornerRadius = new CornerRadius(size * 0.24);
            frame.Background = BrushFromHex("#171C2A");
            frame.BorderBrush = BrushFromHex("#2D3548");
            frame.BorderThickness = new Thickness(1);
            frame.SnapsToDevicePixels = true;
            frame.UseLayoutRounding = true;

            double inner = size - 2.0;
            Canvas canvas = new Canvas();
            canvas.Width = inner;
            canvas.Height = inner;
            canvas.SnapsToDevicePixels = true;

            double cx = inner * 0.50;
            double topY = inner * 0.13;
            double botY = inner * 0.82;
            double leftX = inner * 0.13;
            double rightX = inner * 0.87;
            double midY = inner * 0.57;

            LinearGradientBrush spectrum = new LinearGradientBrush();
            spectrum.StartPoint = new Point(0, 0);
            spectrum.EndPoint = new Point(1, 1);
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#22D3EE"), 0.00));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#6366F1"), 0.17));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#EC4899"), 0.34));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#FF6B1A"), 0.50));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#FACC15"), 0.67));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#34D399"), 0.84));
            spectrum.GradientStops.Add(new GradientStop(ColorFromHex("#22D3EE"), 1.00));

            RotateTransform rot = new RotateTransform(0.0, 0.5, 0.5);
            spectrum.RelativeTransform = rot;

            DoubleAnimation spin = new DoubleAnimation(0.0, 360.0, new Duration(TimeSpan.FromSeconds(5.5)));
            spin.RepeatBehavior = RepeatBehavior.Forever;
            rot.BeginAnimation(RotateTransform.AngleProperty, spin);

            string outerGeom = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "M {0:F2},{1:F2} L {2:F2},{3:F2} L {4:F2},{3:F2} Z",
                cx, topY, rightX, botY, leftX);

            Path baseTri = new Path();
            baseTri.Data = Geometry.Parse(outerGeom);
            baseTri.Fill = spectrum;
            baseTri.Stroke = BrushFromHex("#AAFFFFFF");
            baseTri.StrokeThickness = 1.1;
            baseTri.StrokeLineJoin = PenLineJoin.Round;
            canvas.Children.Add(baseTri);

            // Left translucent glass facet sheen
            string leftFacetGeom = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "M {0:F2},{1:F2} L {0:F2},{2:F2} L {3:F2},{4:F2} Z",
                cx, topY, midY, leftX, botY);
            LinearGradientBrush sheen = new LinearGradientBrush(
                ColorFromHex("#40FFFFFF"),
                ColorFromHex("#08FFFFFF"),
                new Point(0, 0),
                new Point(1, 1));
            sheen.Freeze();

            Path leftFacet = new Path();
            leftFacet.Data = Geometry.Parse(leftFacetGeom);
            leftFacet.Fill = sheen;
            canvas.Children.Add(leftFacet);

            // Right translucent shadow facet for 3D prism depth
            string rightFacetGeom = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "M {0:F2},{1:F2} L {2:F2},{3:F2} L {0:F2},{4:F2} Z",
                cx, topY, rightX, botY, midY);
            Path rightFacet = new Path();
            rightFacet.Data = Geometry.Parse(rightFacetGeom);
            rightFacet.Fill = BrushFromHex("#18000000");
            canvas.Children.Add(rightFacet);

            // Internal crystal ridge lines
            string ridgeGeom = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "M {0:F2},{1:F2} L {0:F2},{2:F2} M {3:F2},{4:F2} L {0:F2},{2:F2} M {5:F2},{4:F2} L {0:F2},{2:F2}",
                cx, topY, midY, leftX, botY, rightX);
            Path ridges = new Path();
            ridges.Data = Geometry.Parse(ridgeGeom);
            ridges.Stroke = BrushFromHex("#55FFFFFF");
            ridges.StrokeThickness = 0.85;
            ridges.StrokeStartLineCap = PenLineCap.Round;
            ridges.StrokeEndLineCap = PenLineCap.Round;
            canvas.Children.Add(ridges);

            frame.Child = canvas;
            return frame;
        }

        public static TextBox CreateTextBox(string text)
        {
            TextBox tb = new TextBox();
            tb.Text = text ?? string.Empty;
            tb.Background = BgInput;
            tb.Foreground = TextPrimary;
            tb.CaretBrush = AccentOrange;
            tb.SelectionBrush = AccentOrange;
            tb.BorderBrush = BorderControl;
            tb.BorderThickness = new Thickness(1);
            tb.Padding = new Thickness(10, 6, 10, 6);
            tb.FontSize = 13;
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            tb.Template = GetTextBoxTemplate();
            return tb;
        }

        public static TextBox CreateNumericBox(string text)
        {
            TextBox tb = new TextBox();
            tb.Text = text ?? string.Empty;
            tb.Width = 64;
            tb.Height = 28;
            tb.Background = BgNumericInput;
            tb.Foreground = TextPrimary;
            tb.CaretBrush = AccentOrange;
            tb.SelectionBrush = AccentOrange;
            tb.BorderBrush = BorderControl;
            tb.BorderThickness = new Thickness(1);
            tb.Padding = new Thickness(4, 2, 4, 2);
            tb.FontSize = 12.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.HorizontalContentAlignment = HorizontalAlignment.Center;
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            tb.Template = GetNumericBoxTemplate();
            tb.GotKeyboardFocus += delegate { tb.SelectAll(); };
            tb.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!tb.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    tb.Focus();
                }
            };
            return tb;
        }

        public static Border CreateVibranceNumericBox(out TextBox input)
        {
            Border container = new Border();
            container.Width = 64;
            container.Height = 28;
            container.Background = Brushes.Transparent;
            container.BorderThickness = new Thickness(0);
            container.SnapsToDevicePixels = false;

            Grid outer = new Grid();
            outer.Background = Brushes.Transparent;
            outer.SnapsToDevicePixels = false;

            Rectangle bgRect = new Rectangle();
            bgRect.RadiusX = 6;
            bgRect.RadiusY = 6;
            bgRect.Fill = BgNumericInput;
            bgRect.Stroke = BorderControl;
            bgRect.StrokeThickness = 1;
            bgRect.IsHitTestVisible = false;
            bgRect.SnapsToDevicePixels = false;
            outer.Children.Add(bgRect);

            StackPanel g = new StackPanel();
            g.Orientation = Orientation.Horizontal;
            g.HorizontalAlignment = HorizontalAlignment.Center;
            g.VerticalAlignment = VerticalAlignment.Center;

            TextBox tb = new TextBox();
            tb.Background = Brushes.Transparent;
            tb.BorderThickness = new Thickness(0);
            tb.Foreground = TextPrimary;
            tb.CaretBrush = AccentOrange;
            tb.SelectionBrush = AccentOrange;
            tb.FontSize = 12.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Padding = new Thickness(0, 2, 1, 2);
            tb.HorizontalContentAlignment = HorizontalAlignment.Center;
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            tb.GotKeyboardFocus += delegate
            {
                bgRect.Stroke = AccentOrange;
                tb.SelectAll();
            };
            tb.LostKeyboardFocus += delegate
            {
                bgRect.Stroke = BorderControl;
            };
            tb.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!tb.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    tb.Focus();
                }
            };
            g.Children.Add(tb);

            TextBlock pct = new TextBlock();
            pct.Text = "%";
            pct.Foreground = TextMuted;
            pct.FontSize = 12;
            pct.FontWeight = FontWeights.Medium;
            pct.VerticalAlignment = VerticalAlignment.Center;
            pct.Margin = new Thickness(2, 0, 0, 0);
            pct.IsHitTestVisible = false;
            g.Children.Add(pct);

            outer.Children.Add(g);
            container.Child = outer;
            input = tb;
            return container;
        }

        public static CheckBox CreateToggleSwitch(string text, bool isChecked)
        {
            CheckBox cb = new CheckBox();
            cb.Content = text ?? string.Empty;
            cb.IsChecked = isChecked;
            cb.Foreground = TextPrimary;
            cb.FontSize = 13;
            cb.VerticalContentAlignment = VerticalAlignment.Center;
            cb.Cursor = Cursors.Hand;
            cb.FocusVisualStyle = null;
            cb.Template = GetToggleSwitchTemplate();
            return cb;
        }

        public static CheckBox CreateWhiteToggleSwitch(string text, bool isChecked)
        {
            return CreateToggleSwitch(text, isChecked);
        }

        public static CheckBox CreateCheckBox(string text, bool isChecked)
        {
            return CreateToggleSwitch(text, isChecked);
        }

        public static Slider CreateSlider(double min, double max, double value)
        {
            return CreateSlider(min, max, value, true, false);
        }

        public static Slider CreateSlider(double min, double max, double value, bool useOrangeFill, bool showGammaRainbow)
        {
            Slider s = new Slider();
            s.Minimum = min;
            s.Maximum = max;
            s.TickFrequency = 1;
            s.IsSnapToTickEnabled = true;
            s.Value = value;
            s.VerticalAlignment = VerticalAlignment.Center;
            s.Height = 22;
            s.Cursor = Cursors.Hand;
            s.IsMoveToPointEnabled = true;

            Color slateFill = ColorFromHex("#5A6475");
            Color slateThumbBg = ColorFromHex("#222836");
            Color slateThumbBorder = ColorFromHex("#64748B");
            Color orangeFill = ColorFromHex("#FF6B1A");
            Color orangeThumbBorder = ColorFromHex("#FF944D");

            // Unfrozen per-slider brushes so ColorAnimation never throws on frozen instances
            SolidColorBrush fillBrush = new SolidColorBrush(slateFill);
            SolidColorBrush thumbBgBrush = new SolidColorBrush(slateThumbBg);
            SolidColorBrush thumbBorderBrush = new SolidColorBrush(slateThumbBorder);

            s.Foreground = fillBrush;
            s.Background = thumbBgBrush;
            s.BorderBrush = thumbBorderBrush;
            s.Template = GetInteractiveSliderTemplate();

            bool isDragging = false;
            bool wasActive = false;

            Action updateVisualState = delegate
            {
                bool active = s.IsMouseOver || isDragging;
                if (active == wasActive) return;
                wasActive = active;

                Duration dur = new Duration(TimeSpan.FromMilliseconds(active ? 220 : 260));
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

                ColorAnimation fillAnim = new ColorAnimation(active ? orangeFill : slateFill, dur);
                fillAnim.EasingFunction = ease;
                fillBrush.BeginAnimation(SolidColorBrush.ColorProperty, fillAnim);

                ColorAnimation bgAnim = new ColorAnimation(active ? orangeFill : slateThumbBg, dur);
                bgAnim.EasingFunction = ease;
                thumbBgBrush.BeginAnimation(SolidColorBrush.ColorProperty, bgAnim);

                ColorAnimation borderAnim = new ColorAnimation(active ? orangeThumbBorder : slateThumbBorder, dur);
                borderAnim.EasingFunction = ease;
                thumbBorderBrush.BeginAnimation(SolidColorBrush.ColorProperty, borderAnim);

                Track track = s.Template.FindName("PART_Track", s) as Track;
                if (track != null && track.Thumb != null)
                {
                    DropShadowEffect glow = track.Thumb.Template.FindName("thumbGlow", track.Thumb) as DropShadowEffect;
                    if (glow != null)
                    {
                        DoubleAnimation glowAnim = new DoubleAnimation(active ? 0.55 : 0.0, dur);
                        glowAnim.EasingFunction = ease;
                        glow.BeginAnimation(DropShadowEffect.OpacityProperty, glowAnim);
                    }

                    ScaleTransform scale = track.Thumb.Template.FindName("thumbScale", track.Thumb) as ScaleTransform;
                    if (scale != null)
                    {
                        DoubleAnimation scaleAnim = new DoubleAnimation(active ? 1.12 : 1.0, dur);
                        scaleAnim.EasingFunction = ease;
                        scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                        scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                    }
                }
            };

            s.Loaded += delegate
            {
                isDragging = false;
                wasActive = false;
                fillBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                thumbBgBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                thumbBorderBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                fillBrush.Color = slateFill;
                thumbBgBrush.Color = slateThumbBg;
                thumbBorderBrush.Color = slateThumbBorder;

                Track track = s.Template.FindName("PART_Track", s) as Track;
                if (track != null && track.Thumb != null)
                {
                    DropShadowEffect glow = track.Thumb.Template.FindName("thumbGlow", track.Thumb) as DropShadowEffect;
                    if (glow != null)
                    {
                        glow.BeginAnimation(DropShadowEffect.OpacityProperty, null);
                        glow.Opacity = 0.0;
                    }
                    ScaleTransform scale = track.Thumb.Template.FindName("thumbScale", track.Thumb) as ScaleTransform;
                    if (scale != null)
                    {
                        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                        scale.ScaleX = 1.0;
                        scale.ScaleY = 1.0;
                    }
                }
            };
            s.MouseEnter += delegate { updateVisualState(); };
            s.MouseLeave += delegate { updateVisualState(); };
            s.PreviewMouseLeftButtonDown += delegate
            {
                isDragging = true;
                updateVisualState();
            };
            s.PreviewMouseLeftButtonUp += delegate
            {
                isDragging = false;
                updateVisualState();
            };
            s.LostMouseCapture += delegate
            {
                isDragging = false;
                updateVisualState();
            };
            s.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(delegate
            {
                isDragging = true;
                updateVisualState();
            }));
            s.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(delegate
            {
                isDragging = false;
                updateVisualState();
            }));

            return s;
        }

        public static Border CreateRainbowSpectrumBar()
        {
            Border bar = new Border();
            bar.Height = 4;
            bar.CornerRadius = new CornerRadius(2);
            bar.SnapsToDevicePixels = true;

            LinearGradientBrush grad = new LinearGradientBrush();
            grad.StartPoint = new Point(0, 0);
            grad.EndPoint = new Point(1, 0);
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#525C6E"), 0.0));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#D97706"), 0.22));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#EAB308"), 0.36));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#22C55E"), 0.50));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#06B6D4"), 0.62));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#3B82F6"), 0.74));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#8B5CF6"), 0.86));
            grad.GradientStops.Add(new GradientStop(ColorFromHex("#EF4444"), 1.0));
            grad.Freeze();

            bar.Background = grad;
            return bar;
        }

        public static ComboBox CreateComboBox()
        {
            ComboBox cb = new ComboBox();
            cb.Background = BgInput;
            cb.Foreground = TextPrimary;
            cb.BorderBrush = BorderControl;
            cb.BorderThickness = new Thickness(1);
            cb.Padding = new Thickness(10, 5, 8, 5);
            cb.FontSize = 12.5;
            cb.MinHeight = 30;
            cb.VerticalContentAlignment = VerticalAlignment.Center;
            cb.Cursor = Cursors.Hand;
            cb.Template = GetComboBoxTemplate();
            cb.ItemContainerStyle = GetComboBoxItemStyle();
            return cb;
        }

        public static void ApplyDarkListBoxStyle(ListBox listBox)
        {
            if (listBox == null) return;
            listBox.Background = BgCard;
            listBox.Foreground = TextPrimary;
            listBox.BorderBrush = BorderSubtle;
            listBox.BorderThickness = new Thickness(1);
            listBox.Padding = new Thickness(4);
            listBox.Resources[typeof(ScrollBar)] = GetDarkScrollBarStyle();

            const string itemStyleXaml =
@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
         TargetType='{x:Type ListBoxItem}'>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Foreground' Value='#F1F5F9'/>
    <Setter Property='Padding' Value='10,8'/>
    <Setter Property='Margin' Value='2,1'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
        <Setter.Value>
            <ControlTemplate TargetType='{x:Type ListBoxItem}'>
                <Border x:Name='bd'
                        Background='{TemplateBinding Background}'
                        BorderBrush='Transparent'
                        BorderThickness='1'
                        CornerRadius='6'
                        Padding='{TemplateBinding Padding}'
                        SnapsToDevicePixels='False'>
                    <ContentPresenter/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                        <Setter TargetName='bd' Property='Background' Value='#1E2330'/>
                    </Trigger>
                    <Trigger Property='IsSelected' Value='True'>
                        <Setter TargetName='bd' Property='Background' Value='#262C3C'/>
                        <Setter TargetName='bd' Property='BorderBrush' Value='#FF6B1A'/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>";
            listBox.ItemContainerStyle = (Style)XamlReader.Parse(itemStyleXaml);
        }

        public static void AnimateFadeSlide(UIElement element, double offsetX, int durationMs)
        {
            if (element == null) return;
            try
            {
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                Duration dur = new Duration(TimeSpan.FromMilliseconds(durationMs));

                DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, dur);
                fade.EasingFunction = ease;
                element.BeginAnimation(UIElement.OpacityProperty, fade);

                if (Math.Abs(offsetX) > 0.1)
                {
                    TranslateTransform tt = element.RenderTransform as TranslateTransform;
                    if (tt == null || tt.IsFrozen)
                    {
                        tt = new TranslateTransform();
                        element.RenderTransform = tt;
                    }
                    DoubleAnimation slide = new DoubleAnimation(offsetX, 0.0, dur);
                    slide.EasingFunction = ease;
                    tt.BeginAnimation(TranslateTransform.XProperty, slide);
                }
            }
            catch
            {
            }
        }

        public static void AnimateFadeOnly(UIElement element, double fromOpacity, int durationMs)
        {
            if (element == null) return;
            try
            {
                CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                DoubleAnimation fade = new DoubleAnimation(fromOpacity, 1.0, new Duration(TimeSpan.FromMilliseconds(durationMs)));
                fade.EasingFunction = ease;
                element.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            catch
            {
            }
        }

        public static void AnimateFadeRise(UIElement element, double offsetY, int durationMs)
        {
            if (element == null) return;
            try
            {
                QuarticEase ease = new QuarticEase { EasingMode = EasingMode.EaseOut };
                Duration dur = new Duration(TimeSpan.FromMilliseconds(durationMs));

                DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, dur);
                fade.EasingFunction = ease;
                element.BeginAnimation(UIElement.OpacityProperty, fade);

                if (Math.Abs(offsetY) > 0.1)
                {
                    TranslateTransform tt = element.RenderTransform as TranslateTransform;
                    if (tt == null || tt.IsFrozen)
                    {
                        tt = new TranslateTransform();
                        element.RenderTransform = tt;
                    }
                    DoubleAnimation rise = new DoubleAnimation(offsetY, 0.0, dur);
                    rise.EasingFunction = ease;
                    tt.BeginAnimation(TranslateTransform.YProperty, rise);
                }
            }
            catch
            {
            }
        }

        private static ControlTemplate GetSecondaryButtonTemplate()
        {
            if (_cachedSecondaryButtonTemplate != null) return _cachedSecondaryButtonTemplate;
            _cachedSecondaryButtonTemplate = BuildButtonTemplate(6, "#262C3C", "#3B445C", "#181C26", null);
            return _cachedSecondaryButtonTemplate;
        }

        private static ControlTemplate GetGhostButtonTemplate()
        {
            if (_cachedGhostButtonTemplate != null) return _cachedGhostButtonTemplate;
            _cachedGhostButtonTemplate = BuildButtonTemplate(6, "#1E2330", "#2E3548", "#171B26", null);
            return _cachedGhostButtonTemplate;
        }

        private static ControlTemplate GetEditIconButtonTemplate()
        {
            if (_cachedEditIconButtonTemplate != null) return _cachedEditIconButtonTemplate;
            _cachedEditIconButtonTemplate = BuildButtonTemplate(6, "#262C3C", "#FF6B1A", "#181C26", null);
            return _cachedEditIconButtonTemplate;
        }

        private static ControlTemplate GetAnimatedGlowButtonTemplate()
        {
            if (_cachedAnimatedGlowButtonTemplate != null) return _cachedAnimatedGlowButtonTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type Button}'>
    <Grid Background='Transparent' SnapsToDevicePixels='False'>
        <Rectangle x:Name='bd'
                   RadiusX='6'
                   RadiusY='6'
                   Fill='{TemplateBinding Background}'
                   Stroke='{TemplateBinding BorderBrush}'
                   StrokeThickness='1'
                   IsHitTestVisible='False'
                   SnapsToDevicePixels='False'/>
        <ContentPresenter Margin='{TemplateBinding Padding}'
                          HorizontalAlignment='Center'
                          VerticalAlignment='Center'/>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsPressed' Value='True'>
            <Setter TargetName='bd' Property='Opacity' Value='0.88'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";

            _cachedAnimatedGlowButtonTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedAnimatedGlowButtonTemplate;
        }

        private static ControlTemplate GetDarkContextMenuTemplate()
        {
            if (_cachedDarkContextMenuTemplate != null) return _cachedDarkContextMenuTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type ContextMenu}'>
    <Border Background='#171B26'
            BorderBrush='#2E3548'
            BorderThickness='1'
            CornerRadius='8'
            Padding='4'
            Margin='6'
            SnapsToDevicePixels='False'>
        <Border.Effect>
            <DropShadowEffect Color='#000000' BlurRadius='14' ShadowDepth='4' Opacity='0.55'/>
        </Border.Effect>
        <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
    </Border>
</ControlTemplate>";

            _cachedDarkContextMenuTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedDarkContextMenuTemplate;
        }

        private static ControlTemplate GetDarkMenuItemTemplate()
        {
            if (_cachedDarkMenuItemTemplate != null) return _cachedDarkMenuItemTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type MenuItem}'>
    <Border x:Name='bd'
            Background='Transparent'
            CornerRadius='5'
            Padding='12,7'
            Margin='0,1'
            SnapsToDevicePixels='False'>
        <ContentPresenter ContentSource='Header'
                          RecognizesAccessKey='True'
                          VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property='IsHighlighted' Value='True'>
            <Setter TargetName='bd' Property='Background' Value='#262C3C'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";

            _cachedDarkMenuItemTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedDarkMenuItemTemplate;
        }

        private static ControlTemplate GetDarkMenuSeparatorTemplate()
        {
            if (_cachedDarkMenuSeparatorTemplate != null) return _cachedDarkMenuSeparatorTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type Separator}'>
    <Border Height='1' Background='#232836' Margin='6,4'/>
</ControlTemplate>";

            _cachedDarkMenuSeparatorTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedDarkMenuSeparatorTemplate;
        }

        private static ControlTemplate BuildButtonTemplate(double radius, string hoverBg, string hoverBorder, string pressedBg, string hoverFg)
        {
            string fgTrigger = string.IsNullOrEmpty(hoverFg)
                ? string.Empty
                : string.Format("<Setter Property='Foreground' Value='{0}'/>", hoverFg);

            string xaml = string.Format(
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{{x:Type Button}}'>
    <Grid Background='Transparent' SnapsToDevicePixels='False'>
        <Rectangle x:Name='bd'
                   RadiusX='{0}'
                   RadiusY='{0}'
                   Fill='{{TemplateBinding Background}}'
                   Stroke='{{TemplateBinding BorderBrush}}'
                   StrokeThickness='1'
                   IsHitTestVisible='False'
                   SnapsToDevicePixels='False'/>
        <ContentPresenter Margin='{{TemplateBinding Padding}}'
                          HorizontalAlignment='Center'
                          VerticalAlignment='Center'/>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='bd' Property='Fill' Value='{1}'/>
            <Setter TargetName='bd' Property='Stroke' Value='{2}'/>
            {4}
        </Trigger>
        <Trigger Property='IsPressed' Value='True'>
            <Setter TargetName='bd' Property='Fill' Value='{3}'/>
        </Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'>
            <Setter TargetName='bd' Property='Stroke' Value='#FF6B1A'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>", radius, hoverBg, hoverBorder, pressedBg, fgTrigger);

            return (ControlTemplate)XamlReader.Parse(xaml);
        }

        private static ControlTemplate GetTitleBarButtonTemplate()
        {
            if (_cachedTitleBarButtonTemplate != null) return _cachedTitleBarButtonTemplate;
            _cachedTitleBarButtonTemplate = BuildTitleBarButtonTemplate("#262C3C", "#1E2330", "#F1F5F9");
            return _cachedTitleBarButtonTemplate;
        }

        private static ControlTemplate GetTitleBarCloseButtonTemplate()
        {
            if (_cachedTitleBarCloseButtonTemplate != null) return _cachedTitleBarCloseButtonTemplate;
            _cachedTitleBarCloseButtonTemplate = BuildTitleBarButtonTemplate("#E81123", "#C50F1F", "#FFFFFF");
            return _cachedTitleBarCloseButtonTemplate;
        }

        private static ControlTemplate BuildTitleBarButtonTemplate(string hoverBg, string pressedBg, string hoverFg)
        {
            string xaml = string.Format(
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{{x:Type Button}}'>
    <Border x:Name='bd'
            Background='{{TemplateBinding Background}}'
            SnapsToDevicePixels='True'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='bd' Property='Background' Value='{0}'/>
            <Setter Property='Foreground' Value='{2}'/>
        </Trigger>
        <Trigger Property='IsPressed' Value='True'>
            <Setter TargetName='bd' Property='Background' Value='{1}'/>
            <Setter Property='Foreground' Value='{2}'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>", hoverBg, pressedBg, hoverFg);

            return (ControlTemplate)XamlReader.Parse(xaml);
        }

        private static ControlTemplate GetTextBoxTemplate()
        {
            if (_cachedTextBoxTemplate != null) return _cachedTextBoxTemplate;
            _cachedTextBoxTemplate = BuildRoundedTextBoxTemplate(6, "#262C3C", "#1A1F2B");
            return _cachedTextBoxTemplate;
        }

        private static ControlTemplate GetNumericBoxTemplate()
        {
            if (_cachedNumericBoxTemplate != null) return _cachedNumericBoxTemplate;
            _cachedNumericBoxTemplate = BuildRoundedTextBoxTemplate(6, "#171B26", "#171B26");
            return _cachedNumericBoxTemplate;
        }

        private static ControlTemplate BuildRoundedTextBoxTemplate(double radius, string hoverBg, string focusBg)
        {
            string xaml = string.Format(
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{{x:Type TextBox}}'>
    <Grid Background='Transparent' SnapsToDevicePixels='False'>
        <Rectangle x:Name='tbBorder'
                   RadiusX='{0}'
                   RadiusY='{0}'
                   Fill='{{TemplateBinding Background}}'
                   Stroke='{{TemplateBinding BorderBrush}}'
                   StrokeThickness='1'
                   IsHitTestVisible='False'
                   SnapsToDevicePixels='False'/>
        <ScrollViewer x:Name='PART_ContentHost'
                      Margin='{{TemplateBinding Padding}}'
                      VerticalAlignment='Center'
                      Focusable='False'
                      HorizontalScrollBarVisibility='Hidden'
                      VerticalScrollBarVisibility='Hidden'/>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='tbBorder' Property='Stroke' Value='#475569'/>
            <Setter TargetName='tbBorder' Property='Fill' Value='{1}'/>
        </Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'>
            <Setter TargetName='tbBorder' Property='Stroke' Value='#FF6B1A'/>
            <Setter TargetName='tbBorder' Property='Fill' Value='{2}'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.45'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>", radius, hoverBg, focusBg);

            return (ControlTemplate)XamlReader.Parse(xaml);
        }

        private static ControlTemplate GetToggleSwitchTemplate()
        {
            if (_cachedToggleSwitchTemplate != null) return _cachedToggleSwitchTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type CheckBox}'>
    <StackPanel Orientation='Horizontal' VerticalAlignment='Center' Background='Transparent'>
        <Grid Width='40' Height='22' VerticalAlignment='Center' SnapsToDevicePixels='False'>
            <Rectangle x:Name='track' Width='40' Height='22' RadiusX='11' RadiusY='11'
                       Fill='#2A3346' Stroke='#46536E' StrokeThickness='1'
                       SnapsToDevicePixels='False'/>
            <Ellipse x:Name='knob' Width='16' Height='16'
                     Fill='#A3B1C6' HorizontalAlignment='Left' VerticalAlignment='Center'
                     Margin='3,0,0,0' SnapsToDevicePixels='False'>
                <Ellipse.RenderTransform>
                    <TranslateTransform x:Name='knobSlide' X='0'/>
                </Ellipse.RenderTransform>
            </Ellipse>
        </Grid>
        <ContentPresenter x:Name='cp' Margin='10,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='True'/>
    </StackPanel>
    <ControlTemplate.Triggers>
        <Trigger Property='Content' Value=''>
            <Setter TargetName='cp' Property='Visibility' Value='Collapsed'/>
        </Trigger>
        <Trigger Property='Content' Value='{x:Null}'>
            <Setter TargetName='cp' Property='Visibility' Value='Collapsed'/>
        </Trigger>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='track' Property='Fill' Value='#333F56'/>
            <Setter TargetName='knob' Property='Fill' Value='#CBD5E1'/>
        </Trigger>
        <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='track' Property='Fill' Value='#FF6B1A'/>
            <Setter TargetName='track' Property='Stroke' Value='#FF6B1A'/>
            <Setter TargetName='knob' Property='Fill' Value='#FFFFFF'/>
            <Trigger.EnterActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='knobSlide' Storyboard.TargetProperty='X' To='18' Duration='0:0:0.21'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.EnterActions>
            <Trigger.ExitActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='knobSlide' Storyboard.TargetProperty='X' To='0' Duration='0:0:0.21'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";

            _cachedToggleSwitchTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedToggleSwitchTemplate;
        }

        private static ControlTemplate GetInteractiveSliderTemplate()
        {
            if (_cachedInteractiveSliderTemplate != null) return _cachedInteractiveSliderTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type Slider}'>
    <Grid VerticalAlignment='Center' Background='Transparent' ClipToBounds='False'>
        <Border Height='4' CornerRadius='2' Margin='2,0,2,0' VerticalAlignment='Center' Background='#2A3142'/>
        <Track x:Name='PART_Track' ClipToBounds='False'>
            <Track.DecreaseRepeatButton>
                <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Focusable='False'>
                    <RepeatButton.Template>
                        <ControlTemplate TargetType='{x:Type RepeatButton}'>
                            <Grid Background='Transparent' Height='18'>
                                <Border Height='4' CornerRadius='2,0,0,2' Margin='2,0,-6,0' VerticalAlignment='Center'
                                        Background='{Binding Foreground, RelativeSource={RelativeSource AncestorType={x:Type Slider}}}'/>
                            </Grid>
                        </ControlTemplate>
                    </RepeatButton.Template>
                </RepeatButton>
            </Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton>
                <RepeatButton Command='{x:Static Slider.IncreaseLarge}' Focusable='False'>
                    <RepeatButton.Template>
                        <ControlTemplate TargetType='{x:Type RepeatButton}'>
                            <Grid Background='Transparent' Height='18'/>
                        </ControlTemplate>
                    </RepeatButton.Template>
                </RepeatButton>
            </Track.IncreaseRepeatButton>
            <Track.Thumb>
                <Thumb Width='14' Height='14' Cursor='Hand' Focusable='False' ClipToBounds='False'>
                    <Thumb.Template>
                        <ControlTemplate TargetType='{x:Type Thumb}'>
                            <Grid Background='Transparent' ClipToBounds='False'>
                                <Border x:Name='thumbCircle' Width='14' Height='14' CornerRadius='7'
                                        Background='{Binding Background, RelativeSource={RelativeSource AncestorType={x:Type Slider}}}'
                                        BorderBrush='{Binding BorderBrush, RelativeSource={RelativeSource AncestorType={x:Type Slider}}}'
                                        BorderThickness='1.5'
                                        RenderTransformOrigin='0.5,0.5'>
                                    <Border.RenderTransform>
                                        <ScaleTransform x:Name='thumbScale' ScaleX='1' ScaleY='1'/>
                                    </Border.RenderTransform>
                                    <Border.Effect>
                                        <DropShadowEffect x:Name='thumbGlow' Color='#FF6B1A' BlurRadius='9' ShadowDepth='0' Opacity='0'/>
                                    </Border.Effect>
                                </Border>
                            </Grid>
                        </ControlTemplate>
                    </Thumb.Template>
                </Thumb>
            </Track.Thumb>
        </Track>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";

            _cachedInteractiveSliderTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedInteractiveSliderTemplate;
        }

        private static ControlTemplate GetComboBoxTemplate()
        {
            if (_cachedComboBoxTemplate != null) return _cachedComboBoxTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type ComboBox}'>
    <Grid Background='Transparent' SnapsToDevicePixels='False'>
        <ToggleButton x:Name='ToggleButton'
                      Focusable='False'
                      HorizontalAlignment='Stretch'
                      VerticalAlignment='Stretch'
                      IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                      ClickMode='Press'>
            <ToggleButton.Template>
                <ControlTemplate TargetType='{x:Type ToggleButton}'>
                    <Grid Background='Transparent' SnapsToDevicePixels='False'>
                        <Rectangle x:Name='cbBorder'
                                   RadiusX='6'
                                   RadiusY='6'
                                   Fill='#1E2330'
                                   Stroke='#323B50'
                                   StrokeThickness='1'
                                   IsHitTestVisible='False'
                                   SnapsToDevicePixels='False'/>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='28'/>
                            </Grid.ColumnDefinitions>
                            <Path Grid.Column='1'
                                  HorizontalAlignment='Center'
                                  VerticalAlignment='Center'
                                  Data='M 0 0 L 4 4 L 8 0'
                                  Stroke='#8B95A5'
                                  StrokeThickness='1.5'
                                  StrokeStartLineCap='Round'
                                  StrokeEndLineCap='Round'/>
                        </Grid>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='cbBorder' Property='Fill' Value='#262C3C'/>
                            <Setter TargetName='cbBorder' Property='Stroke' Value='#3B445C'/>
                        </Trigger>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='cbBorder' Property='Stroke' Value='#FF6B1A'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </ToggleButton.Template>
        </ToggleButton>
        <ContentPresenter x:Name='ContentSite'
                          IsHitTestVisible='False'
                          Content='{TemplateBinding SelectionBoxItem}'
                          ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                          ContentTemplateSelector='{TemplateBinding ItemTemplateSelector}'
                          Margin='10,5,30,5'
                          VerticalAlignment='Center'
                          HorizontalAlignment='Left'/>
        <Popup x:Name='Popup'
               Placement='Bottom'
               VerticalOffset='4'
               IsOpen='{TemplateBinding IsDropDownOpen}'
               AllowsTransparency='True'
               Focusable='False'
               StaysOpen='False'
               PopupAnimation='Fade'>
            <Grid x:Name='DropDown'
                  SnapsToDevicePixels='True'
                  MinWidth='{TemplateBinding ActualWidth}'
                  MaxHeight='{TemplateBinding MaxDropDownHeight}'>
                <Border x:Name='DropDownBorder'
                        Background='#171B26'
                        BorderBrush='#232836'
                        BorderThickness='1'
                        CornerRadius='8'
                        Padding='4'
                        Margin='0,4,0,4'>
                    <Border.Effect>
                        <DropShadowEffect Color='#000000' BlurRadius='14' ShadowDepth='4' Opacity='0.55'/>
                    </Border.Effect>
                    <ScrollViewer SnapsToDevicePixels='True'
                                  HorizontalScrollBarVisibility='Disabled'
                                  VerticalScrollBarVisibility='Auto'>
                        <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                    </ScrollViewer>
                </Border>
            </Grid>
        </Popup>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";

            _cachedComboBoxTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedComboBoxTemplate;
        }

        private static Style GetComboBoxItemStyle()
        {
            if (_cachedComboBoxItemStyle != null) return _cachedComboBoxItemStyle;

            const string xaml =
@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
         TargetType='{x:Type ComboBoxItem}'>
    <Setter Property='Foreground' Value='#F1F5F9'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='Margin' Value='0,1'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
        <Setter.Value>
            <ControlTemplate TargetType='{x:Type ComboBoxItem}'>
                <Border x:Name='itemBorder'
                        Background='{TemplateBinding Background}'
                        CornerRadius='5'
                        Padding='{TemplateBinding Padding}'
                        SnapsToDevicePixels='False'>
                    <ContentPresenter VerticalAlignment='Center'/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                        <Setter TargetName='itemBorder' Property='Background' Value='#262C3C'/>
                    </Trigger>
                    <Trigger Property='IsSelected' Value='True'>
                        <Setter TargetName='itemBorder' Property='Background' Value='#1FFF6B1A'/>
                        <Setter Property='Foreground' Value='#FF6B1A'/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>";

            _cachedComboBoxItemStyle = (Style)XamlReader.Parse(xaml);
            return _cachedComboBoxItemStyle;
        }

        public static Style GetDarkScrollBarStyle()
        {
            if (_cachedDarkScrollBarStyle != null) return _cachedDarkScrollBarStyle;

            const string xaml =
@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
         TargetType='{x:Type ScrollBar}'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='MinWidth' Value='8'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
        <Setter.Value>
            <ControlTemplate TargetType='{x:Type ScrollBar}'>
                <Grid Background='Transparent'>
                    <Track x:Name='PART_Track' IsDirectionReversed='True'>
                        <Track.Thumb>
                            <Thumb>
                                <Thumb.Template>
                                    <ControlTemplate TargetType='{x:Type Thumb}'>
                                        <Border Background='#2E3548' CornerRadius='4' Margin='1'/>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                    </Track>
                </Grid>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>";

            _cachedDarkScrollBarStyle = (Style)XamlReader.Parse(xaml);
            return _cachedDarkScrollBarStyle;
        }
    }
}
