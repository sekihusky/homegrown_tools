using System;
using System.Net;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.IO;

internal static class Smoke
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
    static T Field<T>(Form f, string name)
    {
        return (T)f.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(f);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        var use = typeof(L10n).GetMethod("Use", BindingFlags.Static | BindingFlags.NonPublic); use.Invoke(null, new object[] { "en-US" });
        Check(Route.Host("https://example.org:8000/abc?q=2") == "example.org", "host");
        foreach (var bad in new[] { "", "-w 555", "a & b", "host/path" })
        {
            try { Route.Host(bad); throw new Exception("Accepted " + bad); }
            catch (ArgumentException) { }
        }
        var route = new Route(IPAddress.Parse("192.0.2.4"), true);
        route.Read(" 0    192.0.2.1");
        route.Read(" 1    *   *   *");
        route.Read(" 2    192.0.2.4");
        route.Read("                0/ 20 = 0%  |");
        route.Read(" 1   ---    20/ 20 =100%  20/ 20 =100%  192.0.2.2");
        route.Read("                0/ 20 = 0%  |");
        route.Read(" 2  22ms    0/ 20 = 0%     0/ 20 = 0%  192.0.2.4");
        Check(route.Summary().Contains("ICMP") && route.Hops[1].Node == "100%", "filtered hop");
        route.Read("                3/ 20 = 15%  |");
        route.Read(" 2  22ms    3/ 20 = 15%     0/ 20 = 0%  192.0.2.4");
        Check(route.Summary().Contains("15%") && route.Hops[2].Link == "15%", "loss");
        var quick = new Route(IPAddress.IPv6Loopback, false);
        quick.Read(" 1    <1 毫秒   2 ms    *    ::1");
        Check(quick.Hops[1].Rtt == "<1 / 2", "IPv6");
        if (bool.Parse(args[1]))
        {
            foreach (bool full in new[] { false, true })
            {
                var local = new Route(IPAddress.Loopback, full);
                int code = Route.Probe(IPAddress.Loopback, full, 3, 500, line => local.Read(line),
                    CancellationToken.None).GetAwaiter().GetResult();
                Check(code == 0 && local.Hops[1].Address == "127.0.0.1" &&
                    (!full || local.Hops[1].Loss == 0), "loopback");
            }
            using (var cancel = new CancellationTokenSource(200))
            {
                try
                {
                    Route.Probe(IPAddress.Loopback, true, 50, 500, line => {}, cancel.Token).GetAwaiter().GetResult();
                    throw new Exception("Not cancelled");
                }
                catch (OperationCanceledException) { }
            }
        }
        foreach (var lang in new[] { "en-US", "ja-JP", "ko-KR", "zh-TW", "zh-CN" })
        {
            use.Invoke(null, new object[] { lang });
            using (var f = new PathDiagnostics())
            {
                f.Opacity = 0;
                f.ShowInTaskbar = false;
                f.Show();
                f.Size = f.MinimumSize;
                var flags = BindingFlags.NonPublic | BindingFlags.Instance;
                f.GetType().GetField("route", flags).SetValue(f, route);
                f.GetType().GetMethod("Render", flags).Invoke(f, null);
                Field<Label>(f, "status").Text = route.Summary();
                Field<RadioButton>(f, "full").Checked = true;
                string csv = (string)f.GetType().GetMethod("Csv", flags).Invoke(f, null);
                Check(csv.Contains("192.0.2.4") && csv.Contains("15%"), "CSV");
                Check(Field<TextBox>(f, "target").Width > 200, "target width");
                using (var bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
                    bmp.Save(Path.Combine(args[0], lang + ".png"));
                }
            }
        }
        Console.WriteLine("PASS route parsing, summaries, five locales and CSV. Loopback: " + args[1]);
    }
}
