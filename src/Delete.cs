// IBRA FILES — حذف الملفات والفولدرات المستعصية
// برمجة وتطوير ابراهيم الخزرجي — IBRAPROGRAM
// قواعد الأمان: ما نتبع الاختصارات (نحذف الاختصار نفسه بس)، وما نحذف جذر قسم أو ملفات الويندوز أو فولدرات المستخدم الأساسية
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace IbraFiles
{
    class Locker { public int Pid; public string Name; public int Type; public bool CanClose; public long Start; } // Type: 3 خدمة، 4 مستكشف الملفات، 1000 من النظام
    class DelFail { public string Path; public int Code; public List<Locker> Lockers = new List<Locker>(); public bool Dir; }

    class Remover
    {
        public readonly string[] Targets; public readonly List<DelFail> Failures = new List<DelFail>(); public readonly List<string> Refused = new List<string>();
        public volatile string Current = ""; public volatile bool Done; volatile bool _cancel; int _files, _dirs;
        public int Files { get { return _files; } }
        public int Dirs { get { return _dirs; } }
        public bool Cancelled { get { return _cancel; } }
        public static readonly List<string> Protect = new List<string>();   // فولدرات إضافية ممنوع حذفها (مثل فولدر البرنامج نفسه)

        public Remover(IEnumerable<string> targets) { Targets = targets.Select(Clean).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); }
        public static string Clean(string p) { p = (p ?? "").Trim().Trim('"').Replace('/', '\\'); if (p.StartsWith(@"\\?\UNC\")) p = @"\\" + p.Substring(8); else if (p.StartsWith(@"\\?\")) p = p.Substring(4); return p.Length > 3 ? p.TrimEnd('\\') : p; }
        public void Cancel() { _cancel = true; }

        public static bool Admin { get { try { using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; } } }

        // ───── الحماية ─────
        static string Norm(string p) { return Clean(p).TrimEnd('\\').ToUpperInvariant(); }
        static bool Inside(string p, string dir) { if (string.IsNullOrEmpty(dir)) return false; string a = Norm(p), b = Norm(dir); return a == b || a.StartsWith(b + "\\"); }
        static bool Same(string p, string dir) { return !string.IsNullOrEmpty(dir) && Norm(p) == Norm(dir); }
        static IEnumerable<string> Roots()
        {
            Func<Environment.SpecialFolder, string> sf = f => { try { return Environment.GetFolderPath(f); } catch { return null; } };
            string win = sf(Environment.SpecialFolder.Windows), prof = sf(Environment.SpecialFolder.UserProfile), users = string.IsNullOrEmpty(prof) ? null : Path.GetDirectoryName(prof);
            var l = new List<string> { sf(Environment.SpecialFolder.ProgramFiles), sf(Environment.SpecialFolder.ProgramFilesX86), sf(Environment.SpecialFolder.CommonApplicationData), sf(Environment.SpecialFolder.ApplicationData), sf(Environment.SpecialFolder.LocalApplicationData), sf(Environment.SpecialFolder.Desktop), sf(Environment.SpecialFolder.MyDocuments), sf(Environment.SpecialFolder.MyPictures), sf(Environment.SpecialFolder.MyMusic), sf(Environment.SpecialFolder.MyVideos), sf(Environment.SpecialFolder.Programs), sf(Environment.SpecialFolder.StartMenu), users, prof };
            if (!string.IsNullOrEmpty(prof)) { l.Add(Path.Combine(prof, "Downloads")); l.Add(Path.Combine(prof, "OneDrive")); }
            if (!string.IsNullOrEmpty(users)) try { foreach (var d in Directory.GetDirectories(users)) l.Add(d); } catch { }
            return l.Where(x => !string.IsNullOrEmpty(x));
        }
        // null = مسموح، غيره سبب المنع
        public static string Blocked(string p)
        {
            p = Clean(p); string real = Native.Real(p); if (real.StartsWith(@"\\?\UNC\")) real = @"\\" + real.Substring(8); else if (real.StartsWith(@"\\?\")) real = real.Substring(4);
            foreach (string x in new[] { p, real })
            {
                if (x.Length <= 3 || x.TrimEnd('\\').EndsWith(":")) return "dRoot"; string root = Path.GetPathRoot(x) ?? ""; if (Same(x, root)) return "dRoot";
                if (x.StartsWith(@"\\") && x.TrimStart('\\').Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries).Length <= 2) return "dRoot";
                string win = null; try { win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); } catch { }
                if (Inside(x, win)) return "dSys";
                foreach (string r in Roots()) if (Same(x, r)) return "dMain";
                foreach (string r in Protect) if (Inside(x, r)) return "dSelf";
                if (Same(Native.Parent(x), root)) { string n = Native.Leaf(x).ToUpperInvariant(); if (n == "SYSTEM VOLUME INFORMATION" || n == "$RECYCLE.BIN" || n == "RECOVERY" || n == "BOOT" || n == "EFI") return "dSys"; Native.ATTR a; if (Native.Stat(x, out a) && (a.Attr & (Native.A_SYSTEM | Native.A_HIDDEN)) == (Native.A_SYSTEM | Native.A_HIDDEN)) return "dSys"; }
            }
            return null;
        }

        // ───── الحذف ─────
        public void Run()
        {
            if (Admin) Priv.Enable("SeBackupPrivilege", "SeRestorePrivilege", "SeTakeOwnershipPrivilege", "SeSecurityPrivilege");
            try
            {
                foreach (string t in Targets)
                {
                    if (_cancel) break; if (Blocked(t) != null) { Refused.Add(t); continue; }
                    uint at; if (!Attr(t, out at)) continue; // ما موجود أصلاً
                    Node(t, (at & Native.A_DIR) != 0, (at & Native.A_REPARSE) != 0);
                }
                FillLockers();
            }
            finally { Current = ""; Done = true; }
        }
        static bool Attr(string p, out uint at)
        {
            Native.ATTR a; if (Native.Stat(p, out a)) { at = a.Attr; return true; } int e = Marshal.GetLastWin32Error(); at = 0; if (e == Native.E_FILE_NOT_FOUND || e == Native.E_PATH_NOT_FOUND) return false;
            Native.FIND f; IntPtr h = Native.FindFirstFileExW(Native.L(p), 1, out f, 0, IntPtr.Zero, 0); if (h != Native.BAD) { Native.FindClose(h); at = f.Attr; } return true;
        }
        // يرجع true إذا انحذف
        bool Node(string p, bool dir, bool link)
        {
            Current = p; if (_cancel) return false; bool ok = true;
            if (dir && !link)
            {
                int e; var kids = Kids(p, out e); if (kids == null && e == Native.E_ACCESS && Unlock(p)) kids = Kids(p, out e); if (kids == null) { Fail(p, e, true); return false; }
                foreach (var k in kids) { if (_cancel) return false; if (!Node(Native.Join(p, k.Name), (k.Attr & Native.A_DIR) != 0, (k.Attr & Native.A_REPARSE) != 0)) ok = false; }
                if (!ok) return false; // الفولدر يبقى لأن بيه شي ما انحذف
            }
            int c = Kill(p, dir); if (c == 0) { if (dir) Interlocked.Increment(ref _dirs); else Interlocked.Increment(ref _files); return true; }
            Fail(p, c, dir); return false;
        }
        void Fail(string p, int code, bool dir) { lock (Failures) Failures.Add(new DelFail { Path = p, Code = code, Dir = dir }); }

        struct Kid { public string Name; public uint Attr; }
        static List<Kid> Kids(string dir, out int err)
        {
            err = 0; Native.FIND f; IntPtr h = Native.FindFirstFileExW(Native.L(dir) + "\\*", 1, out f, 0, IntPtr.Zero, 2); if (h == Native.BAD) { err = Marshal.GetLastWin32Error(); if (err == Native.E_FILE_NOT_FOUND) { err = 0; return new List<Kid>(); } return null; }
            var l = new List<Kid>(); try { do { if (f.Name == "." || f.Name == "..") continue; l.Add(new Kid { Name = f.Name, Attr = f.Attr }); } while (Native.FindNextFileW(h, out f)); } finally { Native.FindClose(h); } return l;
        }

        // 0 = انحذف (أو ما موجود أصلاً)، غيره رقم الخطأ
        static int Kill(string p, bool dir)
        {
            int e = TryDelete(p, dir); if (e == 0 || e == Native.E_FILE_NOT_FOUND || e == Native.E_PATH_NOT_FOUND) return 0;
            if (e == Native.E_ACCESS || e == 87 || e == 1) { Native.SetFileAttributesW(Native.L(p), Native.A_NORMAL); e = TryDelete(p, dir); if (e == 0) return 0; }
            if (e == Native.E_ACCESS && Unlock(p)) { Native.SetFileAttributesW(Native.L(p), Native.A_NORMAL); e = TryDelete(p, dir); if (e == 0) return 0; }
            if (dir && e == 145) for (int i = 0; i < 6 && e == 145; i++) { Thread.Sleep(120); e = TryDelete(p, dir); } // ملفات انحذفت قبل لحظة وبعدها تختفي
            return e;
        }
        const uint DELETE = 0x10000, READ_ATTR = 0x80, WRITE_ATTR = 0x100, BACKUP = 0x02000000, OPEN_REPARSE = 0x00200000;
        [StructLayout(LayoutKind.Sequential)] struct DISP_EX { public uint Flags; }
        [StructLayout(LayoutKind.Sequential)] struct DISP { public byte Delete; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetFileInformationByHandle(IntPtr h, int cls, ref DISP_EX i, int n);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetFileInformationByHandle(IntPtr h, int cls, ref DISP i, int n);
        static int TryDelete(string p, bool dir)
        {
            IntPtr h = Native.CreateFileW(Native.L(p), DELETE | READ_ATTR | WRITE_ATTR, 7, IntPtr.Zero, 3, BACKUP | OPEN_REPARSE, IntPtr.Zero);
            if (h == Native.BAD) h = Native.CreateFileW(Native.L(p), DELETE, 7, IntPtr.Zero, 3, BACKUP | OPEN_REPARSE, IntPtr.Zero);
            if (h == Native.BAD) return Marshal.GetLastWin32Error();
            try
            {
                // POSIX: الاسم يختفي فوراً حتى لو برنامج فاتحه بمشاركة الحذف. IGNORE_READONLY: ما نحتاج نغير الخصائص
                var x = new DISP_EX { Flags = 0x1 | 0x2 | 0x10 }; if (SetFileInformationByHandle(h, 21, ref x, 4)) return 0; int e = Marshal.GetLastWin32Error();
                x.Flags = 0x1 | 0x10; if (SetFileInformationByHandle(h, 21, ref x, 4)) return 0; // بعض أنظمة الملفات ما تدعم POSIX
                var d = new DISP { Delete = 1 }; if (SetFileInformationByHandle(h, 4, ref d, 1)) return 0; int e2 = Marshal.GetLastWin32Error(); return e2 == 87 || e2 == 1 || e2 == 50 ? e : e2;
            }
            finally { Native.CloseHandle(h); }
        }

        // ───── الصلاحيات: ناخذ الملكية ونفتح الصلاحية (المسؤول فقط) ─────
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern int SetNamedSecurityInfoW(string name, int type, uint info, IntPtr owner, IntPtr group, IntPtr dacl, IntPtr sacl);
        static bool Unlock(string p)
        {
            if (!Admin) return false; var sid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null); var b = new byte[sid.BinaryLength]; sid.GetBinaryForm(b, 0); var ptr = Marshal.AllocHGlobal(b.Length);
            try
            {
                Marshal.Copy(b, 0, ptr, b.Length); int r1 = SetNamedSecurityInfoW(Native.L(p), 1, 0x1, ptr, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                // DACL فارغة = الكل يكدر. الملف راح ينحذف هسه، فما تبقى ثغرة
                int r2 = SetNamedSecurityInfoW(Native.L(p), 1, 0x4 | 0x20000000, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); return r1 == 0 || r2 == 0;
            }
            finally { Marshal.FreeHGlobal(ptr); }
        }

        // ───── منو ماسك الملف (Restart Manager) ─────
        void FillLockers()
        {
            foreach (var f in Failures.Where(x => x.Code == Native.E_SHARING || x.Code == Native.E_LOCK || x.Code == Native.E_ACCESS)) try { f.Lockers = Lockers(f.Path, f.Dir); if (f.Lockers.Count > 0 && f.Code == Native.E_ACCESS) f.Code = Native.E_SHARING; } catch { }
        }
        [StructLayout(LayoutKind.Sequential)] struct RM_UNIQUE { public int Pid; public Native.FILETIME Start; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct RM_INFO { public RM_UNIQUE Process; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string App; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Service; public int Type; public uint Status, Session; [MarshalAs(UnmanagedType.Bool)] public bool Restartable; }
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint h, int flags, StringBuilder key);
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint h, uint nf, string[] files, uint na, IntPtr apps, uint ns, string[] svc);
        [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint h, out uint need, ref uint n, [In, Out] RM_INFO[] info, ref uint reasons);
        [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint h);
        public static List<Locker> Lockers(string p, bool dir)
        {
            var r = new List<Locker>(); var files = new List<string>();
            if (!dir) files.Add(p.Length < 250 ? p : Native.L(p)); else Walk(p, files, 2000);
            if (files.Count == 0) return r; uint h; var key = new StringBuilder(64); if (RmStartSession(out h, 0, key) != 0) return r;
            try
            {
                for (int i = 0; i < files.Count; i += 500)
                {
                    var part = files.Skip(i).Take(500).ToArray(); if (RmRegisterResources(h, (uint)part.Length, part, 0, IntPtr.Zero, 0, null) != 0) continue;
                }
                uint need, n = 0, why = 0; int e = RmGetList(h, out need, ref n, null, ref why); if (e != 234 || need == 0) return r; var info = new RM_INFO[need + 4]; n = (uint)info.Length; if (RmGetList(h, out need, ref n, info, ref why) != 0) return r;
                int me = Process.GetCurrentProcess().Id;
                for (int i = 0; i < n; i++) { var x = info[i]; if (x.Process.Pid == me || r.Any(y => y.Pid == x.Process.Pid)) continue; string nm = x.App; try { nm = string.IsNullOrEmpty(nm) ? Process.GetProcessById(x.Process.Pid).ProcessName : nm; } catch { } r.Add(new Locker { Pid = x.Process.Pid, Name = nm, Type = x.Type, Start = x.Process.Start.Value, CanClose = x.Type != 3 && x.Type != 4 && x.Type != 1000 && x.Process.Pid > 4 }); }
            }
            finally { RmEndSession(h); }
            return r;
        }
        static void Walk(string dir, List<string> o, int max)
        {
            int e; var k = Kids(dir, out e); if (k == null) return; foreach (var x in k) { if (o.Count >= max) return; string p = Native.Join(dir, x.Name); if ((x.Attr & Native.A_REPARSE) != 0) continue; if ((x.Attr & Native.A_DIR) != 0) Walk(p, o, max); else o.Add(p.Length < 250 ? p : Native.L(p)); }
        }
        // يسكّر البرامج اللي ماسكة الملفات. يرجع أسماء اللي ما انسكرت
        public static List<string> Close(IEnumerable<Locker> ls)
        {
            var left = new List<string>();
            foreach (var l in ls.GroupBy(x => x.Pid).Select(g => g.First()))
            {
                if (!l.CanClose) { left.Add(l.Name); continue; }
                try
                {
                    var p = Process.GetProcessById(l.Pid); if (l.Start != 0 && p.StartTime.ToFileTime() != l.Start) continue; // نفس الرقم بس برنامج ثاني
                    if (p.CloseMainWindow() && p.WaitForExit(4000)) continue; p.Kill(); if (!p.WaitForExit(5000)) left.Add(l.Name);
                }
                catch (ArgumentException) { } catch { left.Add(l.Name); }
            }
            Thread.Sleep(300); return left;
        }

        // ───── الحذف بعد إعادة التشغيل (المسؤول فقط) ─────
        public static bool AtReboot(string p)
        {
            Native.ATTR a; if (!Native.Stat(p, out a)) return true; bool ok = true;
            if ((a.Attr & Native.A_DIR) != 0 && (a.Attr & Native.A_REPARSE) == 0) { int e; var k = Kids(p, out e); if (k != null) foreach (var x in k) if (!AtReboot(Native.Join(p, x.Name))) ok = false; }
            Native.SetFileAttributesW(Native.L(p), Native.A_NORMAL); return Native.MoveFileExW(Native.L(p), null, 4) && ok;
        }
    }

    static class Priv
    {
        [StructLayout(LayoutKind.Sequential)] struct LUID { public uint Low; public int High; }
        [StructLayout(LayoutKind.Sequential)] struct TP { public int Count; public LUID Luid; public int Attr; }
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, int access, out IntPtr t);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValueW(string sys, string name, out LUID l);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr t, bool all, ref TP n, int len, IntPtr prev, IntPtr ret);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        public static void Enable(params string[] names)
        {
            IntPtr t; if (!OpenProcessToken(GetCurrentProcess(), 0x20 | 0x8, out t)) return;
            try { foreach (string n in names) { LUID l; if (!LookupPrivilegeValueW(null, n, out l)) continue; var p = new TP { Count = 1, Luid = l, Attr = 2 }; AdjustTokenPrivileges(t, false, ref p, 0, IntPtr.Zero, IntPtr.Zero); } }
            finally { Native.CloseHandle(t); }
        }
    }
}
