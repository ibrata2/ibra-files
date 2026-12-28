// IBRA FILES — نافذة حذف الملفات المستعصية: تأكيد، حذف، نتيجة
// برمجة وتطوير ابراهيم الخزرجي — IBRAPROGRAM
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Threading;

namespace IbraFiles
{
    class DeleteWindow : Window
    {
        readonly string[] _all, _ok; readonly List<string[]> _refused = new List<string[]>(); readonly bool _elevated; Remover _r; bool _busy; readonly DispatcherTimer _t; Tb _cur, _count; public int Code = 1;

        public DeleteWindow(IEnumerable<string> paths, bool elevated)
        {
            _elevated = elevated; _all = paths.Select(Remover.Clean).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var ok = new List<string>(); foreach (var p in _all) { string why = Remover.Blocked(p); if (why == null) ok.Add(p); else _refused.Add(new[] { p, why }); } _ok = ok.ToArray();
            U.Win(this, "IBRA FILES", 560); ResizeMode = ResizeMode.CanMinimize; TaskbarItemInfo = new TaskbarItemInfo();
            _t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; _t.Tick += (s, e) => Tick();
            Closing += (s, e) => { if (_busy) { e.Cancel = true; if (_r != null) _r.Cancel(); } }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && !_busy) Close(); };
            Loaded += (s, e) => Activate(); Confirm();
        }

        static string Name(string p) { return T.Iso(Native.Leaf(p)); }
        UIElement Row(string p, string note = null)
        {
            var n = U.One(Name(p), 14, null, true); n.ToolTip = p; var d = U.One(T.Ltr(Native.Parent(p)), 12, U.Mut); var r = U.V(0, n, note == null ? (UIElement)d : U.Tx(T.S(note), 12.5, U.Bad)); r.Margin = new Thickness(0, 0, 0, 8); return r;
        }
        Border Box(UIElement c) { return new Border { Background = U.Inset, CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 8, 2), Child = new ScrollViewer { MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = c } }; }

        void Confirm()
        {
            var list = new StackPanel(); foreach (var p in _ok.Take(8)) list.Children.Add(Row(p)); if (_ok.Length > 8) list.Children.Add(U.Tx(T.F("dmMore", T.Ltr((_ok.Length - 8).ToString("N0", CultureInfo.InvariantCulture))), 13, U.Mut));
            foreach (var x in _refused.Take(20)) list.Children.Add(Row(x[0], x[1]));
            var head = U.Cols(16, U.Ic(U.I_WARN, 38, U.Red), null, U.V(4, U.Tx(T.S("dmT"), 20, null, true), U.Tx(_ok.Length == 1 ? T.S("dmOne") : T.F("dmMany", T.Ltr(_ok.Length.ToString("N0", CultureInfo.InvariantCulture))), 14, U.Mut)), 1);
            var warn = U.Tx(T.S("dmWarn"), 13.5, U.Bad); var cancel = U.Btn(T.S("cancel"), Close); cancel.IsCancel = true; cancel.IsDefault = true; cancel.MinWidth = 110;
            var bs = U.H(10); if (_ok.Length > 0) { var go = U.Btn(U.H(8, U.Ic(U.I_TRASH, 18, System.Windows.Media.Brushes.White), U.Tx(T.S("dmGo"), 14, System.Windows.Media.Brushes.White, true)), Start, true); go.MinWidth = 150; bs.Children.Add(go); } else cancel.Content = T.S("close");
            bs.Children.Add(cancel); if (bs.Children.Count > 1) ((FrameworkElement)bs.Children[1]).Margin = new Thickness(10, 0, 0, 0);
            Content = new Border { Padding = new Thickness(24, 20, 24, 20), Child = U.V(14, head, Box(list), _ok.Length > 0 ? warn : null, bs) }; Dispatcher.BeginInvoke(new Action(() => cancel.Focus()), DispatcherPriority.Input);
        }

        void Start() { Go(_ok); }
        void Go(string[] targets)
        {
            _busy = true; _r = new Remover(targets); Progress(); _t.Start();
            var r = _r; var th = new Thread(() => { string crash = null; try { r.Run(); } catch (Exception x) { crash = x.Message; } Dispatcher.BeginInvoke(new Action(() => Finished(crash))); }) { IsBackground = true }; th.Start();
        }
        void Progress()
        {
            _cur = U.One(" ", 13, U.Mut); _cur.TextAlignment = TextAlignment.Center; _count = U.Tx("\u2026", 34, null, true); _count.TextAlignment = TextAlignment.Center; _count.FlowDirection = FlowDirection.LeftToRight;
            var title = U.Tx(T.S("deleting"), 18, null, true); title.TextAlignment = TextAlignment.Center; var bar = new ProgressBar { Style = (Style)U.Res["Bar"], IsIndeterminate = true }; var stop = U.Btn(T.S("cancel"), () => { if (_r != null) _r.Cancel(); }); stop.HorizontalAlignment = HorizontalAlignment.Center;
            Content = new Border { Padding = new Thickness(26, 18, 26, 22), Child = U.V(12, title, _count, bar, _cur, stop) }; TaskbarItemInfo.ProgressState = TaskbarItemProgressState.Indeterminate;
        }
        void Tick() { if (_r == null || _cur == null) return; string c = _r.Current; _cur.Text = string.IsNullOrEmpty(c) ? " " : Name(c); _count.Text = (_r.Files + _r.Dirs).ToString("N0", CultureInfo.InvariantCulture); }

        void Finished(string crash)
        {
            _t.Stop(); _busy = false; Tick(); var f = _r.Failures; foreach (var x in _r.Refused) if (!_refused.Any(y => string.Equals(y[0], x, StringComparison.OrdinalIgnoreCase))) _refused.Add(new[] { x, Remover.Blocked(x) ?? "dSys" });
            string sum = T.F("dmSum", T.Ltr(_r.Files.ToString("N0", CultureInfo.InvariantCulture)), T.Ltr(_r.Dirs.ToString("N0", CultureInfo.InvariantCulture)));
            if (crash != null) { Result(T.S("dmPartial").Replace("{0}", "?"), crash, false); return; }
            if (f.Count == 0 && _refused.Count == 0) { Code = 0; Result(_r.Files + _r.Dirs == 0 && _r.Cancelled ? T.S("cancelled") : T.S("dmDone"), sum, true); if (!_r.Cancelled && Cfg.On("AutoClose", true)) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) }; t.Tick += (s, e) => { t.Stop(); if (!IsMouseOver) Close(); else MouseLeave += (a, b) => Close(); }; t.Start(); } return; }
            Result(_r.Files + _r.Dirs == 0 && f.Count > 0 ? T.S("dmNone") : T.F("dmPartial", T.Ltr((f.Count + _refused.Count).ToString("N0", CultureInfo.InvariantCulture))), sum, false);
        }

        static string Why(DelFail x)
        {
            if (x.Lockers.Count > 0) { if (x.Lockers.All(l => l.Type == 4)) return T.S("dExp"); return T.F("dmLocked", string.Join("، ", x.Lockers.Select(l => T.Iso(l.Name)).Distinct())); }
            return T.Error(new Failure { Path = x.Path, Code = x.Code });
        }
        // الأهداف الأصلية اللي بعدها موجودة
        string[] Left() { return _ok.Where(Native.Exists).ToArray(); }

        public void Result(string title, string body, bool ok)
        {
            TaskbarItemInfo.ProgressState = ok ? TaskbarItemProgressState.None : TaskbarItemProgressState.Error; TaskbarItemInfo.ProgressValue = 1;
            var tt = U.Tx(title, 19, null, true); var bb = U.Tx(body, 14, U.Mut); tt.TextAlignment = bb.TextAlignment = TextAlignment.Center; UIElement list = null; var f = _r == null ? new List<DelFail>() : _r.Failures;
            if (f.Count > 0 || _refused.Count > 0)
            {
                var p = new StackPanel(); foreach (var x in f.Take(200)) { var n = U.One(Name(x.Path), 13.5, null, true); n.ToolTip = x.Path; var r = U.V(0, n, U.Tx(Why(x), 12.5, U.Bad)); r.Margin = new Thickness(0, 0, 0, 9); p.Children.Add(r); }
                foreach (var x in _refused) p.Children.Add(Row(x[0], x[1])); list = Box(p);
            }
            var bs = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center }; Action<Button> add = b => { b.Margin = new Thickness(5, 0, 5, 6); bs.Children.Add(b); }; UIElement note = null; bool pri = false;
            var close = f.SelectMany(x => x.Lockers).Where(l => l.CanClose).GroupBy(l => l.Pid).Select(g => g.First()).ToList();
            if (close.Count > 0) { pri = true; add(U.Btn(T.S("dmCloseGo"), () => CloseAndRetry(close), true)); }
            else if (f.Count > 0 && !Remover.Admin) { pri = true; note = U.Tx(T.S("dmAdminB"), 13, U.Mut); add(U.Btn(T.S("dmAdmin"), AsAdmin, true)); }
            else if (f.Count > 0 && Remover.Admin) { pri = true; note = U.Tx(T.S("dmRebootB"), 13, U.Mut); add(U.Btn(T.S("dmReboot"), Reboot, true)); }
            if (f.Count > 0) add(U.Btn(T.S("copyRep"), () => { try { Clipboard.SetText(string.Join("\r\n", f.Select(x => x.Path + "\t" + Why(x)))); } catch { } }));
            var c = U.Btn(T.S("close"), Close, !pri); add(c); var ic = U.Ic(ok ? U.I_OK : U.I_WARN, 54, ok ? U.Good : U.Red); ic.HorizontalAlignment = HorizontalAlignment.Center;
            if (note is TextBlock) ((TextBlock)note).TextAlignment = TextAlignment.Center;
            Content = new Border { Padding = new Thickness(26, 20, 26, 16), Child = U.V(12, ic, U.V(2, tt, bb), list, note, bs) }; c.Focus();
        }

        void CloseAndRetry(List<Locker> ls)
        {
            string names = string.Join("\n", ls.Select(l => "• " + T.Iso(l.Name)).Distinct()); if (!Msg.Show(T.S("dmCloseT"), T.F("dmCloseB", names), T.S("dmCloseGo"), T.S("cancel"))) return;
            var left = Remover.Close(ls); var targets = Left(); if (targets.Length == 0) { _r = new Remover(new string[0]); Code = 0; Result(T.S("dmDone"), "", true); return; } Go(targets);
        }
        void AsAdmin()
        {
            var targets = Left(); if (targets.Length == 0) { Close(); return; } string list = ListFile(targets);
            try { Process.Start(new ProcessStartInfo(Shell.Exe, "--delete-list \"" + list + "\" --elevated") { UseShellExecute = true, Verb = "runas" }); Code = 0; Close(); }
            catch { try { File.Delete(list); } catch { } } // رفض الصلاحية: النافذة تبقى
        }
        void Reboot()
        {
            bool all = true; foreach (var p in Left()) if (!Remover.AtReboot(p)) all = false;
            Msg.Show(T.S(all ? "dmRebootOk" : "dmRebootFail"), "", T.S("ok")); if (all) { Code = 0; Close(); }
        }
        public static string ListFile(IEnumerable<string> paths)
        {
            string d = Path.Combine(Path.GetTempPath(), "IBRA FILES"); Directory.CreateDirectory(d); string f = Path.Combine(d, "del-" + Guid.NewGuid().ToString("N") + ".txt"); File.WriteAllLines(f, paths, new System.Text.UnicodeEncoding(false, true)); return f;
        }

        // صور الواجهة (بيانات مثال)
        public void DemoProgress() { _r = new Remover(new string[0]); Progress(); _cur.Text = T.Iso("فيلم قديم.mp4"); _count.Text = "1,284"; }
        public void DemoLocked()
        {
            _r = new Remover(new string[0]); _r.Failures.Add(new DelFail { Path = @"C:\Users\Public\تقرير الحسابات.xlsx", Code = 32, Lockers = { new Locker { Name = "Microsoft Excel", CanClose = true, Pid = 999999 } } }); _r.Failures.Add(new DelFail { Path = @"D:\برامج قديمة\setup.log", Code = 5 });
            Result(T.F("dmPartial", T.Ltr("2")), T.F("dmSum", T.Ltr("1,284"), T.Ltr("37")), false);
        }
        public void DemoDone() { _r = new Remover(new string[0]); Result(T.S("dmDone"), T.F("dmSum", T.Ltr("1,286"), T.Ltr("38")), true); }
    }
}
