// IBRA FILES — دوال ويندوز
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace IbraFiles
{
    static class Native
    {
        public const uint A_READONLY = 1, A_HIDDEN = 2, A_SYSTEM = 4, A_DIR = 16, A_NORMAL = 128, A_REPARSE = 0x400;
        public const uint TAG_SYMLINK = 0xA000000C, TAG_MOUNT = 0xA0000003;
        public const int E_FILE_NOT_FOUND = 2, E_PATH_NOT_FOUND = 3, E_ACCESS = 5, E_NOT_SAME_DEVICE = 17, E_SHARING = 32, E_LOCK = 33, E_EXISTS = 80, E_DISK_FULL = 112, E_ALREADY = 183, E_TOO_LARGE = 223, E_ABORTED = 1235;

        public delegate uint CopyProgress(long total, long done, long streamSize, long streamDone, uint stream, uint reason, IntPtr src, IntPtr dst, IntPtr data);

        [StructLayout(LayoutKind.Sequential)] public struct FILETIME { public uint Low, High; public long Value { get { return ((long)High << 32) | Low; } } }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct FIND
        {
            public uint Attr; public FILETIME Created, Accessed, Written; public uint SizeHigh, SizeLow, Res0, Res1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string Alt;
        }
        [StructLayout(LayoutKind.Sequential)] public struct ATTR { public uint Attr; public FILETIME Created, Accessed, Written; public uint SizeHigh, SizeLow; }
        [StructLayout(LayoutKind.Sequential)] public struct BYHANDLE { public uint Attr; public FILETIME Created, Accessed, Written; public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow; }
        [StructLayout(LayoutKind.Sequential)] struct PROPQUERY { public int Id, Type; public int Extra; }
        [StructLayout(LayoutKind.Sequential)] struct SEEK { public uint Version, Size; public byte Penalty; byte a, b, c; }

        const string K = "kernel32.dll";
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool CopyFileExW(string src, string dst, CopyProgress cb, IntPtr data, IntPtr cancel, uint flags);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool MoveFileExW(string src, string dst, uint flags);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool CreateDirectoryW(string p, IntPtr sec);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool RemoveDirectoryW(string p);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool DeleteFileW(string p);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool SetFileAttributesW(string p, uint a);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] static extern bool GetFileAttributesExW(string p, int level, out ATTR a);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] public static extern IntPtr FindFirstFileExW(string p, int level, out FIND f, int op, IntPtr filter, uint flags);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool FindNextFileW(IntPtr h, out FIND f);
        [DllImport(K)] public static extern bool FindClose(IntPtr h);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] public static extern IntPtr CreateFileW(string p, uint access, uint share, IntPtr sec, uint create, uint flags, IntPtr tmpl);
        [DllImport(K, SetLastError = true)] public static extern bool CloseHandle(IntPtr h);
        [DllImport(K, SetLastError = true)] public static extern bool SetFileTime(IntPtr h, ref FILETIME c, ref FILETIME a, ref FILETIME w);
        [DllImport(K, SetLastError = true)] static extern bool GetFileInformationByHandle(IntPtr h, out BYHANDLE i);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern uint GetFinalPathNameByHandleW(IntPtr h, StringBuilder b, uint n, uint flags);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern bool GetDiskFreeSpaceExW(string p, out ulong free, out ulong total, out ulong all);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern bool GetVolumePathNameW(string p, StringBuilder b, uint n);
        [DllImport(K, SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern bool GetVolumeInformationW(string root, StringBuilder name, uint n, out uint serial, out uint max, out uint flags, StringBuilder fs, uint fn);
        [DllImport(K, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern uint GetDriveTypeW(string root);
        [DllImport(K, SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint code, ref PROPQUERY q, int qn, out SEEK o, int on, out int got, IntPtr ov);
        [DllImport(K, SetLastError = true)] public static extern bool ReadFile(IntPtr h, IntPtr buf, int n, out int got, IntPtr ov);
        [DllImport(K)] public static extern IntPtr VirtualAlloc(IntPtr a, UIntPtr n, uint type, uint prot);
        [DllImport(K)] public static extern bool VirtualFree(IntPtr a, UIntPtr n, uint type);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] public static extern int memcmp(IntPtr a, IntPtr b, UIntPtr n);
        [DllImport(K)] public static extern uint SetThreadExecutionState(uint f);
        [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();

        public static readonly IntPtr BAD = new IntPtr(-1);

        // مسارات طويلة بدون حد 260 حرف
        public static string L(string p)
        {
            if (p.StartsWith(@"\\?\") || p.StartsWith(@"\\.\")) return p;
            if (p.StartsWith(@"\\")) return @"\\?\UNC\" + p.Substring(2);
            return @"\\?\" + p;
        }
        public static string Join(string dir, string name) { return dir.EndsWith("\\") ? dir + name : dir + "\\" + name; }
        public static string Leaf(string p) { p = p.TrimEnd('\\'); int i = p.LastIndexOf('\\'); return i < 0 ? p : p.Substring(i + 1); }
        public static string Parent(string p) { p = p.TrimEnd('\\'); int i = p.LastIndexOf('\\'); if (i < 0) return p; string r = p.Substring(0, i); return r.EndsWith(":") ? r + "\\" : r; }

        public static bool Stat(string p, out ATTR a) { return GetFileAttributesExW(L(p), 0, out a); }
        public static bool Exists(string p) { ATTR a; if (Stat(p, out a)) return true; int e = Marshal.GetLastWin32Error(); return e != E_FILE_NOT_FOUND && e != E_PATH_NOT_FOUND && e != 123 && e != 161; }
        public static long Size(ATTR a) { return ((long)a.SizeHigh << 32) | a.SizeLow; }
        public static bool IsLink(string p)
        {
            FIND f; IntPtr h = FindFirstFileExW(L(p.TrimEnd('\\')), 1, out f, 0, IntPtr.Zero, 0); if (h == BAD) return false; FindClose(h);
            return (f.Attr & A_REPARSE) != 0 && (f.Res0 == TAG_SYMLINK || f.Res0 == TAG_MOUNT);
        }
        static IntPtr OpenInfo(string p) { return CreateFileW(L(p), 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero); }

        // هل المسارين نفس الملف بالضبط؟ (حتى لو بأسماء مختلفة)
        public static bool SameFile(string a, string b)
        {
            IntPtr x = OpenInfo(a), y = OpenInfo(b);
            try
            {
                if (x == BAD || y == BAD) return string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                BYHANDLE i, j; if (!GetFileInformationByHandle(x, out i) || !GetFileInformationByHandle(y, out j)) return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
                return i.Volume == j.Volume && i.IndexHigh == j.IndexHigh && i.IndexLow == j.IndexLow && (i.IndexHigh | i.IndexLow) != 0 && i.SizeHigh == j.SizeHigh && i.SizeLow == j.SizeLow && i.Written.Value == j.Written.Value;
            }
            finally { if (x != BAD) CloseHandle(x); if (y != BAD) CloseHandle(y); }
        }
        // المسار الحقيقي مع رقم القسم، حتى نعرف المجلد داخل نفسه ونعرف القسم
        public static string Real(string p)
        {
            IntPtr h = OpenInfo(p); if (h == BAD) return p.TrimEnd('\\');
            try { var b = new StringBuilder(32768); uint n = GetFinalPathNameByHandleW(h, b, 32768, 1); if (n == 0) { b.Length = 0; n = GetFinalPathNameByHandleW(h, b, 32768, 0); } return n == 0 ? p.TrimEnd('\\') : b.ToString().TrimEnd('\\'); }
            finally { CloseHandle(h); }
        }
        public static string Root(string p) { var b = new StringBuilder(1024); return GetVolumePathNameW(p, b, 1024) ? b.ToString() : Path.GetPathRoot(p); }
        public static bool SameVolume(string a, string b)
        {
            uint s1, s2, x, y; string r1 = Root(a), r2 = Root(b); if (string.Equals(r1, r2, StringComparison.OrdinalIgnoreCase)) return true;
            string g1 = VolOf(Real(a)), g2 = VolOf(Real(b)); return g1 != null && g1 == g2 && GetVolumeInformationW(r1, null, 0, out s1, out x, out y, null, 0) && GetVolumeInformationW(r2, null, 0, out s2, out x, out y, null, 0) && s1 == s2;
        }
        static string VolOf(string real) { int i = real.IndexOf('}'); return real.StartsWith(@"\\?\Volume{") && i > 0 ? real.Substring(0, i + 1) : null; }
        public static long Free(string dir) { ulong f, t, a; return GetDiskFreeSpaceExW(dir.EndsWith("\\") ? dir : dir + "\\", out f, out t, out a) ? (long)Math.Min(f, long.MaxValue) : -1; }
        public static string FileSystem(string dir) { uint a, b, c; var fs = new StringBuilder(64); return GetVolumeInformationW(Root(dir), null, 0, out a, out b, out c, fs, 64) ? fs.ToString() : ""; }

        public enum Media { Unknown, Hdd, Ssd, Network }
        public static Media MediaOf(string p)
        {
            string r = Root(p); if (string.IsNullOrEmpty(r) || r.StartsWith(@"\\") || GetDriveTypeW(r) == 4) return Media.Network;
            IntPtr h = CreateFileW(@"\\.\" + r.TrimEnd('\\'), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h == BAD) return Media.Unknown;
            try { var q = new PROPQUERY { Id = 7 }; SEEK s; int got; return DeviceIoControl(h, 0x2D1400, ref q, Marshal.SizeOf(q), out s, Marshal.SizeOf(typeof(SEEK)), out got, IntPtr.Zero) && got >= 9 ? (s.Penalty != 0 ? Media.Hdd : Media.Ssd) : Media.Unknown; }
            finally { CloseHandle(h); }
        }
    }
}
