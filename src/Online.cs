// IBRA FILES — موقع التطبيقات والتحديث
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace IbraFiles
{
    using Dict = Dictionary<string, object>;
    class StoreApp { public string Name, Slug, Tag, Icon; public DateTime Date; }
    static class Online
    {
        public const string SITE = "https://ibraprogram.netlify.app"; static readonly HttpClient H = Make();
        static HttpClient Make() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var h = new HttpClient { Timeout = TimeSpan.FromSeconds(15) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("IBRA-FILES/" + Shell.Version); return h; }
        static string Str(Dict d, string k) { object o; return d.TryGetValue(k, out o) && o != null ? o.ToString() : ""; }
        static async Task<List<Dict>> Apps()
        {
            object o = new JavaScriptSerializer { MaxJsonLength = 1 << 26 }.DeserializeObject(await H.GetStringAsync(SITE + "/api/apps")); var d = o as Dict; if (d != null) o = d.ContainsKey("apps") ? d["apps"] : d.ContainsKey("items") ? d["items"] : d.ContainsKey("data") ? d["data"] : null;
            var l = o as IEnumerable; return l == null ? new List<Dict>() : l.OfType<Dict>().ToList();
        }
        public static async Task<List<StoreApp>> Latest()
        {
            return (await Apps()).Select(a => { DateTime t; DateTime.TryParse(Str(a, "createdAt"), out t); return new StoreApp { Name = Str(a, "name"), Slug = Str(a, "slug"), Tag = Str(a, "tagline"), Icon = Full(Str(a, "icon")), Date = t }; }).Where(a => a.Name != "" && a.Slug != "" && a.Slug.ToLowerInvariant() != "ibra-files").OrderByDescending(a => a.Date).Take(10).ToList();
        }
        static string Full(string u) { return u.StartsWith("/") && !u.StartsWith("//") ? SITE + u : u; } // الموقع يرجع روابط مختصرة
        public static Task<byte[]> Get(string u) { return H.GetByteArrayAsync(u); }

        public class Upd { public string Version, Url, Sha; }
        static Version V(string s) { s = new string((s ?? "").TrimStart('v', 'V').TakeWhile(c => char.IsDigit(c) || c == '.').ToArray()).Trim('.'); Version v; return Version.TryParse(s.Contains(".") ? s : s + ".0", out v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : new Version(0, 0, 0); }
        static void Walk(object o, string key, List<string[]> r)
        {
            var d = o as Dict; if (d != null) { foreach (var k in d) if (!new[] { "icon", "screenshot", "image", "video", "thumb" }.Any(x => k.Key.ToLowerInvariant().Contains(x))) Walk(k.Value, key + "." + k.Key.ToLowerInvariant() + (d.ContainsKey("platform") ? "." + d["platform"] : ""), r); return; }
            var s = o as string; if (s != null) { if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) r.Add(new[] { s, key.ToLowerInvariant() }); return; } var l = o as IEnumerable; if (l != null) foreach (var x in l) Walk(x, key, r);
        }
        // ملف الإصدار المباشر ويا بصمته. روابط الموقع صفحات تحميل وما تنفع للتنصيب من داخل البرنامج
        static async Task<Upd> Direct()
        {
            var d = new JavaScriptSerializer { MaxJsonLength = 1 << 26 }.DeserializeObject(await H.GetStringAsync("https://api.github.com/repos/ibrata2/ibra-files/releases/latest")) as Dict; if (d == null) return null; string v = Str(d, "tag_name").TrimStart('v'); if (V(v) <= V(Shell.Version)) return null; object l; if (!d.TryGetValue("assets", out l)) return null;
            foreach (var a in ((IEnumerable)l).OfType<Dict>()) if (Str(a, "name").EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Str(a, "browser_download_url").StartsWith("https://github.com/ibrata2/ibra-files/")) return new Upd { Version = v, Url = Str(a, "browser_download_url"), Sha = Str(a, "digest").Replace("sha256:", "") }; return null;
        }
        public static async Task<Upd> Check() // null = ماكو جديد
        {
            try { return await Direct(); } catch { } // إذا ما وصلنا، نسأل الموقع
            var a = (await Apps()).FirstOrDefault(x => Str(x, "slug").ToLowerInvariant() == "ibra-files" || Str(x, "name").Trim().ToUpperInvariant() == "IBRA FILES"); if (a == null) return null;
            string ver = new[] { "version", "latestVersion", "currentVersion" }.Select(k => Str(a, k)).FirstOrDefault(x => x != ""); if (ver == null || V(ver) <= V(Shell.Version)) return null; var r = new List<string[]>(); Walk(a, "", r);
            var u = r.Where(x => x[0].Split('?')[0].EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).OrderByDescending(x => x[1].Contains("win")).FirstOrDefault(); return new Upd { Version = ver.TrimStart('v'), Url = u == null ? null : u[0], Sha = Str(a, "sha256") };
        }
        public static async Task<bool> Install(Upd u, Action<double> p)
        {
            string f = Path.Combine(Path.GetTempPath(), "IBRA-FILES-Update-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
            using (var h = new HttpClient { Timeout = TimeSpan.FromMinutes(20) }) using (var r = await h.GetAsync(u.Url, HttpCompletionOption.ResponseHeadersRead))
            { r.EnsureSuccessStatusCode(); long total = r.Content.Headers.ContentLength ?? 0, got = 0; using (var s = await r.Content.ReadAsStreamAsync()) using (var o = File.Create(f)) { var b = new byte[81920]; int n; while ((n = await s.ReadAsync(b, 0, b.Length)) > 0) { await o.WriteAsync(b, 0, n); got += n; if (total > 0) p((double)got / total); } } }
            bool ok; using (var s = File.OpenRead(f)) { ok = s.Length > 200000 && s.ReadByte() == 'M' && s.ReadByte() == 'Z'; s.Position = 0; if (ok && u.Sha != "") using (var h = SHA256.Create()) ok = BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").Equals(u.Sha, StringComparison.OrdinalIgnoreCase); }
            if (!ok) { File.Delete(f); return false; } Process.Start(new ProcessStartInfo(f, "/S /UPDATE /D=" + Shell.AppDir) { UseShellExecute = true }); return true;
        }
    }
}
