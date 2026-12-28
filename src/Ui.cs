// IBRA FILES — المظهر والعناصر المشتركة
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace IbraFiles
{
    // نص يفهم الأجزاء اللي لازم تبقى من اليسار لليمين (تاريخ، حجم، أسماء إنكليزية) ويحطها بجزء مستقل
    class Tb : TextBlock
    {
        string _t = "";
        public new string Text
        {
            get { return _t; }
            set
            {
                if (_t == value && Inlines.Count > 0) return; _t = value ?? ""; Inlines.Clear(); var b = new System.Text.StringBuilder(); int d = 0;
                Action<bool> cut = l => { if (b.Length == 0) return; var r = new System.Windows.Documents.Run(b.ToString()); if (l) r.FlowDirection = FlowDirection.LeftToRight; Inlines.Add(r); b.Clear(); };
                foreach (char c in _t) if (c == '\u2066') { if (d++ == 0) cut(false); } else if (c == '\u2069') { if (--d == 0) cut(true); } else b.Append(c); cut(false);
            }
        }
    }

    static class U
    {
        public static bool Light; public static Brush Text, Mut, Ac, Red, Good, Bad, Line, Panel, Panel2, Inset, Body; public static Color BodyColor; public static ResourceDictionary Res;
        public static readonly FontFamily Font = new FontFamily("Segoe UI, Tahoma");
        static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }

        public static void Load()
        {
            T.Ar = Cfg.Get("Lang", "ar") != "en"; string t = Cfg.Get("Theme", "dark"); Light = t == "light" || (t == "auto" && WindowsLight()); BodyColor = (Color)ColorConverter.ConvertFromString(Light ? "#F8F1F2" : "#120C0E");
            Text = B(Light ? "#26161A" : "#F3EDEE"); Mut = B(Light ? "#6B565A" : "#B3A6A9"); Ac = B(Light ? "#CF1A31" : "#E0142C"); Red = B(Light ? "#B3122A" : "#FF6B7C"); Good = B(Light ? "#0D7D4D" : "#45D99B"); Bad = B(Light ? "#B3122A" : "#FF7F8F");
            Line = B(Light ? "#22280A10" : "#1FFFFFFF"); Panel = B(Light ? "#FFFFFF" : "#1C1417"); Panel2 = B(Light ? "#F3E6E8" : "#2A2023"); Inset = B(Light ? "#EFE3E5" : "#0B0708"); Body = new SolidColorBrush(BodyColor); Body.Freeze();
            string x = XAML; foreach (var p in new[] { new[] { "$TEXT", S(Text) }, new[] { "$MUT", S(Mut) }, new[] { "$AC2", Light ? "#A50D20" : "#8F0617" }, new[] { "$AC", S(Ac) }, new[] { "$RED", S(Red) }, new[] { "$LINE2", Light ? "#73CF1A31" : "#80FF465C" }, new[] { "$LINE", S(Line) }, new[] { "$PANEL2", S(Panel2) }, new[] { "$PANEL", S(Panel) }, new[] { "$INSET", S(Inset) } }) x = x.Replace(p[0], p[1]);
            Res = (ResourceDictionary)XamlReader.Parse(x);
        }
        static string S(Brush b) { return ((SolidColorBrush)b).Color.ToString(); }
        static bool WindowsLight() { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && (int)k.GetValue("AppsUseLightTheme", 1) == 1; } catch { return false; } }

        const string XAML = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style x:Key='Focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-3' CornerRadius='11' BorderBrush='$RED' BorderThickness='2'/></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Btn' TargetType='Button'><Setter Property='Foreground' Value='$TEXT'/><Setter Property='Background' Value='$PANEL2'/><Setter Property='BorderBrush' Value='$LINE'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='18,6'/><Setter Property='MinHeight' Value='38'/><Setter Property='FontWeight' Value='Bold'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='9' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='$LINE2'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='.8'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Pri' TargetType='Button' BasedOn='{StaticResource Btn}'><Setter Property='Foreground' Value='White'/><Setter Property='BorderBrush' Value='Transparent'/><Setter Property='Background'><Setter.Value><LinearGradientBrush StartPoint='0,0' EndPoint='0,1'><GradientStop Color='$AC' Offset='0'/><GradientStop Color='$AC2' Offset='1'/></LinearGradientBrush></Setter.Value></Setter></Style>
