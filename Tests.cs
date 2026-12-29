using System;
using System.Threading;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;
namespace QuotaDragon {
internal static class Tests {
    static int index;
    static void Check(bool pass) { index++; if (!pass) throw new Exception("failed " + index); }
    static Snapshot Parse(string s) { return Snapshot.From(new JavaScriptSerializer().DeserializeObject(s) as Map); }
    public static int Main(string[] args) {
        try { return Run(args); }
        catch(Exception e) {
            System.IO.File.WriteAllText("test-fail.txt",e.GetType().FullName+" "+e.HResult);
            System.IO.File.AppendAllText("test-fail.txt",e.ToString());
            return 3;
        }
    }
    static int Run(string[] args) {
        Check(Parse("{}") == null);
        Check(Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":null}}}") == null);
        var a = Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":120},\"secondary\":{\"usedPercent\":-10}}}");
        Check(a.Rows[0].Left == 0 && a.Rows[1].Left == 100);
        var b = Parse("{\"rateLimitsByLimitId\":{\"codex\":{\"primary\":{\"usedPercent\":99,\"windowDurationMins\":10080}}},\"rateLimits\":{\"primary\":{\"usedPercent\":0}}}");
        Check(b.Rows.Count == 1 && b.Rows[0].Left == 1 && b.Low && b.Rows[0].Name == "每周");
        var c = Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":0,\"resetsAt\":1234567}}}");
        Check(c.Expired && c.Rows[0].Percent == "—");
        var d = Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":0},\"secondary\":{\"usedPercent\":null}}}");
        Check(d.Rows[0].Percent == "100%" && d.Rows[1].Percent == "—");
        Console.WriteLine("Parsing tests OK");
        Console.WriteLine("Found CLI: " + CodexPath.Find());
        using (Feed f = new Feed()) {
            var s = f.Read();
            Console.WriteLine(s.Plan + " " + s.Summary);
            foreach (var p in s.Rows) Console.WriteLine(p.When + " " + p.Countdown);
        }
        Console.WriteLine("Closed feed");
        return 0;
    }
}
}
