// IBRA FILES — الإعدادات والربط ويا الويندوز
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace IbraFiles
{
    static class Cfg
    {
        const string KEY = @"Software\IbraFiles";
        public static string Get(string n, string d) { try { using (var k = Registry.CurrentUser.OpenSubKey(KEY)) return k == null ? d : k.GetValue(n, d) as string ?? d; } catch { return d; } }
        public static void Set(string n, string v) { try { using (var k = Registry.CurrentUser.CreateSubKey(KEY)) k.SetValue(n, v); } catch { } }
        public static bool On(string n, bool d) { return Get(n, d ? "1" : "0") == "1"; }
        public static void On(string n, bool d, bool v) { Set(n, v ? "1" : "0"); }
    }

    static class Shell
    {
        public const string NAME = "IBRAPROGRAM.IbraFiles.Shell", PKGVER = "1.0.2.0", DIR = "shell-3";
        // زر الحذف بحزمة ثانية: الويندوز يجمع أزرار الحزمة الوحدة بقائمة فرعية، وإحنا نريد «لصق» و«حذف» بالقائمة الأولى مباشرة
        public const string NAME2 = "IBRAPROGRAM.IbraFiles.Delete", PKG2VER = "1.0.0.0", DIR2 = "shell-3d";
        const string HERE = "{3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B901}", INTO = "{3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B902}", DEL = "{3F0C6A1E-8B57-4D1F-9E26-5A7C41D0B903}", CLS = @"Software\Classes\", RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static readonly string[][] VERBS = { new[] { @"Directory\Background\shell\IbraFiles", HERE }, new[] { @"Directory\shell\IbraFiles", INTO }, new[] { @"Drive\shell\IbraFiles", INTO }, new[] { @"DesktopBackground\shell\IbraFiles", HERE }, new[] { @"*\shell\IbraFilesDelete", DEL }, new[] { @"Directory\shell\IbraFilesDelete", DEL } };
        public static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }
        public static string AppDir { get { return Path.GetDirectoryName(Exe); } }
        public static string Version { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; } }
        static string Dll { get { return Path.Combine(AppDir, DIR, "IbraFilesShell.dll"); } }
        public static int Build { get { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) return int.Parse((string)k.GetValue("CurrentBuildNumber")); } catch { return 0; } } }
        public static bool Win11 { get { return Build >= 22000; } }

        // القائمة الكلاسيكية: بحساب المستخدم فقط وبدون صلاحيات. بويندوز 10 هي القائمة الأساسية
        // القائمة الكلاسيكية: بحساب المستخدم فقط وبدون صلاحيات. إذا حزمة القائمة الأولى متفعّلة، ويندوز 11 يعرضها هم بالقائمة الثانية
        // فنخلي من الكلاسيكية بس اللي الحزمة ما تغطيه (أيقونة الهارد)، حتى ما يطلع الزر مرتين
        public static void Register() { Classic(Win11 && MainOn()); Hotkey(Cfg.On("Hotkey", true)); }
        public static void Classic(bool packaged)
        {
            foreach (string c in new[] { HERE, INTO, DEL }) using (var k = Registry.CurrentUser.CreateSubKey(CLS + @"CLSID\" + c)) { k.SetValue("", "IBRA FILES"); using (var s = k.CreateSubKey("InprocServer32")) { s.SetValue("", Dll); s.SetValue("ThreadingModel", "Apartment"); } }
            foreach (var v in VERBS)
            {
                if (packaged && !v[0].StartsWith("Drive")) { try { Registry.CurrentUser.DeleteSubKeyTree(CLS + v[0], false); } catch { } continue; }
                using (var k = Registry.CurrentUser.CreateSubKey(CLS + v[0])) { k.SetValue("MUIVerb", "IBRA FILES"); k.SetValue("Icon", Exe + ",0"); k.SetValue("ExplorerCommandHandler", v[1]); if (v[1] == DEL) { k.SetValue("MultiSelectModel", "Player"); k.SetValue("Position", "Bottom"); } }
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
        public static void Unregister()
        {
            Hotkey(false, false); foreach (var v in VERBS) try { Registry.CurrentUser.DeleteSubKeyTree(CLS + v[0], false); } catch { }
            foreach (string c in new[] { HERE, INTO, DEL }) try { Registry.CurrentUser.DeleteSubKeyTree(CLS + @"CLSID\" + c, false); } catch { }
            RemoveMain(); SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
        [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);

        public static void Hotkey(bool on, bool save = true)
        {
            if (save) Cfg.On("Hotkey", true, on);
            using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (on) k.SetValue("IBRA FILES", "\"" + Exe + "\" --agent"); else k.DeleteValue("IBRA FILES", false);
            if (on) try { Process.Start(new ProcessStartInfo(Exe, "--agent") { UseShellExecute = false }); } catch { } else Agent.Stop();
        }

        // ───── القائمة الأولى بويندوز 11: حزمة صغيرة تتسجل بموافقة المسؤول مرة وحدة ─────
        static string Enc(string s) { return Convert.ToBase64String(Encoding.Unicode.GetBytes(s)); }
        static string Q(string s) { return "'" + s.Replace("'", "''") + "'"; }
        static string Ps(string s, int ms = 180000)
        {
            var p = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Enc("$ProgressPreference='SilentlyContinue'\n[Console]::OutputEncoding=[Text.Encoding]::UTF8\n" + s)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 });
            var t = p.StandardOutput.ReadToEndAsync(); if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } return ""; } return t.Result.Trim();
        }
        public static bool MainOn()
        {
            if (!Win11) return false; string o = Ps("foreach($n in " + Q(NAME) + "," + Q(NAME2) + "){ $p=Get-AppxPackage -Name $n | Select-Object -First 1; if($p){ $n+'|'+$p.Version+'|'+$p.EffectiveExternalPath } }", 60000);
            Func<string, string, string, bool> ok = (n, v, d) => o.Split('\n').Select(x => x.Trim().Split('|')).Any(x => x.Length >= 2 && x[0] == n && x[1] == v && (x.Length < 3 || x[2] == "" || string.Equals(x[2].TrimEnd('\\'), Path.Combine(AppDir, d), StringComparison.OrdinalIgnoreCase)));
            return ok(NAME, PKGVER, DIR) && ok(NAME2, PKG2VER, DIR2);
        }
        public static string LastError = "";
        // ترجع: ok أو denied أو fail
        public static string InstallMain()
        {
            string dir = Path.Combine(AppDir, DIR), msix = Path.Combine(dir, "IbraFilesShell.msix"), dir2 = Path.Combine(AppDir, DIR2), msix2 = Path.Combine(dir2, "IbraFilesDelete.msix"), log = Path.Combine(Path.GetTempPath(), "ibf-" + Guid.NewGuid().ToString("N") + ".txt"); if (!Win11 || !File.Exists(msix) || !File.Exists(msix2)) return "fail";
            string inner = "$ProgressPreference='SilentlyContinue'; try { Get-AppxPackage -Name " + Q(NAME) + " | Remove-AppxPackage -ErrorAction SilentlyContinue; Get-AppxPackage -Name " + Q(NAME2) + " | Remove-AppxPackage -ErrorAction SilentlyContinue; Add-AppxPackage -Path " + Q(msix) + " -ExternalLocation " + Q(dir) + " -AllowUnsigned -ErrorAction Stop; Add-AppxPackage -Path " + Q(msix2) + " -ExternalLocation " + Q(dir2) + " -AllowUnsigned -ErrorAction Stop; 'ok' | Out-File -LiteralPath " + Q(log) + " -Encoding utf8 } catch { [string]$_.Exception.Message | Out-File -LiteralPath " + Q(log) + " -Encoding utf8 }";
            string o = Ps("try { Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -Wait -ArgumentList '-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-EncodedCommand'," + Q(Enc(inner)) + " -ErrorAction Stop } catch { 'denied' }");
            try { LastError = File.ReadAllText(log).Trim(); File.Delete(log); } catch { } if (o.Contains("denied")) return "denied"; if (!MainOn()) return "fail"; Classic(true); return "ok";
        }
        public static void RemoveMain() { if (Win11) Ps("Get-AppxPackage -Name " + Q(NAME) + " | Remove-AppxPackage; Get-AppxPackage -Name " + Q(NAME2) + " | Remove-AppxPackage", 60000); }
        public static void TurnOffMain() { RemoveMain(); Classic(false); }
    }
}
