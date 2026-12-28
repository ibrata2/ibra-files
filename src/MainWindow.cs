// IBRA FILES — نافذة البرنامج: الرئيسية والإعدادات وحول
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace IbraFiles
{
    class MainWindow : Window
    {
        readonly Border _page = new Border(); readonly Dictionary<string, Button> _nav = new Dictionary<string, Button>(); readonly DispatcherTimer _slide = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.5) };
        public bool? MainOn; bool _busy; string _note; public List<StoreApp> Apps; readonly Dictionary<string, ImageSource> _icons = new Dictionary<string, ImageSource>(); int _idx; string _cur;

        public MainWindow(string page = "home", bool live = true)
        {
            U.Win(this, "IBRA FILES", 900, 660); MinWidth = 760; MinHeight = 560;
            var side = U.V(0); var brand = U.H(10, U.Logo(40), U.V(0, U.Tx("IBRA FILES", 16, null, true))); brand.Margin = new Thickness(8, 4, 0, 18); ((FrameworkElement)brand.Children[1]).VerticalAlignment = VerticalAlignment.Center; side.Children.Add(brand);
            foreach (var n in new[] { new[] { "home", U.I_HOME }, new[] { "settings", U.I_SET }, new[] { "about", U.I_INFO } }) { string k = n[0]; var t = U.Tx(T.S(k), 14.5, null, true); t.Foreground = null; t.ClearValue(TextBlock.ForegroundProperty); var b = U.Btn(U.H(12, U.Ic(n[1], 19), t), () => Go(k)); b.Style = (Style)U.Res["Nav"]; _nav[k] = b; side.Children.Add(b); }
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.Children.Add(new Border { BorderBrush = U.Line, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(12, 14, 12, 12), Child = side });
            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _page, Focusable = false }; Grid.SetColumn(sv, 1); g.Children.Add(sv); _page.Padding = new Thickness(26, 22, 26, 24); Content = g; _slide.Tick += (s, e) => { if (Apps != null && Apps.Count > 1 && _cur == "home") { _idx = (_idx + 1) % Apps.Count; Store(); } }; Go(page);
            if (live) { Loaded += async (s, e) => { Activate(); MainOn = await Task.Run(() => { try { return Shell.MainOn(); } catch { return false; } }); if (_cur != "about") Go(_cur); await Fetch(); }; Closed += (s, e) => _slide.Stop(); }
        }
        public void Go(string k)
        {
            _cur = k; foreach (var n in _nav) { bool on = n.Key == k; n.Value.Background = on ? U.Ac : Brushes.Transparent; n.Value.Foreground = on ? Brushes.White : U.Mut; var ic = (Viewbox)((StackPanel)n.Value.Content).Children[0]; ((System.Windows.Shapes.Path)((Canvas)ic.Child).Children[0]).Stroke = on ? Brushes.White : U.Red; }
            _page.Child = k == "home" ? Home() : k == "settings" ? Settings() : About();
        }

        Border _store;
        UIElement Home()
        {
            var hero = U.Card(U.Cols(22, U.Logo(124), null, U.V(6, U.Tx(T.S("h1"), 25, null, true), U.Tx(T.S("h2"), 14.5, U.Mut)), 1), 20); Func<string, string, string, UIElement> step = (ic, a, b) => U.Card(U.V(6, new Border { Child = U.Ic(ic, 28), HorizontalAlignment = HorizontalAlignment.Left }, U.Tx(T.S(a), 15, null, true), U.Tx(T.S(b), 13, U.Mut)), 15);
            var steps = U.Cols(12, step(U.I_COPY, "s1", "s1b"), 1, step(U.I_FOLDER, "s2", "s2b"), 1, step(U.I_PASTE, "s3", "s3b"), 1); foreach (FrameworkElement f in steps.Children) f.VerticalAlignment = VerticalAlignment.Stretch; var del = U.Card(U.Cols(14, U.Ic(U.I_TRASH, 28), null, U.V(2, U.Tx(T.S("hDel"), 15, null, true), U.Tx(T.S("hDelB"), 13, U.Mut)), 1), 15); _store = new Border(); Store(); return U.V(14, hero, Status(), steps, del, _store);
        }
        UIElement Status()
        {
            if (Shell.Win11 && MainOn == null) return U.Card(U.Tx(T.S("updWait"), 14, U.Mut)); bool on = !Shell.Win11 || MainOn == true; if (on) return U.Card(U.Cols(12, U.Ic(U.I_OK, 24, U.Good), null, U.Tx(T.S(Shell.Win11 ? "mnOn" : "mn10"), 14.5, null, true), 1), 14);
            var b = U.Btn(T.S(_busy ? "mnWait" : "mnGo"), () => Enable(), true); b.IsEnabled = !_busy; var c = U.Card(U.Cols(14, U.Ic(U.I_PASTE, 28), null, U.V(0, U.Tx(T.S("mnOff"), 15, null, true), U.Tx(_note ?? T.S("mnOffB"), 13, _note == null ? U.Mut : U.Bad)), 1, b, null), 15); c.BorderBrush = U.Ac; return c;
        }
        async void Enable() { if (_busy) return; _busy = true; _note = null; Go(_cur); string r = await Task.Run(() => { try { return Shell.InstallMain(); } catch { return "fail"; } }); _busy = false; MainOn = r == "ok"; _note = r == "ok" ? null : T.S(r == "denied" ? "mnDenied" : "mnFail"); Go(_cur); Activate(); }

        // صندوق تطبيقات IBRA: إذا ماكو إنترنت يختفي بهدوء
        async Task Fetch()
        {
            try { Apps = await Online.Latest(); } catch { Apps = null; } if (Apps == null || Apps.Count == 0) return; if (_cur == "home") Store(); _slide.Start();
            foreach (var a in Apps) try { if (!a.Icon.StartsWith("http")) continue; var d = await Online.Get(a.Icon); var i = new BitmapImage(); i.BeginInit(); i.StreamSource = new MemoryStream(d); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 128; i.EndInit(); i.Freeze(); _icons[a.Slug] = i; if (_cur == "home" && Apps[_idx] == a) Store(); } catch { }
        }
        void Store()
        {
            if (_store == null || Apps == null || Apps.Count == 0) return; var a = Apps[_idx]; ImageSource s; _icons.TryGetValue(a.Slug, out s); var img = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(13), Background = s == null ? U.Panel2 : (Brush)new ImageBrush(s) { Stretch = Stretch.UniformToFill }, FlowDirection = FlowDirection.LeftToRight };
            if (s == null) { var l = U.Tx(a.Name.Replace("IBRA", "").Trim().PadRight(1).Substring(0, 1), 24, U.Red, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; img.Child = l; }
            var dots = U.H(5); for (int i = 0; i < Apps.Count; i++) { int k = i; var d = new Border { Width = i == _idx ? 20 : 8, Height = 8, CornerRadius = new CornerRadius(4), Background = i == _idx ? U.Ac : U.Mut, Opacity = i == _idx ? 1 : .4, Cursor = Cursors.Hand }; d.MouseLeftButtonUp += (x, y) => { _idx = k; Store(); }; dots.Children.Add(d); d.Margin = new Thickness(i == 0 ? 0 : 5, 0, 0, 0); } dots.VerticalAlignment = VerticalAlignment.Center;
            var tag = U.One(a.Tag, 13, U.Mut); var b = U.Btn(T.S("view"), () => U.Url(Online.SITE + "/app/" + Uri.EscapeDataString(a.Slug))); _store.Child = U.V(8, U.Cols(10, U.Tx(T.S("apps"), 15, null, true), 1, dots, null), U.Card(U.Cols(15, img, null, new Border { VerticalAlignment = VerticalAlignment.Center, Child = U.V(0, U.One(T.Iso(a.Name), 16, null, true), tag) }, 1, b, null), 14));
        }

        UIElement Settings()
        {
            Func<string, string, string[], UIElement> seg = (k, d, o) => { var p = U.H(8); string c = Cfg.Get(k, d); for (int i = 0; i < o.Length; i += 2) { string v = o[i]; var b = U.Btn(o[i + 1], () => { if (Cfg.Get(k, d) == v) return; Cfg.Set(k, v); Reload(); }, c == v); b.MinWidth = 108; if (i > 0) b.Margin = new Thickness(8, 0, 0, 0); p.Children.Add(b); } return p; };
            var menu = U.Switch(T.S("stMenu"), _busy ? T.S("mnWait") : _note ?? T.S("stMenuB"), MainOn == true, on => { if (on) Enable(); else { _busy = true; Go("settings"); Task.Run(() => Shell.TurnOffMain()).ContinueWith(x => Dispatcher.Invoke(() => { _busy = false; MainOn = false; Go(_cur); })); } }); menu.IsEnabled = !_busy && MainOn != null;
            var upd = new Border(); Action idle = null; idle = () => upd.Child = U.Cols(12, U.Tx(T.F("ver", T.Ltr(Shell.Version)), 14, U.Mut), 1, U.Btn(T.S("updChk"), () => Check(upd)), null); idle();
            return U.V(14, U.Tx(T.S("settings"), 23, null, true), U.Card(U.V(0, Shell.Win11 ? menu : null, U.Switch(T.S("stHot"), T.S("stHotB"), Cfg.On("Hotkey", true), b => Shell.Hotkey(b)), U.Switch(T.S("stVer"), T.S("stVerB"), Cfg.On("Verify", false), b => Cfg.On("Verify", false, b)), U.Switch(T.S("stClose"), T.S("stCloseB"), Cfg.On("AutoClose", true), b => Cfg.On("AutoClose", true, b))), 14),
                U.Card(U.V(14, U.Cols(12, U.Tx(T.S("lang"), 14.5, null, true), 1, seg("Lang", "ar", new[] { "ar", "العربية", "en", "English" }), null), U.Cols(12, U.Tx(T.S("look"), 14.5, null, true), 1, seg("Theme", "dark", new[] { "dark", T.S("dark"), "light", T.S("light"), "auto", T.S("auto") }), null))), U.Card(upd, 14));
        }
        void Reload() { U.Load(); var w = new MainWindow(_cur, false) { MainOn = MainOn, WindowStartupLocation = WindowStartupLocation.Manual, Left = Left, Top = Top, Width = Width, Height = Height, WindowState = WindowState, Apps = Apps }; foreach (var i in _icons) w._icons[i.Key] = i.Value; w.Go(_cur); w._slide.Start(); w.Closed += (s, e) => w._slide.Stop(); Application.Current.MainWindow = w; w.Show(); Close(); }
        async void Check(Border host)
        {
            host.Child = U.Tx(T.S("updWait"), 14, U.Mut); Online.Upd u; try { u = await Online.Check(); } catch { host.Child = U.Tx(T.S("updErr"), 14, U.Bad); return; } if (u == null) { host.Child = U.Cols(12, U.Ic(U.I_OK, 22, U.Good), null, U.Tx(T.S("updNone"), 14, null, true), 1); return; }
            Button b = null; b = U.Btn(T.S(u.Url == null ? "updPage" : "updGet"), async () => { if (u.Url == null) { U.Url(Online.SITE + "/app/ibra-files"); return; } var bar = new ProgressBar { Style = (Style)U.Res["Bar"] }; host.Child = bar; try { if (await Online.Install(u, p => bar.Value = p)) Application.Current.Shutdown(); else host.Child = U.Tx(T.S("updBad"), 14, U.Bad); } catch { host.Child = U.Tx(T.S("updErr"), 14, U.Bad); } }, true); host.Child = U.Cols(12, U.Tx(T.F("updHas", T.Ltr(u.Version)), 14.5, null, true), 1, b, null);
        }

        UIElement About()
        {
            Func<string, string, string, string, UIElement> link = (ic, t, s, url) => { var b = U.Btn(U.Cols(15, U.Ic(ic, 25), null, U.V(0, U.Tx(t, 15, null, true), U.Tx(T.Ltr(s), 13, U.Mut)), 1), () => U.Url(url)); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Background = U.Panel; b.Padding = new Thickness(18, 9, 18, 9); return b; };
            var logo = U.Logo(140); logo.HorizontalAlignment = HorizontalAlignment.Center; Func<TextBlock, TextBlock> mid = t => { t.TextAlignment = TextAlignment.Center; return t; };
            var p = U.V(9, logo, U.V(0, mid(U.Tx("IBRA FILES", 30, null, true)), mid(U.Tx(T.F("ver", T.Ltr(Shell.Version)) + " — " + T.S("tag"), 14, U.Mut))), mid(U.Tx(T.S("dev"), 18, U.Red, true)), link(U.I_WEB, T.S("site"), "ibraprogram.netlify.app", Online.SITE + "/"), link(U.I_SEND, T.S("tg"), "t.me/ibraprogram", "https://t.me/ibraprogram"), link(U.I_NOTE, T.S("tt"), "ibraprogram", "https://www.tiktok.com/@ibraprogram"), mid(U.Tx(T.S("free"), 13.5, U.Mut))); p.MaxWidth = 520; return p;
        }
    }
}