<Style x:Key='Nav' TargetType='Button' BasedOn='{StaticResource Btn}'><Setter Property='Foreground' Value='$MUT'/><Setter Property='Background' Value='Transparent'/><Setter Property='BorderBrush' Value='Transparent'/><Setter Property='HorizontalContentAlignment' Value='Left'/><Setter Property='Padding' Value='14,8'/><Setter Property='Margin' Value='0,0,0,4'/></Style>
<Style x:Key='Sw' TargetType='CheckBox'><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='$TEXT'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions><Border x:Name='t' Width='44' Height='24' CornerRadius='12' Background='#808080' VerticalAlignment='Center'><Ellipse x:Name='k' Width='18' Height='18' Fill='White' HorizontalAlignment='Left' Margin='3,0'/></Border><ContentPresenter Grid.Column='1' Margin='14,0,0,0' VerticalAlignment='Center'/></Grid>
<ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Background' Value='$AC'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Box' TargetType='TextBox'><Setter Property='Foreground' Value='$TEXT'/><Setter Property='CaretBrush' Value='$TEXT'/><Setter Property='SelectionBrush' Value='$AC'/><Setter Property='FontSize' Value='15'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' Background='$INSET' BorderBrush='$LINE' BorderThickness='1' CornerRadius='9' Padding='9,6'><ScrollViewer x:Name='PART_ContentHost'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='$RED'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Bar' TargetType='ProgressBar'><Setter Property='Height' Value='14'/><Setter Property='Maximum' Value='1'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ProgressBar'><Grid><Border x:Name='PART_Track' Background='$PANEL2' CornerRadius='7'/><Border x:Name='PART_Indicator' HorizontalAlignment='Left' CornerRadius='7'><Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,0'><GradientStop Color='$AC2' Offset='0'/><GradientStop Color='$AC' Offset='.6'/><GradientStop Color='#FF6B7C' Offset='1'/></LinearGradientBrush></Border.Background></Border></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollBar'><Setter Property='Width' Value='10'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='4' Margin='2' Background='$MUT' Opacity='.5'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>";

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        public static T0 Win<T0>(T0 w, string title, double width, double height = 0) where T0 : Window
        {
            w.Title = title; w.Width = width; if (height > 0) w.Height = height; else w.SizeToContent = SizeToContent.Height; w.Background = Body; w.Foreground = Text; w.FontFamily = Font; w.FontSize = 14; w.FlowDirection = T.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; w.Language = XmlLanguage.GetLanguage(T.Ar ? "ar" : "en-US"); w.Resources = Res; NumberSubstitution.SetSubstitution(w, NumberSubstitutionMethod.European); w.UseLayoutRounding = true; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; w.Icon = Icon(); TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal);
            w.SourceInitialized += (s, e) => { IntPtr h = new WindowInteropHelper(w).Handle; int dark = Light ? 0 : 1, c = BodyColor.R | BodyColor.G << 8 | BodyColor.B << 16; try { DwmSetWindowAttribute(h, 20, ref dark, 4); DwmSetWindowAttribute(h, 35, ref c, 4); } catch { } }; return w;
        }
        static BitmapImage _ic; public static BitmapImage Icon() { if (_ic == null) { _ic = new BitmapImage(new Uri("pack://application:,,,/icon.png")); _ic.Freeze(); } return _ic; }
        public static Image Logo(double n) { var i = new Image { Source = Icon(), Width = n, Height = n, FlowDirection = FlowDirection.LeftToRight }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }

        public static Tb Tx(string s, double size = 14, Brush b = null, bool bold = false) { return new Tb { Text = s, FontSize = size, Foreground = b ?? Text, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap }; }
        public static Tb One(string s, double size = 14, Brush b = null, bool bold = false) { var t = Tx(s, size, b, bold); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
        public static Button Btn(object c, Action a, bool pri = false) { var b = new Button { Content = c, Style = (Style)Res[pri ? "Pri" : "Btn"] }; b.Click += (s, e) => a(); return b; }
        public static CheckBox Switch(string t, string sub, bool on, Action<bool> ch) { var c = new CheckBox { Style = (Style)Res["Sw"], IsChecked = on, Margin = new Thickness(0, 7, 0, 7), Content = sub == null ? (object)Tx(t) : V(0, Tx(t, 14, null, true), Tx(sub, 12.5, Mut)) }; c.Click += (s, e) => ch(c.IsChecked == true); return c; }
        public static StackPanel V(double gap, params UIElement[] e) { return St(Orientation.Vertical, gap, e); }
        public static StackPanel H(double gap, params UIElement[] e) { return St(Orientation.Horizontal, gap, e); }
        static StackPanel St(Orientation o, double gap, UIElement[] e) { var p = new StackPanel { Orientation = o }; bool f = true; foreach (var x in e) { if (x == null) continue; var fe = x as FrameworkElement; if (!f && gap > 0 && fe != null) { var m = fe.Margin; fe.Margin = o == Orientation.Vertical ? new Thickness(m.Left, m.Top + gap, m.Right, m.Bottom) : new Thickness(m.Left + gap, m.Top, m.Right, m.Bottom); } f = false; p.Children.Add(x); } return p; }
        public static Border Card(UIElement c, double pad = 16) { return new Border { Background = Panel, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(pad), Child = c }; }
        public static Grid Cols(double gap, params object[] e) // عناصر وعروض: رقم = نجمة، null = حسب المحتوى
        {
            var g = new Grid(); int n = 0; for (int i = 0; i < e.Length; i += 2) { if (n > 0) { g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gap) }); n++; } var w = e[i + 1]; g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == null ? GridLength.Auto : new GridLength(Convert.ToDouble(w), GridUnitType.Star) }); var el = (UIElement)e[i]; if (el is TextBlock || el is Button) ((FrameworkElement)el).VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(el, n++); g.Children.Add(el); } return g;
        }
        // أيقونات خطية بسيطة على شبكة 24
        public static Viewbox Ic(string d, double n = 20, Brush b = null) { return new Viewbox { Width = n, Height = n, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center, Child = new Canvas { Width = 24, Height = 24, Children = { new Path { Data = Geometry.Parse(d), Stroke = b ?? Red, StrokeThickness = 1.9, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round } } } }; }
        public const string I_TRASH = "M4,7 H20 M9,7 V4.5 H15 V7 M6,7 L7,20 H17 L18,7 M10,11 V16.5 M14,11 V16.5";
        public const string I_HOME = "M3,11 L12,4 L21,11 M5.5,9.5 V20 H18.5 V9.5 M10,20 V14 H14 V20", I_SET = "M4,7 H13 M17,7 H20 M4,17 H7 M11,17 H20 M15,4.5 V9.5 M9,14.5 V19.5", I_INFO = "M12,3 A9,9 0 1 1 11.99,3 M12,11 V16.5 M12,7.6 V7.7", I_OK = "M5,12.5 L10,17.5 L19.5,7", I_COPY = "M9,9 H20 V20 H9 Z M5,15 H4 V4 H15 V5", I_FOLDER = "M3,6 H9 L11,8.5 H21 V19 H3 Z", I_PASTE = "M8,5 H5 V21 H19 V5 H16 M9,3 H15 V7 H9 Z M12,10.5 V17 M9,14.3 L12,17.3 L15,14.3", I_SKIP = "M5,5 L14,12 L5,19 Z M18.5,5 V19", I_SWAP = "M4,8 H19 L15,4 M20,16 H5 L9,20", I_TWO = "M4,4 H14 V14 H4 Z M10,17.5 V20 H20 V10 H17.5 M15,12.8 V17.2 M12.8,15 H17.2", I_PEN = "M4,20 L5,15.5 L16,4.5 L19.5,8 L8.5,19 Z M14,6.5 L17.5,10", I_WEB = "M12,3 A9,9 0 1 1 11.99,3 M3,12 H21 M12,3 C7,8 7,16 12,21 C17,16 17,8 12,3", I_SEND = "M21,4 L3,11 L9,13.5 L11.5,20 Z M9,13.5 L21,4", I_NOTE = "M10,17.5 A3,3 0 1 1 9.99,17.4 M10,17.5 V4 C11,7 14,8.5 17,8.5", I_WARN = "M12,4 L22,20 H2 Z M12,10 V14.5 M12,17.2 V17.3";
        public static void Url(string u) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true }); } catch { } }
    }

    // رسالة بسيطة بهوية البرنامج
    class Msg : Window
    {
        public bool Yes;
        public Msg(string title, string body, string yes, string no = null, bool warn = true)
        {
            U.Win(this, "IBRA FILES", 460); ResizeMode = ResizeMode.NoResize; var y = U.Btn(yes, () => { Yes = true; Close(); }, true); y.IsDefault = true; y.MinWidth = 120; Button n = null; if (no != null) { n = U.Btn(no, Close); n.IsCancel = true; }
            Content = new Border { Padding = new Thickness(24), Child = U.V(18, U.Cols(16, U.Ic(warn ? U.I_WARN : U.I_INFO, 34), null, U.V(6, U.Tx(title, 18, null, true), U.Tx(body, 14, U.Mut)), 1), U.H(10, y, n)) };
            PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
        }
        public static bool Show(string t, string b, string yes, string no = null) { var m = new Msg(t, b, yes, no); m.Loaded += (s, e) => m.Activate(); m.ShowDialog(); return m.Yes; }
    }
}
