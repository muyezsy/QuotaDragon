using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDragon {
internal class Period {
    public int Minutes;
    public double? Left;
    public DateTime? Reset;
    public bool Expired { get { return Reset.HasValue && Reset.Value <= DateTime.UtcNow; } }
    public string Percent {
        get {
            if (Expired || !Left.HasValue) return "—";
            return Left.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }
    }
    public string Name {
        get {
            if (Minutes == 10080) return "每周";
            if (Minutes == 1440) return "每天";
            if (Minutes <= 0) return "当前";
            if (Minutes % 1440 == 0) return (Minutes / 1440) + " 天";
            if (Minutes % 60 == 0) return (Minutes / 60) + " 小时";
            return Minutes + " 分钟";
        }
    }
    public string When {
        get {
            if (!Reset.HasValue) return "暂无重置时间";
            if (Expired) return "等待更新";
            var local = Reset.Value.ToLocalTime();
            int days = (local.Date - DateTime.Today).Days;
            string date = days == 0 ? "今天" : days == 1 ? "明天" : local.ToString("M月d日");
            return date + " " + local.ToString("HH:mm") + " 重置";
        }
    }
    public string Countdown {
        get {
            if (!Reset.HasValue || Expired) return "";
            var t = Reset.Value - DateTime.UtcNow;
            if (t.TotalDays >= 1) return String.Format("{0}天 {1}时{2:00}分", t.Days, t.Hours, t.Minutes);
            return String.Format("{0:00}:{1:00}:{2:00}", t.Hours, t.Minutes, t.Seconds);
        }
    }
}
internal class Snapshot {
    public List<Period> Rows = new List<Period>();
    public string Plan = "";
    public DateTime At = DateTime.UtcNow;
    public bool Expired { get { return Rows.Exists(x => x.Expired); } }
    public bool Low { get { return Rows.Exists(x => !x.Expired && x.Left <= 15); } }
    public string Summary {
        get {
            return string.Join("   ", Rows.ConvertAll(x => x.Name + " " + x.Percent).ToArray());
        }
    }
    public static object Val(Map m, string key) {
        object v;
        return m != null && m.TryGetValue(key, out v) ? v : null;
    }
    static double? Number(object v) {
        double n;
        if (v != null && !(v is bool) && Double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
            NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !Double.IsNaN(n) && !Double.IsInfinity(n)) return n;
        return null;
    }
    public static Snapshot From(Map result) {
        var map = Val(result, "rateLimitsByLimitId") as Map;
        var bucket = Val(map, "codex") as Map ?? Val(result, "rateLimits") as Map;
        if (bucket == null) return null;
        string id = Val(bucket, "limitId") as string;
        if (!String.IsNullOrEmpty(id) && id != "codex") return null;
        var s = new Snapshot();
        string plan = Val(bucket, "planType") as string ?? "";
        switch (plan.ToLowerInvariant()) {
            case "plus": s.Plan = "Plus"; break;
            case "pro": case "prolite": s.Plan = "Pro"; break;
            case "free": s.Plan = "Free"; break;
            case "business": s.Plan = "Business"; break;
            case "go": s.Plan = "Go"; break;
        }
        foreach (string name in new [] { "primary", "secondary" }) {
            Map data = Val(bucket, name) as Map;
            if (data == null) continue;
            var p = new Period();
            double? used = Number(Val(data, "usedPercent"));
            if (used.HasValue) p.Left = Math.Max(0, Math.Min(100, 100 - used.Value));
            p.Minutes = (int)(Number(Val(data, "windowDurationMins")) ?? 0);
            double? stamp = Number(Val(data, "resetsAt"));
            if (stamp.HasValue && stamp > 0 && stamp < 253402214400D)
                p.Reset = new DateTime(1970,1,1,0,0,0, DateTimeKind.Utc).AddSeconds(stamp.Value);
            s.Rows.Add(p);
        }
        if (s.Rows.Count == 0 || !s.Rows.Exists(p => p.Left.HasValue)) return null;
        if (s.Rows.Count == 2 && s.Rows[1].Minutes > 0 && s.Rows[0].Minutes > s.Rows[1].Minutes)
            s.Rows.Reverse();
        return s;
    }
}

// Locate the installed Codex CLI without a versioned absolute path or searching the current directory.
internal static class CodexPath {
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagesByPackageFamily(string name, ref uint count, IntPtr names, ref uint chars, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagePathByFullName(string name, ref uint chars, StringBuilder path);
    static string Installed() {
        const string family = "OpenAI.Codex_2p2nqsd0c76g0";
        uint count = 0, size = 0;
        GetPackagesByPackageFamily(family, ref count, IntPtr.Zero, ref size, IntPtr.Zero);
        if (count == 0 || count > 128 || size == 0 || size > 65536) return null;
        IntPtr names = Marshal.AllocHGlobal((int)count*IntPtr.Size);
        IntPtr buffer = Marshal.AllocHGlobal((int)size*2);
        try {
            if (GetPackagesByPackageFamily(family, ref count, names, ref size, buffer) != 0) return null;
            for (int i = 0; i < count; ++i) {
                string full = Marshal.PtrToStringUni(Marshal.ReadIntPtr(names, i*IntPtr.Size));
                uint cap = 32768;
                var text = new StringBuilder((int)cap);
                if (GetPackagePathByFullName(full, ref cap, text) == 0) {
                    string path = Path.Combine(text.ToString(), @"app\resources\codex.exe");
                    if (File.Exists(path)) return path;
                }
            }
        } finally { Marshal.FreeHGlobal(names); Marshal.FreeHGlobal(buffer); }
        return null;
    }
    public static string Find() {
        try { string path = Installed(); if (path != null) return path; } catch { }
        string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string npm = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (string path in new [] {
            Path.Combine(user, @".local\bin\codex.exe"),
            Path.Combine(local, @"Programs\Codex\resources\codex.exe"),
            Path.Combine(npm, @"npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\codex\codex.exe")
        }) if (File.Exists(path)) return path;
        return null;
    }
}


// Only runs for a click. No chat turn is created and the pet never handles credentials.
internal sealed class Feed : IDisposable {
    readonly object gate = new object();
    volatile bool disposed;
    Process active;
    public void Dispose() {
        lock (gate) {
            disposed = true;
            try { if (active != null && !active.HasExited) active.Kill(); } catch { }
        }
    }
    static void Send(Process p, string line) {
        p.StandardInput.WriteLine(line); p.StandardInput.Flush();
    }
    static Map Receive(Process p, int id, Stopwatch clock) {
        var json = new JavaScriptSerializer();
        while(true) {
            var line = p.StandardOutput.ReadLineAsync();
            var wait = 18000 - (int)clock.ElapsedMilliseconds;
            if (wait <= 0 || !line.Wait(wait)) throw new TimeoutException();
            if (line.Result == null) throw new EndOfStreamException();
            Map msg;
            try { msg = json.DeserializeObject(line.Result) as Map; } catch { continue; }
            if (msg == null || msg.ContainsKey("method") || Convert.ToString(Snapshot.Val(msg, "id")) != id.ToString()) continue;
            Map error = Snapshot.Val(msg, "error") as Map;
            if (error != null) {
                string err = (Snapshot.Val(error, "message") as string ?? "").ToLowerInvariant();
                if (err.Contains("401") || err.Contains("unauthorized") || err.Contains("not logged") ||
                    err.Contains("not authenticated") || err.Contains("requires chatgpt") ||
                    err.Contains("sign in") || err.Contains("api key") || err.Contains("auth is required"))
                    throw new InvalidDataException("请先在 Codex 中登录 ChatGPT");
                if (err.Contains("429") || err.Contains("too many requests"))
                    throw new InvalidDataException("查询太频繁，稍等一会儿再试");
                throw new IOException();
            }
            return Snapshot.Val(msg, "result") as Map;
        }
    }
    public Snapshot Read() {
        string path = CodexPath.Find();
        if (path == null) throw new InvalidDataException("未找到 Codex，请检查是否已安装");
        var cfg = new ProcessStartInfo(path, "app-server --stdio") {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(path),
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        using (var p = new Process { StartInfo = cfg }) {
            p.ErrorDataReceived += delegate { };
            lock (gate) {
                if (disposed) throw new ObjectDisposedException("Feed");
                p.Start();
                active = p;
            }
            try {
                var clock = Stopwatch.StartNew();
                p.BeginErrorReadLine();
                Send(p, "{\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"dragon_quota\",\"title\":\"Quota Dragon\",\"version\":\"1.0.0\"}}}");
                Receive(p, 1, clock);
                Send(p, "{\"method\":\"initialized\",\"params\":{}}");
                Send(p, "{\"method\":\"account/rateLimits/read\",\"id\":2}");
                var snap = Snapshot.From(Receive(p, 2, clock));
                if (snap == null) throw new InvalidDataException("当前账号没有返回可用的额度数据");
                return snap;
            } finally {
                try { p.StandardInput.Close(); } catch { }
                try { if (!p.WaitForExit(900)) p.Kill(); } catch { }
                lock (gate) { active = null; }
            }
        }
    }
}
}
