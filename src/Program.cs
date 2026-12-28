// IBRA FILES — برمجة وتطوير ابراهيم الخزرجي — IBRAPROGRAM
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IbraFiles
{
    static class Program
    {
        [STAThread] static int Main(string[] a)
        {
            string cmd = a.Length > 0 ? a[0] : "";
            if (cmd == "--agent") { Agent.Run(); return 0; } if (cmd == "--register") { Shell.Register(); return 0; } if (cmd == "--unregister") { Shell.Unregister(); return 0; } if (cmd == "--stop-agent") { Agent.Stop(); return 0; }
            if (cmd == "--ensure-main") { if (Shell.Win11) { if (!Shell.MainOn()) Shell.InstallMain(); else Shell.Classic(true); } return 0; }
            if (cmd == "--install-main") { string r = Shell.InstallMain(); if (a.Length > 1) File.WriteAllText(a[1], r + "\n" + Shell.LastError); return r == "ok" ? 0 : 1; }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; U.Load();
            if (cmd == "--shots") { Shots.Run(a[1]); return 0; } if (cmd == "--paste" && a.Length > 1) return Paste(a[1], a.Contains("--elevated"));
            if (cmd == "--delete-list" && a.Length > 1) return Delete(ReadList(a[1]), a.Contains("--elevated")); if (cmd == "--delete" && a.Length > 1) return Delete(a.Skip(1).Where(x => x != "--elevated").ToArray(), a.Contains("--elevated")); app.ShutdownMode = ShutdownMode.OnLastWindowClose; app.Run(new MainWindow()); return 0;
        }
        // قائمة الملفات اللي ترسلها قائمة الزر اليمين: ملف مؤقت ينمسح بعد القراءة
        static string[] ReadList(string f)
        {
            f = f.Trim('"'); string[] l; try { l = File.ReadAllLines(f).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray(); } catch { l = new string[0]; }
            if (Path.GetFileName(f).StartsWith("ibf-del-") || Path.GetFileName(f).StartsWith("del-")) try { File.Delete(f); } catch { } return l;
        }
        static int Delete(string[] paths, bool elevated)
        {
            if (paths.Length == 0) { Msg.Show(T.S("dmNone"), "", T.S("ok")); return 1; } Remover.Protect.Add(Shell.AppDir);
            var w = new DeleteWindow(paths, elevated); w.ShowDialog(); return w.Code;
        }
        static bool Admin { get { using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } }

        // الملفات المنسوخة بالحافظة، وهل هي قص أو نسخ
        static string[] ReadClip(out bool move)
        {
            move = false; for (int i = 0; i < 12; i++) try
                {
                    var d = Clipboard.GetDataObject(); if (d == null || !d.GetDataPresent(DataFormats.FileDrop)) return null; var f = d.GetData(DataFormats.FileDrop) as string[]; if (f == null) return null;
                    if (d.GetDataPresent("Preferred DropEffect")) { var m = d.GetData("Preferred DropEffect") as MemoryStream; int b = m == null ? 0 : m.ReadByte(); move = (b & 2) != 0 && (b & 1) == 0; } return f;
                }
                catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(80); }
            return null;
        }
        static int Paste(string dest, bool elevated)
        {
            dest = dest.Trim('"'); bool move; uint seq = Native.GetClipboardSequenceNumber(); var f = ReadClip(out move); if (f == null || f.Length == 0) { Msg.Show(T.S("noclipT"), T.S("noclipB"), T.S("ok")); return 1; }
            if (!Directory.Exists(dest)) { Msg.Show(T.S("badDest"), T.Ltr(dest), T.S("ok")); return 1; } int e = Engine.CanWrite(dest);
            if (e == Native.E_ACCESS && !elevated && !Admin) { if (!Msg.Show(T.S("adminT"), T.S("adminB"), T.S("adminGo"), T.S("cancel"))) return 1; string p = dest.EndsWith("\\") ? dest + "\\" : dest; try { Process.Start(new ProcessStartInfo(Shell.Exe, "--paste \"" + p + "\" --elevated") { UseShellExecute = true, Verb = "runas" }); return 0; } catch { return 1; } }
            var en = new Engine(f, dest, move) { Verify = Cfg.On("Verify", false) }; var w = new JobWindow(en, seq); w.ShowDialog(); return w.Code;
        }
    }

    // صور الواجهة للمراجعة وللمتجر (بيانات مثال)
    static class Shots
    {
        static void Save(Window w, string f)
        {
            w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = 40; w.Top = 20; w.ShowActivated = false; w.Show(); w.UpdateLayout(); w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle); var c = (FrameworkElement)w.Content; double k = 2, cw = c.ActualWidth, ch = c.ActualHeight; var v = new DrawingVisual();
            using (var d = v.RenderOpen()) { d.DrawRectangle(U.Body, null, new Rect(0, 0, cw, ch)); if (T.Ar) d.PushTransform(new MatrixTransform(-1, 0, 0, 1, cw, 0)); d.DrawRectangle(new VisualBrush(c) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, cw, ch) }, null, new Rect(0, 0, cw, ch)); }
            var r = new RenderTargetBitmap((int)(cw * k), (int)(ch * k), 96 * k, 96 * k, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s); w.Hide();
        }
        public static void Run(string dir)
        {
            Directory.CreateDirectory(dir); string t = Path.Combine(Path.GetTempPath(), "ibf-shots"), src = Path.Combine(t, "src"), dst = Path.Combine(t, "D"); Directory.CreateDirectory(src); Directory.CreateDirectory(dst); string a = Path.Combine(src, "صورة العائلة.jpg"), b = Path.Combine(dst, "صورة العائلة.jpg");
            Pic(a, Color.FromRgb(30, 90, 160), Color.FromRgb(250, 170, 90), 1600); Pic(b, Color.FromRgb(90, 110, 130), Color.FromRgb(210, 200, 190), 1000); File.SetLastWriteTime(a, new DateTime(2026, 12, 16, 18, 20, 0)); File.SetLastWriteTime(b, new DateTime(2026, 11, 2, 10, 5, 0));
            foreach (string lang in new[] { "ar", "en" }) foreach (string th in new[] { "dark", "light" })
                {
                    Cfg.Set("Lang", lang); Cfg.Set("Theme", th); U.Load(); string p = Path.Combine(dir, lang + "-" + th + "-"); Conflict c = new Conflict { CanReplace = true, New = Mk(a), Old = Mk(b) };
                    var m = new MainWindow("home", false) { MainOn = true, Apps = Sample() }; m.Go("home"); Save(m, p + "1-home.png"); m.Go("settings"); Save(m, p + "2-settings.png"); m.Go("about"); Save(m, p + "3-about.png"); m.MainOn = false; m.Go("home"); Save(m, p + "4-off.png");
                    Save(new ConflictWindow(c), p + "5-conflict.png"); var r = new ConflictWindow(c); r.ShowRename(); Save(r, p + "6-rename.png"); var en = new Engine(new[] { a }, @"E:\النسخ الاحتياطي", false); var j = new JobWindow(en, 0); Fake(j); Save(j, p + "7-copy.png");
                    en.Failures.Add(new Failure { Path = @"C:\فيلم التخرج.mp4", Code = 223 }); en.Failures.Add(new Failure { Path = @"C:\حسابات.xlsx", Code = 32 }); j.Result(T.F("partial", T.Ltr("2")), T.F("sumDone", T.Ltr("1,248"), T.Bytes(3.4e9), T.Time(62)), false); Save(j, p + "8-errors.png"); en.Failures.Clear(); j.Result(T.S("doneCopy"), T.F("sumDone", T.Ltr("1,250"), T.Bytes(7.9e9), T.Time(94)), true); Save(j, p + "9-done.png");
                    string[] del = { Path.Combine(src, "صورة العائلة.jpg"), Path.Combine(t, "D") }; Save(new DeleteWindow(del, false), p + "a-delete.png"); var dw = new DeleteWindow(del, false); dw.DemoProgress(); Save(dw, p + "b-deleting.png"); dw = new DeleteWindow(del, false); dw.DemoLocked(); Save(dw, p + "c-locked.png"); dw = new DeleteWindow(del, false); dw.DemoDone(); Save(dw, p + "d-deleted.png");
                }
            Cfg.Set("Lang", "ar"); Cfg.Set("Theme", "dark");
        }
        static Info Mk(string p) { var f = new FileInfo(p); return new Info { Path = p, Size = f.Length, Written = f.LastWriteTime }; }
        static List<StoreApp> Sample() { return new List<StoreApp> { new StoreApp { Name = "IBRA ZIP", Slug = "ibra-zip", Tag = T.Ar ? "افتح واضغط وقسّم ملفاتك: ZIP وRAR و7z" : "Open, compress and split your files: ZIP, RAR, 7z", Icon = "" }, new StoreApp { Name = "IBDM Pro", Slug = "b", Tag = "", Icon = "" }, new StoreApp { Name = "IBRA PLAYER", Slug = "c", Tag = "", Icon = "" } }; }
        static void Fake(JobWindow j) { j.Demo(); }
        static void Pic(string f, Color x, Color y, int w)
        {
            var v = new DrawingVisual(); int h = w * 3 / 4; using (var d = v.RenderOpen()) { d.DrawRectangle(new LinearGradientBrush(x, y, 90), null, new Rect(0, 0, w, h)); d.DrawEllipse(Brushes.White, null, new Point(w * .72, h * .3), w * .07, w * .07); d.DrawGeometry(new SolidColorBrush(Color.FromRgb(30, 40, 50)), null, Geometry.Parse("M0," + h + " L" + w * 3 / 10 + "," + h / 2 + " L" + w / 2 + "," + h * 7 / 10 + " L" + w * 7 / 10 + "," + h * 45 / 100 + " L" + w + "," + h + " Z")); }
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new JpegBitmapEncoder { QualityLevel = 92 }; e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s);
        }
    }
}
