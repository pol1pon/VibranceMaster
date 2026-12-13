using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace VibranceMaster.UI
{
    public static class Theme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static readonly FontFamily AppFont = new FontFamily("Segoe UI Variable Text, Segoe UI, Arial");

        // Deep Midnight Blue + Vibrant Orange Contrast Palette (RustTweaker-inspired)
        public static readonly Brush BgWindowBrush = CreateVerticalGradient("#070C18", "#0B1326");
        public static readonly SolidColorBrush BgWindow = BrushFromHex("#080E1C");
        public static readonly SolidColorBrush BgSidebar = BrushFromHex("#0B1222");
        public static readonly SolidColorBrush BgCard = BrushFromHex("#101A30");
        public static readonly SolidColorBrush BgCardAlt = BrushFromHex("#15223D");
        public static readonly SolidColorBrush BgInput = BrushFromHex("#0C1426");
        public static readonly SolidColorBrush BgHover = BrushFromHex("#1A2A4A");
        public static readonly SolidColorBrush BorderSubtle = BrushFromHex("#1E2F50");
        public static readonly SolidColorBrush BorderAccent = BrushFromHex("#FF6B1A");

        public static readonly SolidColorBrush TextPrimary = BrushFromHex("#F1F5F9");
        public static readonly SolidColorBrush TextSecondary = BrushFromHex("#94A8C9");
        public static readonly SolidColorBrush TextMuted = BrushFromHex("#5C7194");

        // Orange Contrast Accents
        public static readonly SolidColorBrush AccentOrange = BrushFromHex("#FF6B1A");
        public static readonly SolidColorBrush AccentOrangeLight = BrushFromHex("#FF944D");
        public static readonly SolidColorBrush AccentOrangeSoftBg = BrushFromHex("#22FF6B1A");
        public static readonly SolidColorBrush AccentBlue = BrushFromHex("#38BDF8");

        public static readonly SolidColorBrush GreenText = BrushFromHex("#4ADE80");
        public static readonly SolidColorBrush GreenBg = BrushFromHex("#1A4ADE80");
        public static readonly SolidColorBrush AmberText = BrushFromHex("#FBBF24");
        public static readonly SolidColorBrush AmberBg = BrushFromHex("#1CFBBF24");
        public static readonly SolidColorBrush RedText = BrushFromHex("#FB7185");
        public static readonly SolidColorBrush RedBg = BrushFromHex("#1CFB7185");
        public static readonly SolidColorBrush NvidiaGreen = BrushFromHex("#76B900");
        public static readonly SolidColorBrush AmdRed = BrushFromHex("#EF4444");

        // Frosted Glass Brushes (Blue Glass + Orange Contrast Glass)
        public static readonly Brush GlassSurfaceBrush = CreateVerticalGradient("#2093C5FD", "#0A3B82F6");
        public static readonly Brush GlassBorderBrush = CreateVerticalGradient("#3D93C5FD", "#183B82F6");
        public static readonly Brush GlassPrimaryBrush = CreateVerticalGradient("#F0FF7A29", "#E0E65100");
        public static readonly Brush GlassPrimaryBorder = CreateVerticalGradient("#99FDBA74", "#44EA580C");
        public static readonly Brush GlassGhostBrush = CreateVerticalGradient("#1260A5FA", "#053B82F6");
        public static readonly Brush GlassActiveNavBrush = CreateHorizontalGradient("#28FF6B1A", "#0AFF6B1A");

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

        private static LinearGradientBrush CreateVerticalGradient(string topHex, string bottomHex)
        {
            LinearGradientBrush g = new LinearGradientBrush(ColorFromHex(topHex), ColorFromHex(bottomHex), new Point(0, 0), new Point(0, 1));
            g.Freeze();
            return g;
        }

        private static LinearGradientBrush CreateHorizontalGradient(string leftHex, string rightHex)
        {
            LinearGradientBrush g = new LinearGradientBrush(ColorFromHex(leftHex), ColorFromHex(rightHex), new Point(0, 0), new Point(1, 0));
            g.Freeze();
            return g;
        }

        public static void ApplySmoothTypography(Window window)
        {
            window.FontFamily = AppFont;
            window.UseLayoutRounding = true;
            window.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(window, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(window, TextRenderingMode.Grayscale);
            TextOptions.SetTextHintingMode(window, TextHintingMode.Fixed);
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

        public static Button CreateButton(string text, bool primary)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Foreground = primary ? BrushFromHex("#FFFFFF") : TextPrimary;
            btn.Background = primary ? GlassPrimaryBrush : GlassSurfaceBrush;
            btn.BorderBrush = primary ? GlassPrimaryBorder : GlassBorderBrush;
            btn.BorderThickness = new Thickness(1);
            btn.Padding = new Thickness(13, 6, 13, 6);
            btn.FontSize = 12.5;
            btn.FontWeight = primary ? FontWeights.SemiBold : FontWeights.Medium;
            btn.Cursor = System.Windows.Input.Cursors.Hand;
            ApplyGlassButtonTemplate(btn, 10);
            return btn;
        }

        public static Button CreateGhostButton(string text, Brush fg)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Foreground = fg ?? TextSecondary;
            btn.Background = GlassGhostBrush;
            btn.BorderBrush = BrushFromHex("#2660A5FA");
            btn.BorderThickness = new Thickness(1);
            btn.Padding = new Thickness(11, 5.5, 11, 5.5);
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.Medium;
            btn.Cursor = System.Windows.Input.Cursors.Hand;
            ApplyGlassButtonTemplate(btn, 10);
            return btn;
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

        public static void ApplyGlassButtonTemplate(Button btn, double radius)
        {
            string xaml = string.Format(
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{{x:Type Button}}'>
    <Border x:Name='bd'
            CornerRadius='{0}'
            Background='{{TemplateBinding Background}}'
            BorderBrush='{{TemplateBinding BorderBrush}}'
            BorderThickness='{{TemplateBinding BorderThickness}}'
            Padding='{{TemplateBinding Padding}}'
            RenderTransformOrigin='0.5,0.5'
            SnapsToDevicePixels='True'>
        <Border.RenderTransform>
            <ScaleTransform x:Name='btnScale' ScaleX='1' ScaleY='1'/>
        </Border.RenderTransform>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='bd' Property='BorderBrush' Value='#88FF8C42'/>
            <Trigger.EnterActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleX' To='1.02' Duration='0:0:0.11'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleY' To='1.02' Duration='0:0:0.11'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.EnterActions>
            <Trigger.ExitActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleX' To='1.0' Duration='0:0:0.12'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleY' To='1.0' Duration='0:0:0.12'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsPressed' Value='True'>
            <Trigger.EnterActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleX' To='0.97' Duration='0:0:0.07'/>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleY' To='0.97' Duration='0:0:0.07'/>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.EnterActions>
            <Trigger.ExitActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleX' To='1.0' Duration='0:0:0.10'/>
                        <DoubleAnimation Storyboard.TargetName='btnScale' Storyboard.TargetProperty='ScaleY' To='1.0' Duration='0:0:0.10'/>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>", radius);

            btn.Template = (ControlTemplate)XamlReader.Parse(xaml);
        }

        private static ControlTemplate _cachedRoundedTextBoxTemplate;

        private static ControlTemplate CreateRoundedTextBoxTemplate(double radius)
        {
            if (radius == 9 && _cachedRoundedTextBoxTemplate != null) return _cachedRoundedTextBoxTemplate;

            string xaml = string.Format(
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{{x:Type TextBox}}'>
    <Border x:Name='tbBorder'
            CornerRadius='{0}'
            Background='{{TemplateBinding Background}}'
            BorderBrush='{{TemplateBinding BorderBrush}}'
            BorderThickness='{{TemplateBinding BorderThickness}}'
            SnapsToDevicePixels='True'>
        <ScrollViewer x:Name='PART_ContentHost'
                      Margin='0'
                      VerticalAlignment='Center'
                      Focusable='False'
                      HorizontalScrollBarVisibility='Hidden'
                      VerticalScrollBarVisibility='Hidden'/>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property='IsKeyboardFocused' Value='True'>
            <Setter TargetName='tbBorder' Property='BorderBrush' Value='#CCFF6B1A'/>
            <Setter TargetName='tbBorder' Property='Background' Value='#1D2B4A'/>
        </Trigger>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='tbBorder' Property='BorderBrush' Value='#4D93C5FD'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>", radius);

            ControlTemplate tpl = (ControlTemplate)XamlReader.Parse(xaml);
            if (radius == 9) _cachedRoundedTextBoxTemplate = tpl;
            return tpl;
        }

        public static TextBox CreateTextBox(string text)
        {
            TextBox tb = new TextBox();
            tb.Text = text ?? string.Empty;
            tb.Background = BrushFromHex("#141F38");
            tb.Foreground = TextPrimary;
            tb.CaretBrush = AccentOrange;
            tb.BorderBrush = BrushFromHex("#263B63");
            tb.BorderThickness = new Thickness(1);
            tb.Padding = new Thickness(10, 6, 10, 6);
            tb.FontSize = 13;
            tb.Template = CreateRoundedTextBoxTemplate(9);
            return tb;
        }

        public static TextBox CreateNumericBox(string text)
        {
            TextBox tb = new TextBox();
            tb.Text = text ?? string.Empty;
            tb.Background = BrushFromHex("#14203A");
            tb.Foreground = TextPrimary;
            tb.CaretBrush = AccentOrange;
            tb.BorderBrush = BrushFromHex("#283E68");
            tb.BorderThickness = new Thickness(1);
            tb.Padding = new Thickness(4, 3.5, 4, 3.5);
            tb.FontSize = 12.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.HorizontalContentAlignment = HorizontalAlignment.Center;
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            tb.Template = CreateRoundedTextBoxTemplate(8);
            tb.GotKeyboardFocus += delegate { tb.SelectAll(); };
            tb.PreviewMouseLeftButtonDown += delegate(object sender, System.Windows.Input.MouseButtonEventArgs e)
            {
                if (!tb.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    tb.Focus();
                }
            };
            return tb;
        }

        private static ControlTemplate _cachedToggleSwitchTemplate;

        private static ControlTemplate CreateToggleSwitchTemplate()
        {
            if (_cachedToggleSwitchTemplate != null) return _cachedToggleSwitchTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type CheckBox}'>
    <StackPanel Orientation='Horizontal' VerticalAlignment='Center' Background='Transparent'>
        <Border x:Name='track' Width='36' Height='20' CornerRadius='10'
                Background='#1A2845' BorderBrush='#2C416B' BorderThickness='1'
                VerticalAlignment='Center'>
            <Border x:Name='knob' Width='14' Height='14' CornerRadius='7'
                    Background='#CBD5E1' HorizontalAlignment='Left' Margin='2,0,0,0'>
                <Border.RenderTransform>
                    <TranslateTransform x:Name='knobSlide' X='0'/>
                </Border.RenderTransform>
            </Border>
        </Border>
        <ContentPresenter Margin='9,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='True'/>
    </StackPanel>
    <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='track' Property='Background'>
                <Setter.Value>
                    <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                        <GradientStop Color='#FF6B1A' Offset='0'/>
                        <GradientStop Color='#FF9436' Offset='1'/>
                    </LinearGradientBrush>
                </Setter.Value>
            </Setter>
            <Setter TargetName='track' Property='BorderBrush' Value='#88FDBA74'/>
            <Setter TargetName='knob' Property='Background' Value='#FFFFFF'/>
            <Trigger.EnterActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='knobSlide' Storyboard.TargetProperty='X' To='16' Duration='0:0:0.15'>
                            <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                    </Storyboard>
                </BeginStoryboard>
            </Trigger.EnterActions>
            <Trigger.ExitActions>
                <BeginStoryboard>
                    <Storyboard>
                        <DoubleAnimation Storyboard.TargetName='knobSlide' Storyboard.TargetProperty='X' To='0' Duration='0:0:0.15'>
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

        public static CheckBox CreateToggleSwitch(string text, bool isChecked)
        {
            CheckBox cb = new CheckBox();
            cb.Content = text;
            cb.IsChecked = isChecked;
            cb.Foreground = TextPrimary;
            cb.FontSize = 13;
            cb.VerticalContentAlignment = VerticalAlignment.Center;
            cb.Cursor = System.Windows.Input.Cursors.Hand;
            cb.Template = CreateToggleSwitchTemplate();
            return cb;
        }

        public static CheckBox CreateCheckBox(string text, bool isChecked)
        {
            return CreateToggleSwitch(text, isChecked);
        }

        public static Slider CreateSlider(double min, double max, double value)
        {
            Slider s = new Slider();
            s.Minimum = min;
            s.Maximum = max;
            s.TickFrequency = 1;
            s.IsSnapToTickEnabled = true;
            s.Value = value;
            s.VerticalAlignment = VerticalAlignment.Center;
            s.Height = 22;
            s.Cursor = System.Windows.Input.Cursors.Hand;
            s.Template = CreateGlassSliderTemplate();
            return s;
        }

        private static ControlTemplate _cachedGlassSliderTemplate;

        private static ControlTemplate CreateGlassSliderTemplate()
        {
            if (_cachedGlassSliderTemplate != null) return _cachedGlassSliderTemplate;

            const string xaml =
@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                   TargetType='{x:Type Slider}'>
    <Grid VerticalAlignment='Center' Background='Transparent'>
        <Border Height='6' CornerRadius='3' VerticalAlignment='Center'
                Background='#1B2A4A' BorderBrush='#2C416B' BorderThickness='1'/>
        <Track x:Name='PART_Track'>
            <Track.DecreaseRepeatButton>
                <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Focusable='False'>
                    <RepeatButton.Template>
                        <ControlTemplate TargetType='{x:Type RepeatButton}'>
                            <Grid Background='Transparent' Height='18'>
                                <Border Height='6' CornerRadius='3,0,0,3' VerticalAlignment='Center'>
                                    <Border.Background>
                                        <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                                            <GradientStop Color='#F0FF5E1A' Offset='0'/>
                                            <GradientStop Color='#F5FFA02E' Offset='1'/>
                                        </LinearGradientBrush>
                                    </Border.Background>
                                </Border>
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
                <Thumb Width='18' Height='18' Cursor='Hand' Focusable='False'>
                    <Thumb.Template>
                        <ControlTemplate TargetType='{x:Type Thumb}'>
                            <Border x:Name='thumbGlass' Width='15' Height='15' CornerRadius='8'
                                    BorderBrush='#CCFED7AA' BorderThickness='1'
                                    RenderTransformOrigin='0.5,0.5'>
                                <Border.RenderTransform>
                                    <ScaleTransform x:Name='thumbScale' ScaleX='1' ScaleY='1'/>
                                </Border.RenderTransform>
                                <Border.Background>
                                    <LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
                                        <GradientStop Color='#FAFFFFFF' Offset='0'/>
                                        <GradientStop Color='#DCE2E8F0' Offset='1'/>
                                    </LinearGradientBrush>
                                </Border.Background>
                                <Border.Effect>
                                    <DropShadowEffect Color='#FF6B1A' BlurRadius='10' ShadowDepth='0' Opacity='0.58'/>
                                </Border.Effect>
                                <Border Width='5' Height='5' CornerRadius='2.5' Background='#FF6B1A'
                                        HorizontalAlignment='Center' VerticalAlignment='Center'/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property='IsMouseOver' Value='True'>
                                    <Setter TargetName='thumbGlass' Property='BorderBrush' Value='#FFFFFFFF'/>
                                    <Trigger.EnterActions>
                                        <BeginStoryboard>
                                            <Storyboard>
                                                <DoubleAnimation Storyboard.TargetName='thumbScale' Storyboard.TargetProperty='ScaleX' To='1.18' Duration='0:0:0.12'>
                                                    <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                                                </DoubleAnimation>
                                                <DoubleAnimation Storyboard.TargetName='thumbScale' Storyboard.TargetProperty='ScaleY' To='1.18' Duration='0:0:0.12'>
                                                    <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                                                </DoubleAnimation>
                                            </Storyboard>
                                        </BeginStoryboard>
                                    </Trigger.EnterActions>
                                    <Trigger.ExitActions>
                                        <BeginStoryboard>
                                            <Storyboard>
                                                <DoubleAnimation Storyboard.TargetName='thumbScale' Storyboard.TargetProperty='ScaleX' To='1.0' Duration='0:0:0.12'>
                                                    <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                                                </DoubleAnimation>
                                                <DoubleAnimation Storyboard.TargetName='thumbScale' Storyboard.TargetProperty='ScaleY' To='1.0' Duration='0:0:0.12'>
                                                    <DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction>
                                                </DoubleAnimation>
                                            </Storyboard>
                                        </BeginStoryboard>
                                    </Trigger.ExitActions>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Thumb.Template>
                </Thumb>
            </Track.Thumb>
        </Track>
    </Grid>
</ControlTemplate>";

            _cachedGlassSliderTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _cachedGlassSliderTemplate;
        }

        public static Border CreateBadge(string text, Brush bg, Brush fg)
        {
            Border b = new Border();
            b.Background = bg;
            b.BorderBrush = BrushFromHex("#2460A5FA");
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(7);
            b.Padding = new Thickness(8, 2, 8, 2);
            b.VerticalAlignment = VerticalAlignment.Center;

            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.Foreground = fg;
            tb.FontSize = 11;
            tb.FontWeight = FontWeights.SemiBold;
            b.Child = tb;
            return b;
        }
    }
}
