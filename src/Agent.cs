// IBRA FILES — مساعد صغير للاختصار Ctrl+Shift+V
// الاختصار ينحجز فقط من يكون مستكشف الملفات أو سطح المكتب قدامك، حتى يبقى شغّال عادي بالفوتوشوب والمتصفح
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;

namespace IbraFiles
{
    static class Agent
    {
        const string MUTEX = @"Local\IbraFilesAgent", STOP = @"Local\IbraFilesAgentStop"; const int ID = 0x1BF, WM_HOTKEY = 0x312;
        delegate void WinEvent(IntPtr h, uint e, IntPtr w, int o, int c, uint t, uint ms);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEvent cb, uint p, uint t, uint f);
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder b, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string t);
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint f);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("6d5140c1-7436-11ce-8034-00aa006009fa")] interface ISP { [PreserveSig] int QueryService(ref Guid s, ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("00000114-0000-0000-C000-000000000046")] interface IOleWnd { [PreserveSig] int GetWindow(out IntPtr h); }

        static WinEvent _cb; static HwndSource _win; static bool _on;
        static string Class(IntPtr h) { var b = new StringBuilder(64); GetClassNameW(h, b, 64); return b.ToString(); }
        static bool IsExplorer(string c) { return c == "CabinetWClass" || c == "Progman" || c == "WorkerW"; }
        static void Update() { bool want = IsExplorer(Class(GetForegroundWindow())); if (want == _on) return; if (want) _on = RegisterHotKey(_win.Handle, ID, 2 | 4 | 0x4000, 0x56); else { UnregisterHotKey(_win.Handle, ID); _on = false; } }

        public static void Stop() { EventWaitHandle e; if (EventWaitHandle.TryOpenExisting(STOP, out e)) using (e) e.Set(); }
        public static void Run()
        {
            bool first; using (var m = new Mutex(true, MUTEX, out first))
            {
                if (!first) return; var stop = new EventWaitHandle(false, EventResetMode.AutoReset, STOP); var d = Dispatcher.CurrentDispatcher;
                new Thread(() => { stop.WaitOne(); d.BeginInvokeShutdown(DispatcherPriority.Normal); }) { IsBackground = true }.Start();
                _win = new HwndSource(0, 0, 0, 0, 0, 0, 0, "IbraFilesAgent", IntPtr.Zero); _win.AddHook(Hook);
                _cb = (h, e, w, o, c, t, ms) => Update(); SetWinEventHook(3, 3, IntPtr.Zero, _cb, 0, 0, 0); Update(); Dispatcher.Run(); GC.KeepAlive(_cb); if (_on) UnregisterHotKey(_win.Handle, ID); m.ReleaseMutex();
            }
        }
        static IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool done)
        {
            if (msg != WM_HOTKEY) return IntPtr.Zero; done = true; IntPtr f = GetForegroundWindow(); if (!IsClipboardFormatAvailable(15)) return IntPtr.Zero;
            string p = null; try { p = Folder(f); } catch { }
            if (!string.IsNullOrEmpty(p) && !p.StartsWith("::")) try { var x = Process.Start(new ProcessStartInfo(Shell.Exe, "--paste \"" + (p.EndsWith("\\") ? p + "\\" : p) + "\"") { UseShellExecute = false }); AllowSetForegroundWindow(x.Id); } catch { }
            return IntPtr.Zero;
        }
        // الفولدر المفتوح، وبويندوز 11 التبويب الفعّال
        public static string Folder(IntPtr top)
        {
            string c = Class(top); if (c != "CabinetWClass") return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            IntPtr tab = FindWindowExW(top, IntPtr.Zero, "ShellTabWindowClass", null); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); dynamic ws = sh.Windows(); int n = ws.Count; string any = null;
            for (int i = 0; i < n; i++)
            {
                dynamic w = ws.Item(i); if (w == null) continue; if (new IntPtr((long)w.HWND) != top) continue; string path = w.Document.Folder.Self.Path; if (any == null) any = path; if (tab == IntPtr.Zero) return path;
                var sp = (object)w as ISP; Guid s = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), b = new Guid("000214E2-0000-0000-C000-000000000046"); object o; IntPtr h; if (sp != null && sp.QueryService(ref s, ref b, out o) == 0 && o is IOleWnd && ((IOleWnd)o).GetWindow(out h) == 0 && h == tab) return path;
            }
            return any;
        }
    }
}
