// IBRA FILES — نافذة النسخ الصغيرة ونافذة الملف الموجود
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace IbraFiles
{
    class JobWindow : Window
    {
        readonly Engine _e; readonly uint _clip; readonly Stopwatch _sw = new Stopwatch(); readonly DispatcherTimer _t; readonly Queue<double[]> _hist = new Queue<double[]>(); bool _done;
        readonly TextBlock _title, _pct, _cur, _speed, _left, _files, _size; readonly ProgressBar _bar; readonly Border _root; Button _pause, _cancel; bool _retry; public int Code;

        public JobWindow(Engine e, uint clip)
        {
            _e = e; _clip = clip; _e.Ask = c => { Answer a = null; Dispatcher.Invoke(() => { _sw.Stop(); var w = new ConflictWindow(c) { Owner = this }; w.ShowDialog(); a = w.Result; _sw.Start(); Activate(); }); return a; };
            U.Win(this, "IBRA FILES", 540); ResizeMode = ResizeMode.CanMinimize; TaskbarItemInfo = new TaskbarItemInfo();
            _title = U.Tx(T.S("scan"), 17, null, true); _title.TextAlignment = TextAlignment.Center; var dest = U.One(T.S("to") + " " + T.Ltr(e.Dest), 13, U.Mut); dest.TextAlignment = TextAlignment.Center; dest.ToolTip = e.Dest;
            _pct = U.Tx("\u2026", 46, null, true); _pct.TextAlignment = TextAlignment.Center; _pct.FlowDirection = FlowDirection.LeftToRight; _pct.LineHeight = 60; _bar = new ProgressBar { Style = (Style)U.Res["Bar"] };
            _cur = U.One(" ", 13, U.Mut); _cur.TextAlignment = TextAlignment.Center; _speed = U.One("—", 15, null, true); _left = U.One("—", 15, null, true); _files = U.One("—", 15, null, true); _size = U.One("—", 15, null, true);
            _pause = U.Btn(T.S("pause"), TogglePause); _cancel = U.Btn(T.S("cancel"), DoCancel); var btns = U.H(10, _pause, _cancel); btns.HorizontalAlignment = HorizontalAlignment.Center;
            _root = new Border { Padding = new Thickness(26, 16, 26, 22), Child = U.V(10, _title, dest, _pct, _bar, _cur, U.Cols(8, Stat("speed", _speed), 1, Stat("left", _left), 1, Stat("files", _files), 1.3, Stat("size", _size), 1.9), btns) }; Content = _root;
            _t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; _t.Tick += (s, a) => Tick(); Loaded += (s, a) => { if (_demo) return; Activate(); Start(); }; Closing += (s, a) => { if (!_done) { a.Cancel = true; DoCancel(); } };
            PreviewKeyDown += (s, a) => { if (a.Key == Key.Escape) Close(); else if (a.Key == Key.Space && !_done) { TogglePause(); a.Handled = true; } };
        }
        static FrameworkElement Stat(string k, TextBlock v) { var l = U.Tx(T.S(k), 12, U.Mut); l.TextAlignment = v.TextAlignment = TextAlignment.Center; return U.V(0, l, v); }
        void TogglePause() { if (_e.Paused) { _e.Resume(); _sw.Start(); _hist.Clear(); } else { _e.Pause(); _sw.Stop(); } _pause.Content = T.S(_e.Paused ? "resume" : "pause"); Tick(); }
        void DoCancel() { _cancel.IsEnabled = _pause.IsEnabled = false; _e.Cancel(); }

        void Start()
        {
            _done = false; _sw.Start(); _t.Start(); var th = new Thread(() => { string crash = null; try { if (_retry) _e.Retry(); else _e.Run(); } catch (Exception x) { crash = x.ToString(); } Dispatcher.BeginInvoke(new Action(() => Finished(crash))); }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start();
        }
        bool _demo;
        public void Demo() { _demo = true; _title.Text = T.S("copying"); _pct.Text = "64%"; _bar.Value = .64; _cur.Text = T.Iso("فيديو الافتتاح.mp4"); _speed.Text = T.Ltr(T.Bytes(1.9e8) + "/s"); _left.Text = T.Time(17); _files.Text = T.Ltr("812 / 1,250"); _size.Text = T.Ltr(T.Bytes(5.1e9) + " / " + T.Bytes(7.9e9)); }
        string Name() { string c = _e.Current; return string.IsNullOrEmpty(c) ? " " : T.Iso(Native.Leaf(c)); }
        public void Tick()
        {
            if (_done) return; var ph = _e.Phase; _cur.Text = Name(); if (ph == Phase.Scan) { _files.Text = _e.TotalFiles > 0 ? T.Ltr(_e.TotalFiles.ToString("N0", CultureInfo.InvariantCulture)) : "—"; return; }
            double work = _e.Work, total = Math.Max(1, _e.TotalWork), p = Math.Max(0, Math.Min(1, work / total)), now = _sw.Elapsed.TotalSeconds; _bar.Value = p; _pct.Text = (int)(p * 100) + "%"; Title = (int)(p * 100) + "% — IBRA FILES"; TaskbarItemInfo.ProgressValue = p; TaskbarItemInfo.ProgressState = _e.Paused ? TaskbarItemProgressState.Paused : TaskbarItemProgressState.Normal;
            _title.Text = T.S(_e.Paused ? "paused" : ph == Phase.Verify ? "verifying" : _e.Move ? "moving" : "copying"); _files.Text = T.Ltr(_e.Files.ToString("N0", CultureInfo.InvariantCulture) + " / " + _e.TotalFiles.ToString("N0", CultureInfo.InvariantCulture)); _size.Text = T.Ltr(T.Bytes(_e.Bytes) + " / " + T.Bytes(_e.TotalBytes));
            if (_e.Paused) { _left.Text = "—"; _speed.Text = "—"; return; }
            _hist.Enqueue(new[] { now, _e.Bytes, work }); while (_hist.Count > 2 && now - _hist.Peek()[0] > 4) _hist.Dequeue(); var f = _hist.Peek(); double dt = now - f[0]; if (dt < .5) return;
            double bs = (_e.Bytes - f[1]) / dt, ws = (work - f[2]) / dt; _speed.Text = T.Ltr(T.Bytes(Math.Max(0, bs)) + "/s"); _left.Text = ws > 0 ? T.Time((total - work) / ws) : "—";
        }

        void Finished(string crash)
        {
            _t.Stop(); _sw.Stop(); Tick(); _done = true; var f = _e.Failures; _cur.Text = ""; Title = "IBRA FILES";
            // بعد النقل ننظف الحافظة، مثل ما يسوي المستكشف
            if (_e.Move && !_e.Cancelled && f.Count == 0 && crash == null && !_e.NoSpace && _clip != 0 && Native.GetClipboardSequenceNumber() == _clip) try { Clipboard.Clear(); } catch { }
            if (crash != null) { Code = 1; Result(T.S("cancelled"), crash.Split('\n')[0], false); return; }
            if (_e.NoSpace) { Code = 1; Result(T.S("nospT"), T.F("nospB", T.Bytes(_e.NeedSpace), T.Bytes(_e.FreeSpace)), false); return; }
            if (_e.Cancelled) { Code = 1; if (_e.Files == 0) { Close(); return; } Result(T.S("cancelled"), T.S("cancelNote"), false); return; }
            string sum = T.F("sumDone", T.Ltr(_e.Files.ToString("N0", CultureInfo.InvariantCulture)), T.Bytes(_e.Bytes), T.Time(Math.Max(1, _sw.Elapsed.TotalSeconds))); if (_e.Skipped > 0) sum += "\n" + T.F("skippedN", T.Ltr(_e.Skipped.ToString())); if (_e.Files == 0 && f.Count == 0 && _e.Skipped > 0) sum = T.F("skippedN", T.Ltr(_e.Skipped.ToString()));
            if (f.Count > 0) { Code = 1; Result(T.F("partial", T.Ltr(f.Count.ToString())), sum, false); return; }
            _bar.Value = 1; Result(T.S(_e.Move ? "doneMove" : "doneCopy"), sum, true); if (Cfg.On("AutoClose", true)) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) }; t.Tick += (s, e) => { t.Stop(); if (!IsMouseOver) Close(); else MouseLeave += (x, y) => Close(); }; t.Start(); }
        }
        public void Result(string title, string body, bool ok)
        {
            TaskbarItemInfo.ProgressState = ok ? TaskbarItemProgressState.None : TaskbarItemProgressState.Error; TaskbarItemInfo.ProgressValue = 1; var tt = U.Tx(title, 19, null, true); var bb = U.Tx(body, 14, U.Mut); tt.TextAlignment = bb.TextAlignment = TextAlignment.Center; UIElement list = null;
            if (_e.Failures.Count > 0)
            {
                var p = new StackPanel(); foreach (var x in _e.Failures.Take(200)) { var n = U.One(T.Iso(Native.Leaf(x.Path)), 13.5, null, true); n.ToolTip = x.Path; var r = U.V(0, n, U.Tx(T.Error(x), 12.5, U.Bad)); r.Margin = new Thickness(0, 0, 0, 9); p.Children.Add(r); }
                list = new Border { Background = U.Inset, CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 8, 4), Child = new ScrollViewer { MaxHeight = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = p } };
            }
            var bs = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center }; Action<Button> add = b => { b.Margin = new Thickness(5, 0, 5, 6); bs.Children.Add(b); };
            if (_e.CanRetry) add(U.Btn(T.S("retry"), () => { _retry = true; Content = _root; _hist.Clear(); _sw.Reset(); Title = "IBRA FILES"; Start(); }, true)); add(U.Btn(T.S("open"), () => { try { Process.Start("explorer.exe", "\"" + _e.Dest + "\""); } catch { } Close(); })); if (_e.Failures.Count > 0) add(U.Btn(T.S("copyRep"), () => { try { Clipboard.SetText(string.Join("\r\n", _e.Failures.Select(x => x.Path + "\t" + T.Error(x)))); } catch { } }));
            var c = U.Btn(T.S("close"), Close, !_e.CanRetry); add(c); var ic = U.Ic(ok ? U.I_OK : U.I_WARN, 54, ok ? U.Good : U.Red); ic.HorizontalAlignment = HorizontalAlignment.Center;
            Content = new Border { Padding = new Thickness(26, 20, 26, 16), Child = U.V(12, ic, U.V(2, tt, bb), list, bs) }; c.Focus();
        }
    }

    class ConflictWindow : Window
    {
        public Answer Result; readonly Conflict _c; readonly CheckBox _all; readonly Border _foot; readonly UIElement _choices; readonly bool _dir;
        public ConflictWindow(Conflict c)
        {
            _c = c; _dir = c.New.Dir; U.Win(this, "IBRA FILES", 640); ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
            var name = U.One(T.Iso(Native.Leaf(c.Old.Path)), 15, U.Red, true); name.ToolTip = c.Old.Path; bool same = !_dir && c.New.Size == c.Old.Size && Math.Abs((c.New.Written - c.Old.Written).TotalSeconds) < 3;
            var head = U.V(0, U.Tx(T.S(_dir ? "cfTd" : "cfT"), 19, null, true), name, same ? U.Tx(T.S("identical"), 13, U.Good) : null); var cards = U.Cols(12, Side(c.New, c.Old, "new"), 1, Side(c.Old, c.New, "old"), 1);
            _all = U.Switch(T.S(_dir ? "allD" : "allF"), null, false, b => { }); Button first = null; var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); g.RowDefinitions.Add(new RowDefinition()); g.RowDefinitions.Add(new RowDefinition()); int n = 0;
            Action<string, string, Action, bool, bool> add = (k, ic, a, pri, en) => { var b = U.Btn(U.Cols(12, U.Ic(ic, 24, pri ? Brushes.White : U.Red), null, U.V(0, U.Tx(T.S(k), 15, pri ? Brushes.White : null, true), U.Tx(T.S(k + "S"), 12, pri ? Brushes.White : U.Mut)), 1), a, pri); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(14, 8, 14, 8); b.IsEnabled = en; b.Margin = new Thickness(n % 2 * 5, n / 2 * 10, (1 - n % 2) * 5, 0); Grid.SetColumn(b, n % 2); Grid.SetRow(b, n / 2); n++; g.Children.Add(b); if (first == null && en) first = b; };
            add(_dir ? "merge" : "replace", _dir ? U.I_FOLDER : U.I_SWAP, () => Done(Act.Replace), true, c.CanReplace); add("skip", U.I_SKIP, () => Done(Act.Skip), false, true); add("both", U.I_TWO, () => Done(Act.KeepBoth), false, true); add("rename", U.I_PEN, ShowRename, false, true);
            _choices = g; _foot = new Border { Child = g }; var cancel = U.Btn(T.S("cancel"), Close); cancel.IsCancel = true; Content = new Border { Padding = new Thickness(24, 16, 24, 20), Child = U.V(14, head, cards, _foot, U.Cols(10, _all, 1, cancel, null)) }; Loaded += (s, e) => { Activate(); first.Focus(); };
        }
        void Done(Act a, string name = null, string suffix = null) { Result = new Answer { Act = a, All = _all.IsChecked == true, Name = name, Suffix = suffix }; Close(); }
        FrameworkElement Side(Info x, Info o, string k)
        {
            UIElement pic = new Border { Width = 92, Height = 92, Background = U.Inset, CornerRadius = new CornerRadius(9), Child = Thumb.Image(x.Path, 84), ClipToBounds = true }; var tags = U.H(6); if (x.Written > o.Written.AddSeconds(2)) tags.Children.Add(Tag("newer")); if (!x.Dir && !o.Dir && x.Size > o.Size) tags.Children.Add(Tag("larger"));
            return U.Card(U.Cols(13, pic, null, U.V(1, U.Tx(T.S(k), 15, null, true), x.Dir ? null : U.Tx(T.Bytes(x.Size), 13.5), U.Tx(T.Ltr(x.Written.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)), 13, U.Mut), tags), 1), 12);
        }
        static Border Tag(string k) { return new Border { Background = U.Ac, CornerRadius = new CornerRadius(8), Padding = new Thickness(9, 0, 9, 1), Margin = new Thickness(0, 3, 5, 0), Child = U.Tx(T.S(k), 12, Brushes.White, true) }; }

        public void ShowRename()
        {
            bool all = _all.IsChecked == true; string b, ext, full = Native.Leaf(_c.Old.Path), dir = Native.Parent(_c.Old.Path); Engine.Split(Native.Leaf(_c.New.Path), _dir, out b, out ext); if (full != Native.Leaf(_c.New.Path)) Engine.Split(full, _dir, out b, out ext);
            var box = new TextBox { Style = (Style)U.Res["Box"], Text = all ? T.S("rnDef") : b }; var err = U.Tx("", 13, U.Bad); var ex = U.Tx("", 13, U.Mut); Button ok = null; string fb = b, fe = ext;
            Func<string> build = () => all ? fb + " - " + box.Text.Trim() + fe : box.Text.Trim() + fe;
            Action check = () => { string n = build(), bad = string.IsNullOrWhiteSpace(box.Text) ? "nmEmpty" : Engine.BadName(n); if (bad == null && !all && Native.Exists(Native.Join(dir, n))) bad = "nmTaken"; err.Text = bad == null || (bad == "nmTaken" && box.Text == fb) ? "" : T.S(bad); err.Visibility = err.Text == "" ? Visibility.Collapsed : Visibility.Visible; ex.Text = T.F("rnEx", T.Iso(n)); ok.IsEnabled = bad == null; };
            Action go = () => { check(); if (ok.IsEnabled) Done(Act.Rename, all ? null : build(), all ? box.Text.Trim() : null); }; ok = U.Btn(T.S("save"), go, true); var back = U.Btn(T.S("back"), () => { _all.IsEnabled = true; _foot.Child = _choices; }); box.TextChanged += (s, e) => check(); box.KeyDown += (s, e) => { if (e.Key == Key.Enter) { go(); e.Handled = true; } };
            UIElement row = all || fe == "" ? (UIElement)box : U.Cols(8, box, 1, new Border { VerticalAlignment = VerticalAlignment.Center, Child = U.Tx(T.Ltr(fe), 16, U.Red, true) }, null); if (!all && fe != "") ((Grid)row).FlowDirection = FlowDirection.LeftToRight; // الصيغة دائماً على يمين الاسم
            _all.IsEnabled = false; _foot.Child = U.Card(U.V(8, U.Tx(T.S(all ? "rnAll" : "rnLabel"), 13, U.Mut, true), row, err, all ? ex : null, U.H(10, ok, back))); check(); Dispatcher.BeginInvoke(new Action(() => { box.Focus(); box.SelectAll(); }), DispatcherPriority.Input);
        }
    }

    // الصورة المصغرة من الويندوز نفسه: صور وفيديو وأيقونات
    static class Thumb
    {
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int X, Y; }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")] interface IFactory { [PreserveSig] int GetImage(SZ s, int flags, out IntPtr h); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string p, IntPtr bc, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IFactory o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        static readonly string[] PICS = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic" };
        static Image Make(ImageSource s, double n) { var i = new Image { Source = s, MaxWidth = n, MaxHeight = n, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
        public static UIElement Image(string p, double n)
        {
            if (PICS.Contains(Path.GetExtension(p).ToLowerInvariant())) try { using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new BitmapImage(); b.BeginInit(); b.StreamSource = f; b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 200; b.EndInit(); b.Freeze(); return Make(b, n); } } catch { }
            try { Guid g = typeof(IFactory).GUID; IFactory f; SHCreateItemFromParsingName(p, IntPtr.Zero, ref g, out f); IntPtr h; if (f.GetImage(new SZ { X = 192, Y = 192 }, 0, out h) != 0) return null; try { var s = Alpha(h); return Make(s, n); } finally { DeleteObject(h); } }
            catch { return null; }
        }
        [StructLayout(LayoutKind.Sequential)] struct BM { public int Type, W, H, Stride; public short Planes, Bits; public IntPtr Ptr; }
        [StructLayout(LayoutKind.Sequential)] struct BIH { public int Size, W, H; public short Planes, Bits; public int Comp, Image, X, Y, Used, Imp; }
        [DllImport("gdi32.dll")] static extern int GetObjectW(IntPtr h, int n, out BM b);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
        [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, uint s, uint n, byte[] b, ref BIH i, uint u);
        static BitmapSource Alpha(IntPtr h) // نحافظ على الشفافية
        {
            BM b; GetObjectW(h, Marshal.SizeOf(typeof(BM)), out b); var i = new BIH { Size = 40, W = b.W, H = -b.H, Planes = 1, Bits = 32 }; var d = new byte[b.W * b.H * 4]; IntPtr dc = GetDC(IntPtr.Zero); GetDIBits(dc, h, 0, (uint)b.H, d, ref i, 0); ReleaseDC(IntPtr.Zero, dc);
            bool any = false; for (int k = 3; k < d.Length; k += 4) if (d[k] != 0) { any = true; break; } var r = BitmapSource.Create(b.W, b.H, 96, 96, any ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, d, b.W * 4); r.Freeze(); return r;
        }
    }
}
