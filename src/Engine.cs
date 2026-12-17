// IBRA FILES — محرك النسخ والنقل
// قواعد الأمان: الملف القديم ما ينمسح إلا بعد ما تكتمل النسخة الجديدة، والأصل بالنقل ما ينمسح إلا بعد التأكد من النسخة
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace IbraFiles
{
    enum Act { Replace, Skip, KeepBoth, Rename, Cancel }
    enum Phase { Scan, Copy, Verify, Finish, Done }

    class Info { public string Path; public bool Dir; public long Size; public DateTime Written; }
    class Conflict { public Info New, Old; public bool CanReplace; }
    class Answer { public Act Act; public string Name; public string Suffix; public bool All; }
    class Failure { public string Path; public int Code; public bool CopiedNotDeleted; internal Engine.Item Item; }

    class Engine
    {
        internal class Item { public string Src, Dst; public long Size, OldSize; public bool Replace; public uint Attr; }
        class Dir { public string Src, Dst; public uint Attr; public Native.FILETIME C, A, W; public bool Made; }
        class Whole { public string Src, Dst; public bool IsDir; }
        class Entry { public string Name; public uint Attr, Tag; public long Size; public Native.FILETIME C, A, W; }

        public readonly string[] Sources; public readonly string Dest; public readonly bool Move; public bool Verify;
        public Func<Conflict, Answer> Ask;              // ينادى من خيط العمل، والواجهة ترد
        public readonly List<Failure> Failures = new List<Failure>();

        List<Item> _items = new List<Item>(); readonly List<Dir> _dirs = new List<Dir>(); readonly List<Whole> _whole = new List<Whole>();
        readonly HashSet<string> _planned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Answer _allFiles, _allDirs; bool _sameVol;
        readonly ManualResetEventSlim _go = new ManualResetEventSlim(true); volatile bool _cancel;

        long _bytes, _work, _totalBytes, _totalWork; int _files, _totalFiles, _skipped;
        public volatile Phase Phase; public volatile string Current = "";
        public long Bytes { get { return Interlocked.Read(ref _bytes); } }
        public long TotalBytes { get { return Interlocked.Read(ref _totalBytes); } }
        public long Work { get { return Interlocked.Read(ref _work); } }
        public long TotalWork { get { return Interlocked.Read(ref _totalWork); } }
        public int Files { get { return _files; } }
        public int TotalFiles { get { return _totalFiles; } }
        public int Skipped { get { return _skipped; } }
        public bool Cancelled { get { return _cancel; } }
        public bool Paused { get { return !_go.IsSet; } }
        public long NeedSpace, FreeSpace; public bool NoSpace;   // إذا المساحة ما تكفي نوقف قبل ما نبدي
        public int Threads { get; private set; }

        const long OVERHEAD = 64 * 1024, BIG = 4L << 20, UNBUFFERED = 64L << 20, FAT_MAX = (4L << 30) - 1;

        public Engine(IEnumerable<string> src, string dest, bool move)
        {
            Sources = src.Select(Clean).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); Dest = Clean(dest); Move = move;
        }
        static string Clean(string p) { p = (p ?? "").Trim().Trim('"').Replace('/', '\\'); if (p.Length == 2 && p[1] == ':') return p + "\\"; return p.Length > 3 && p.EndsWith("\\") ? p.TrimEnd('\\') : p; }

        public void Pause() { _go.Reset(); }
        public void Resume() { _go.Set(); }
        public void Cancel() { _cancel = true; _go.Set(); }
        bool Gate() { _go.Wait(); return !_cancel; }

        // 0 = ممكن الكتابة، غيره رقم خطأ ويندوز
        public static int CanWrite(string dir)
        {
            string p = Native.Join(Clean(dir), "~ibra" + Guid.NewGuid().ToString("N").Substring(0, 8)); if (!Native.CreateDirectoryW(Native.L(p), IntPtr.Zero)) return Marshal.GetLastWin32Error(); Native.RemoveDirectoryW(Native.L(p)); return 0;
        }

        public void Run()
        {
            Native.SetThreadExecutionState(0x80000001);     // الحاسبة ما تنام أثناء النسخ
            try { Phase = Phase.Scan; Plan(); if (!_cancel && !CheckSpace()) return; if (!_cancel) Execute(); }
            finally { Phase = Phase.Done; Current = ""; Native.SetThreadExecutionState(0x80000000); }
        }
        public bool CanRetry { get { return Failures.Any(f => f.Item != null); } }
        public void Retry()
        {
            _items = Failures.Where(f => f.Item != null).Select(f => f.Item).ToList(); Failures.Clear(); _work = _bytes = 0; _files = 0; _cancel = false; Totals();
            Native.SetThreadExecutionState(0x80000001); try { Execute(); } finally { Phase = Phase.Done; Current = ""; Native.SetThreadExecutionState(0x80000000); }
        }

        // ───── التحضير: نعرف كل الملفات ونسأل عن المكرر من البداية، حتى بعدها النسخ يكمل وحده ─────
        void Plan()
        {
            string destReal = Native.Real(Dest) + "\\";
            foreach (string s in Sources)
            {
                if (!Gate()) return; Current = s; Native.ATTR a;
                if (!Native.Stat(s, out a)) { Fail(s, Marshal.GetLastWin32Error()); continue; }
                bool dir = (a.Attr & Native.A_DIR) != 0; string name = Native.Leaf(s); if (name.EndsWith(":")) name = name.TrimEnd(':');
                if (dir && Native.IsLink(s)) { Fail(s, -2); continue; }
                string dst = Native.Join(Dest, name);
                if (dir && destReal.StartsWith(Native.Real(s) + "\\", StringComparison.OrdinalIgnoreCase)) { Fail(s, -1); continue; }
                if (_planned.Contains(dst)) dst = Unique(Dest, name, dir);
                bool merge = false, replace = false; long old = 0; Native.ATTR o;
                if (Native.Stat(dst, out o))
                {
                    if (Native.SameFile(s, dst)) { if (Move) { _skipped++; continue; } dst = Unique(Dest, name, dir); }
                    else
                    {
                        var r = Resolve(s, a, dst, o); if (r == null) return; if (r.Act == Act.Skip) { _skipped++; continue; }
                        if (r.Act == Act.Replace) { merge = dir; replace = !dir; old = Native.Size(o); } else dst = r.Name;
                    }
                }
                _planned.Add(dst); bool same = Move && Native.SameVolume(s, Dest); _sameVol |= same;
                if (same && !merge && !replace) { _whole.Add(new Whole { Src = s, Dst = dst, IsDir = dir }); continue; }
                if (dir) Scan(s, dst, a, merge); else _items.Add(new Item { Src = s, Dst = dst, Size = Native.Size(a), OldSize = old, Replace = replace, Attr = a.Attr });
                if (_cancel) return; Totals();
            }
            Totals();
        }
        void Totals()
        {
            long b = 0, w = 0; foreach (var i in _items) { b += i.Size; w += Cost(i); }
            w += _whole.Count * OVERHEAD; Interlocked.Exchange(ref _totalBytes, b); Interlocked.Exchange(ref _totalWork, w); _totalFiles = _items.Count + _whole.Count;
        }
        long Cost(Item i) { return i.Size * (Verify ? 2 : 1) + OVERHEAD; }

        // يرجع null إذا المستخدم لغى. Name يصير المسار الكامل الجديد
        Answer Resolve(string src, Native.ATTR a, string dst, Native.ATTR o)
        {
            bool dir = (a.Attr & Native.A_DIR) != 0, odir = (o.Attr & Native.A_DIR) != 0, can = dir == odir; string folder = Native.Parent(dst), name = Native.Leaf(dst);
            Answer all = dir ? _allDirs : _allFiles, r = all;
            if (r == null || (r.Act == Act.Replace && !can))
            {
                r = Ask == null ? new Answer { Act = Act.KeepBoth } : Ask(new Conflict { New = Make(src, a), Old = Make(dst, o), CanReplace = can });
                if (r == null || r.Act == Act.Cancel) { Cancel(); return null; }
                if (r.All) { if (dir) _allDirs = r; else _allFiles = r; }
            }
            if (r.Act == Act.Skip) return r; if (r.Act == Act.Replace && can) return r;
            if (r.Act == Act.Rename && !string.IsNullOrEmpty(r.Suffix)) { string b, e; Split(name, dir, out b, out e); string n = b + " - " + r.Suffix + e; string p = Native.Join(folder, n); return new Answer { Act = Act.Rename, Name = Taken(p) ? Unique(folder, n, dir) : p }; }
            if (r.Act == Act.Rename && !string.IsNullOrEmpty(r.Name)) { string p = Native.Join(folder, r.Name); return new Answer { Act = Act.Rename, Name = Taken(p) ? Unique(folder, r.Name, dir) : p }; }
            return new Answer { Act = Act.KeepBoth, Name = Unique(folder, name, dir) };
        }
        static Info Make(string p, Native.ATTR a) { DateTime t; try { t = DateTime.FromFileTime(a.Written.Value); } catch { t = DateTime.MinValue; } return new Info { Path = p, Dir = (a.Attr & Native.A_DIR) != 0, Size = Native.Size(a), Written = t }; }
        bool Taken(string p) { return _planned.Contains(p) || Native.Exists(p); }
        public static void Split(string name, bool dir, out string b, out string e) { int i = dir ? -1 : name.LastIndexOf('.'); if (i <= 0) { b = name; e = ""; } else { b = name.Substring(0, i); e = name.Substring(i); } }
        string Unique(string folder, string name, bool dir) { string b, e; Split(name, dir, out b, out e); for (int n = 2; ; n++) { string p = Native.Join(folder, b + " (" + n + ")" + e); if (!Taken(p)) return p; } }

        // null = مسموح، غيره مفتاح رسالة الخطأ
        public static string BadName(string n)
        {
            if (string.IsNullOrWhiteSpace(n)) return "nmEmpty"; if (n.IndexOfAny("\\/:*?\"<>|".ToCharArray()) >= 0 || n.Any(c => c < 32)) return "nmChars";
            if (n.EndsWith(".") || n.EndsWith(" ")) return "nmEnd"; string b = n.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (b == "CON" || b == "PRN" || b == "AUX" || b == "NUL" || (b.Length == 4 && (b.StartsWith("COM") || b.StartsWith("LPT")) && b[3] >= '1' && b[3] <= '9')) return "nmReserved"; return n.Length > 255 ? "nmLong" : null;
        }

        List<Entry> List(string dir, out int err)
        {
            var r = new List<Entry>(); Native.FIND f; err = 0; IntPtr h = Native.FindFirstFileExW(Native.Join(Native.L(dir), "*"), 1, out f, 0, IntPtr.Zero, 2);
            if (h == Native.BAD) { err = Marshal.GetLastWin32Error(); if (err == Native.E_FILE_NOT_FOUND) err = 0; return r; }
            do { if (f.Name != "." && f.Name != "..") r.Add(new Entry { Name = f.Name, Attr = f.Attr, Tag = f.Res0, Size = ((long)f.SizeHigh << 32) | f.SizeLow, C = f.Created, A = f.Accessed, W = f.Written }); } while (Native.FindNextFileW(h, out f));
            int e = Marshal.GetLastWin32Error(); if (e != 18) err = e; Native.FindClose(h); return r;
        }

        void Scan(string src, string dst, Native.ATTR root, bool merge)
        {
            var q = new Stack<KeyValuePair<Dir, bool>>(); q.Push(new KeyValuePair<Dir, bool>(new Dir { Src = src, Dst = dst, Attr = root.Attr, C = root.Created, A = root.Accessed, W = root.Written }, merge));
            while (q.Count > 0)
            {
                if (!Gate()) return; var k = q.Pop(); Dir d = k.Key; Current = d.Src; _dirs.Add(d); int err; var list = List(d.Src, out err); if (err != 0) { Fail(d.Src, err); continue; }
                Dictionary<string, Entry> there = null; if (k.Value) { int e2; there = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase); foreach (var x in List(d.Dst, out e2)) there[x.Name] = x; }
                list.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));
                foreach (var x in list)
                {
                    if (!Gate()) return; string s = Native.Join(d.Src, x.Name), t = Native.Join(d.Dst, x.Name); bool dir = (x.Attr & Native.A_DIR) != 0, rep = false, sub = false; long old = 0;
                    // روابط المجلدات ما ندخلها: ممكن تسوي حلقة بلا نهاية أو تنقل ملفات من مكان ثاني
                    if (dir && (x.Attr & Native.A_REPARSE) != 0 && (x.Tag == Native.TAG_SYMLINK || x.Tag == Native.TAG_MOUNT)) { Fail(s, -2); continue; }
                    Entry o; if (there != null && there.TryGetValue(x.Name, out o))
                    {
                        if (Native.SameFile(s, t)) { _skipped++; continue; }
                        if (dir && (o.Attr & Native.A_DIR) != 0) sub = true; // وافق على الدمج مرة، فالفولدرات الفرعية تندمج بدون سؤال
                        else {
                        var r = Resolve(s, ToAttr(x), t, ToAttr(o)); if (r == null) return; if (r.Act == Act.Skip) { _skipped++; continue; }
                        if (r.Act == Act.Replace) { sub = dir; rep = !dir; old = o.Size; } else t = r.Name;
                        }
                    }
                    if (there != null) _planned.Add(t);
                    if (dir) q.Push(new KeyValuePair<Dir, bool>(new Dir { Src = s, Dst = t, Attr = x.Attr, C = x.C, A = x.A, W = x.W }, sub));
                    else { _items.Add(new Item { Src = s, Dst = t, Size = x.Size, OldSize = old, Replace = rep, Attr = x.Attr }); _totalFiles = _items.Count + _whole.Count; Interlocked.Add(ref _totalBytes, x.Size); }
                }
            }
        }
        static Native.ATTR ToAttr(Entry x) { return new Native.ATTR { Attr = x.Attr, Created = x.C, Accessed = x.A, Written = x.W, SizeHigh = (uint)(x.Size >> 32), SizeLow = (uint)x.Size }; }

        bool CheckSpace()
        {
            if (_items.Count == 0 || (Move && _sameVol && Sources.All(s => Native.SameVolume(s, Dest)))) return true;
            long grow = 0, temp = 0; foreach (var i in _items) { grow += i.Replace ? i.Size - i.OldSize : i.Size; if (i.Replace && i.Size > temp) temp = i.Size; }
            NeedSpace = Math.Max(grow, 0) + temp; FreeSpace = Native.Free(Dest); NoSpace = FreeSpace >= 0 && NeedSpace > FreeSpace; return !NoSpace;
        }

        // ───── التنفيذ ─────
        void Execute()
        {
            Phase = Phase.Copy;
            foreach (var w in _whole.ToArray())
            {
                if (!Gate()) return; Current = w.Src; if (Native.MoveFileExW(Native.L(w.Src), Native.L(w.Dst), 0)) { Step(null); continue; }
                int e = Marshal.GetLastWin32Error(); if (e != Native.E_NOT_SAME_DEVICE) { Fail(w.Src, e); Step(null); continue; }
                Native.ATTR a; _whole.Remove(w); if (!Native.Stat(w.Src, out a)) { Fail(w.Src, Marshal.GetLastWin32Error()); continue; }
                if (w.IsDir) Scan(w.Src, w.Dst, a, false); else _items.Add(new Item { Src = w.Src, Dst = w.Dst, Size = Native.Size(a), Attr = a.Attr }); _sameVol = false; Totals();
            }
            _whole.Clear();
            foreach (var d in _dirs.Where(x => !x.Made))
            {
                if (!Gate()) return; if (Native.CreateDirectoryW(Native.L(d.Dst), IntPtr.Zero)) { d.Made = true; continue; }
                int e = Marshal.GetLastWin32Error(); if (e != Native.E_ALREADY) Fail(d.Src, e);
            }
            if (_items.Count > 0)
            {
                bool fat = Native.FileSystem(Dest).StartsWith("FAT", StringComparison.OrdinalIgnoreCase); Threads = ThreadsFor(Native.MediaOf(Native.Parent(_items[0].Src)), Native.MediaOf(Dest));
                var work = new List<Item>(); foreach (var i in _items) if (fat && i.Size > FAT_MAX) { Fail(i.Src, Native.E_TOO_LARGE, i); Interlocked.Add(ref _work, Cost(i)); } else work.Add(i);
                if (Threads == 1) foreach (var i in work) { if (!Gate()) break; One(i); }
                else
                {
                    var small = new ConcurrentQueue<Item>(work.Where(i => i.Size < BIG)); var ts = new List<Thread>();
                    for (int n = Math.Min(Threads, small.Count); n > 0; n--) { var t = new Thread(() => { Item i; while (Gate() && small.TryDequeue(out i)) One(i); }) { IsBackground = true }; t.Start(); ts.Add(t); }
                    foreach (var t in ts) t.Join(); foreach (var i in work.Where(x => x.Size >= BIG)) { if (!Gate()) break; One(i); }
                }
            }
            Phase = Phase.Finish;
            for (int i = _dirs.Count - 1; i >= 0; i--)
            {
                var d = _dirs[i]; if (d.Made) Stamp(d);
                if (Move && !_cancel) { string s = Native.L(d.Src); if ((d.Attr & Native.A_READONLY) != 0) Native.SetFileAttributesW(s, d.Attr & ~(Native.A_READONLY | Native.A_DIR)); if (!Native.RemoveDirectoryW(s) && (d.Attr & Native.A_READONLY) != 0) Native.SetFileAttributesW(s, d.Attr & ~Native.A_DIR); }
            }
        }
        static int ThreadsFor(Native.Media a, Native.Media b)
        {
            if (a == Native.Media.Hdd || b == Native.Media.Hdd) return 1; if (a == Native.Media.Unknown || b == Native.Media.Unknown) return 3; if (a == Native.Media.Network || b == Native.Media.Network) return 6; return 8;
        }
        static void Stamp(Dir d)
        {
            IntPtr h = Native.CreateFileW(Native.L(d.Dst), 0x100, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero); if (h != Native.BAD) { Native.SetFileTime(h, ref d.C, ref d.A, ref d.W); Native.CloseHandle(h); }
            uint k = d.Attr & (Native.A_READONLY | Native.A_HIDDEN | Native.A_SYSTEM); if (k != 0) Native.SetFileAttributesW(Native.L(d.Dst), k);
        }
        void Step(Item i) { Interlocked.Increment(ref _files); if (i == null) Interlocked.Add(ref _work, OVERHEAD); }
        void Fail(string p, int code, Item i = null, bool copied = false) { lock (Failures) Failures.Add(new Failure { Path = p, Code = code, Item = copied ? null : i, CopiedNotDeleted = copied }); }

        void One(Item i)
        {
            Current = i.Src; long cost = Cost(i), counted = 0; int err = 0; string src = Native.L(i.Src), dst = Native.L(i.Dst);
            if (Move && _sameVol && Native.MoveFileExW(src, dst, i.Replace ? 1u : 0u)) { Interlocked.Add(ref _bytes, i.Size); Interlocked.Add(ref _work, cost); Step(i); return; }
            string target = i.Replace ? Native.L(Native.Join(Native.Parent(i.Dst), "~ibra" + Guid.NewGuid().ToString("N").Substring(0, 12) + ".tmp")) : dst;
            Native.CopyProgress cb = (total, done, ss, sd, sn, reason, hs, hd, data) =>
            {
                long d = done - counted; if (d != 0) { counted = done; Interlocked.Add(ref _bytes, d); Interlocked.Add(ref _work, d); } return Gate() ? 0u : 1u;
            };
            uint flags = 1 | 8 | (i.Size >= UNBUFFERED ? 0x1000u : 0);
            for (int attempt = 0; ; attempt++)
            {
                bool ok = Native.CopyFileExW(src, target, cb, IntPtr.Zero, IntPtr.Zero, flags); err = ok ? 0 : Marshal.GetLastWin32Error(); GC.KeepAlive(cb);
                if (ok || _cancel) break; Interlocked.Add(ref _bytes, -counted); Interlocked.Add(ref _work, -counted); counted = 0;
                if ((err == Native.E_EXISTS || err == Native.E_ALREADY) && !i.Replace && attempt < 3) { lock (_planned) { i.Dst = Unique(Native.Parent(i.Dst), Native.Leaf(i.Dst), false); _planned.Add(i.Dst); } target = dst = Native.L(i.Dst); continue; }
                if ((err == Native.E_SHARING || err == Native.E_LOCK) && attempt < 2) { Thread.Sleep(250); continue; }
                break;
            }
            if (_cancel && err != 0) return;
            bool made = err == 0;
            if (made && Verify && !_cancel) { Phase = Phase.Verify; if (!Same(src, target, ref counted)) err = -3; Phase = Phase.Copy; if (_cancel && err != 0) { Native.SetFileAttributesW(target, Native.A_NORMAL); Native.DeleteFileW(target); return; } }
            if (err == 0 && Move) { Native.ATTR x; if (!Native.Stat(target, out x) || Native.Size(x) != i.Size) { Native.ATTR y; if (!Native.Stat(i.Src, out y) || Native.Size(y) != Native.Size(x)) err = -3; } }
            if (err == 0 && i.Replace)
            {
                Native.ATTR o; bool had = Native.Stat(i.Dst, out o); if (had && (o.Attr & (Native.A_READONLY | Native.A_HIDDEN | Native.A_SYSTEM)) != 0) Native.SetFileAttributesW(dst, Native.A_NORMAL);
                if (!Native.MoveFileExW(target, dst, 1)) { err = Marshal.GetLastWin32Error(); if (had) Native.SetFileAttributesW(dst, o.Attr); }
            }
            if (err != 0)
            {
                if (made) { Native.SetFileAttributesW(target, Native.A_NORMAL); Native.DeleteFileW(target); }
                Interlocked.Add(ref _bytes, -Math.Min(counted, i.Size)); Interlocked.Add(ref _work, cost - counted); Fail(i.Src, err, i); Step(i); return;
            }
            if (Move)
            {
                if ((i.Attr & Native.A_READONLY) != 0) Native.SetFileAttributesW(src, i.Attr & ~Native.A_READONLY);
                if (!Native.DeleteFileW(src)) { int e = Marshal.GetLastWin32Error(); if (e != Native.E_FILE_NOT_FOUND) { if ((i.Attr & Native.A_READONLY) != 0) Native.SetFileAttributesW(src, i.Attr); Fail(i.Src, e, i, true); } }
            }
            Interlocked.Add(ref _work, cost - counted); Step(i);
        }

        // مقارنة بايت ببايت، ونقرأ النسخة من الهارد نفسه مو من الذاكرة
        bool Same(string a, string b, ref long counted)
        {
            const int N = 1 << 20; IntPtr x = Native.CreateFileW(a, 0x80000000, 7, IntPtr.Zero, 3, 0x08000000, IntPtr.Zero), y = Native.CreateFileW(b, 0x80000000, 7, IntPtr.Zero, 3, 0x28000000, IntPtr.Zero);
            IntPtr p = Native.VirtualAlloc(IntPtr.Zero, (UIntPtr)N, 0x3000, 4), q = Native.VirtualAlloc(IntPtr.Zero, (UIntPtr)N, 0x3000, 4);
            try
            {
                if (x == Native.BAD || y == Native.BAD || p == IntPtr.Zero || q == IntPtr.Zero) return false;
                while (true)
                {
                    if (!Gate()) return false; int n, m; if (!Native.ReadFile(x, p, N, out n, IntPtr.Zero) || !Native.ReadFile(y, q, N, out m, IntPtr.Zero) || n != m) return false;
                    if (n == 0) return true; if (Native.memcmp(p, q, (UIntPtr)n) != 0) return false; counted += n; Interlocked.Add(ref _work, n);
                }
            }
            finally { if (x != Native.BAD) Native.CloseHandle(x); if (y != Native.BAD) Native.CloseHandle(y); if (p != IntPtr.Zero) Native.VirtualFree(p, UIntPtr.Zero, 0x8000); if (q != IntPtr.Zero) Native.VirtualFree(q, UIntPtr.Zero, 0x8000); }
        }
    }
}
