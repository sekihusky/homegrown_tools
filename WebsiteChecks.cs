using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class WebsiteChecks : Form
{
    enum Mode { Redirects, Mail, Monitor, Launch }

    readonly Mode mode;
    readonly TextBox input = new TextBox { Dock = DockStyle.Fill };
    readonly TextBox selector = new TextBox { Dock = DockStyle.Fill };
    readonly TextBox output = new TextBox
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
        WordWrap = false, Font = new Font("Consolas", 10)
    };
    readonly Button run = new Button { AutoSize = true, Text = L10n.T("開始檢查") };
    readonly Button cancel = new Button { AutoSize = true, Text = L10n.T("取消"), Enabled = false };
    readonly string listPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HomegrownTools", "WebsiteMonitor.txt");
    CancellationTokenSource active;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var executable = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
        Mode mode;
        switch (executable)
        {
            case "WebsiteRedirectCheck": mode = Mode.Redirects; break;
            case "MailDomainDnsCheck": mode = Mode.Mail; break;
            case "WebsiteListMonitor": mode = Mode.Monitor; break;
            default: mode = Mode.Launch; break;
        }
        Application.Run(new WebsiteChecks(mode));
    }

    WebsiteChecks(Mode mode)
    {
        this.mode = mode;
        string[] titles = { "網址轉址與耗時", "郵件網域 DNS 檢查", "網站清單巡檢", "網站上線檢查" };
        Text = L10n.T(titles[(int)mode]);
        ClientSize = new Size(900, 570);
        MinimumSize = new Size(620, 430);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft JhengHei UI", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, mode == Mode.Monitor ? 130 : 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, mode == Mode.Mail ? 36 : 0));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        string label = mode == Mode.Mail ? "郵件網域" : mode == Mode.Monitor ? "網址（每行一筆）" : "網址";
        layout.Controls.Add(LabelFor(label), 0, 0);
        layout.Controls.Add(input, 1, 0);
        if (mode == Mode.Mail)
        {
            layout.Controls.Add(LabelFor("DKIM selector（選填）"), 0, 1);
            layout.Controls.Add(selector, 1, 1);
        }

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        bar.Controls.Add(run);
        bar.Controls.Add(cancel);
        var copy = new Button { AutoSize = true, Text = L10n.T("複製結果") };
        copy.Click += delegate { if (output.Text.Length != 0) Clipboard.SetText(output.Text); };
        bar.Controls.Add(copy);
        if (mode == Mode.Monitor)
        {
            input.Multiline = true;
            input.ScrollBars = ScrollBars.Vertical;
            try { if (File.Exists(listPath)) input.Text = File.ReadAllText(listPath); }
            catch (IOException ex) { output.Text = ex.Message; }
            catch (UnauthorizedAccessException ex) { output.Text = ex.Message; }
            var save = new Button { AutoSize = true, Text = L10n.T("儲存清單") };
            save.Click += delegate { SaveList(); };
            bar.Controls.Add(save);
        }
        else AcceptButton = run;
        layout.Controls.Add(bar, 0, 2);
        layout.SetColumnSpan(bar, 2);
        layout.Controls.Add(output, 0, 3);
        layout.SetColumnSpan(output, 2);
        Controls.Add(layout);
        run.Click += async delegate { await Run(); };
        cancel.Click += delegate { if (active != null) active.Cancel(); };
        FormClosed += delegate { if (active != null) active.Cancel(); };
    }

    static Label LabelFor(string text)
    {
        return new Label { AutoSize = true, Text = L10n.T(text), Padding = new Padding(0, 5, 10, 0) };
    }

    void SaveList()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(listPath));
            File.WriteAllText(listPath, input.Text, Encoding.UTF8);
            output.AppendText(L10n.T("已儲存清單") + Environment.NewLine);
        }
        catch (IOException ex) { output.AppendText(ex.Message + Environment.NewLine); }
        catch (UnauthorizedAccessException ex) { output.AppendText(ex.Message + Environment.NewLine); }
    }

    async Task Run()
    {
        string value = input.Text, dkim = selector.Text;
        output.Clear();
        run.Enabled = false;
        cancel.Enabled = true;
        using (var request = new CancellationTokenSource())
        {
            active = request;
            Action<string> append = text => { if (!IsDisposed) output.AppendText(text); };
            var progress = new Progress<string>(append);
            Action<string> update = ((IProgress<string>)progress).Report;
            try
            {
                if (mode == Mode.Mail)
                {
                    string domain = MailDomain(value);
                    string key = DnsName(dkim, true);
                    await Task.Run(() => QueryMail(domain, key, request.Token, update));
                }
                else if (mode == Mode.Monitor)
                {
                    await Monitor(value, request.Token, append);
                }
                else
                {
                    Uri uri = WebsiteTechnologyAnalyzer.ParseAddress(value);
                    if (uri == null) throw new ArgumentException(L10n.T("請輸入有效的 HTTP 或 HTTPS 網址。"));
                    if (mode == Mode.Redirects) await Redirects(uri, request.Token, append);
                    else await Launch(uri, request.Token, append);
                }
            }
            catch (OperationCanceledException)
            {
                append(L10n.T(request.IsCancellationRequested ? "已取消" : "檢查逾時") + Environment.NewLine);
            }
            catch (Exception ex)
            {
                append(ex.Message + Environment.NewLine);
            }
            finally
            {
                active = null;
                if (!IsDisposed)
                {
                    run.Enabled = true;
                    cancel.Enabled = false;
                }
            }
        }
    }

    static CancellationTokenSource RequestTimeout(CancellationToken token)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        return deadline;
    }

    static async Task Redirects(Uri uri, CancellationToken token, Action<string> append)
    {
        var lines = new StringBuilder();
        var elapsed = Stopwatch.StartNew();
        using (var deadline = RequestTimeout(token))
        {
            try
            {
                var report = await WebsiteTechnologyAnalyzer.Fetch(uri, deadline.Token, (address, status, location, ms) =>
                {
                    lines.AppendFormat("{0}  {1:N0} ms  {2}", status, ms, address).AppendLine();
                    if (location != null) lines.AppendLine("    Location: " + location);
                }, false);
                lines.AppendLine().AppendLine(L10n.T("最終網址") + " · " + report.Address);
            }
            finally
            {
                lines.AppendFormat("{0} · {1:N0} ms", L10n.T("量測總耗時"), elapsed.ElapsedMilliseconds).AppendLine();
                append(lines.ToString());
            }
        }
    }

    internal static string MailDomain(string value)
    {
        Uri input = WebsiteTechnologyAnalyzer.ParseAddress(value);
        if (input == null || input.HostNameType != UriHostNameType.Dns)
            throw new ArgumentException(L10n.T("請輸入有效的郵件網域。"));
        if (value.IndexOf('@') >= 0) throw new ArgumentException(L10n.T("請輸入有效的郵件網域。"));
        return DnsName(input.IdnHost, false);
    }

    static string DnsName(string value, bool allowEmpty)
    {
        string name = value.Trim().TrimEnd('.');
        if (allowEmpty && name.Length == 0) return "";
        if (name.Length > 253 || !Regex.IsMatch(name, @"^[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$"))
            throw new ArgumentException(L10n.T(allowEmpty ? "DKIM selector 格式無效。" : "請輸入有效的郵件網域。"));
        return name;
    }

    static void QueryMail(string domain, string key, CancellationToken token, Action<string> append)
    {
        MailRecord("MX", domain, 15, null, token, append);
        MailRecord("SPF", domain, 16, "v=spf1", token, append);
        MailRecord("DMARC", "_dmarc." + domain, 16, "v=DMARC1", token, append);
        token.ThrowIfCancellationRequested();
        if (key.Length > 0) MailRecord("DKIM", key + "._domainkey." + domain, 16, null, token, append);
        else append("DKIM · " + L10n.T("輸入寄信服務提供的 selector 後即可查詢。") + Environment.NewLine);
    }

    internal static bool MatchesTxt(string value, string prefix)
    {
        string text = value.Trim('"').TrimStart();
        return text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && (text.Length == prefix.Length || Char.IsWhiteSpace(text[prefix.Length]) || text[prefix.Length] == ';');
    }

    static void MailRecord(string label, string name, ushort type, string prefix, CancellationToken token, Action<string> append)
    {
        token.ThrowIfCancellationRequested();
        string details;
        try
        {
            var records = DomainDnsTool.DnsNsClient.Query(name, type).Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(value => prefix == null || MatchesTxt(value, prefix)).ToArray();
            details = records.Length == 0 ? L10n.T("查無資料") : String.Join(Environment.NewLine, records);
            if (prefix != null && records.Length > 1) details += Environment.NewLine + L10n.T("找到多筆政策記錄，請檢查 DNS 設定。");
        }
        catch (Exception ex)
        {
            details = L10n.T("DNS 查詢失敗") + " · " + ex.Message;
        }
        token.ThrowIfCancellationRequested();
        append(label + " · " + name + Environment.NewLine + details + Environment.NewLine + Environment.NewLine);
    }

    static async Task Monitor(string value, CancellationToken token, Action<string> append)
    {
        var entries = value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim()).Where(line => line.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (entries.Length == 0 || entries.Length > 30)
            throw new ArgumentException(L10n.T("請輸入 1 至 30 筆網址。"));
        foreach (string entry in entries)
        {
            token.ThrowIfCancellationRequested();
            Uri uri = WebsiteTechnologyAnalyzer.ParseAddress(entry);
            if (uri == null)
            {
                append(entry + " · " + L10n.T("網址無效") + Environment.NewLine);
                continue;
            }

            Uri certificateAddress = null;
            var timer = Stopwatch.StartNew();
            try
            {
                WebsiteTechnologyAnalyzer.Report report;
                using (var deadline = RequestTimeout(token))
                    report = await WebsiteTechnologyAnalyzer.Fetch(uri, deadline.Token, null, false);
                append(String.Format("HTTP {0} · {1:N0} ms · {2}{3}", report.Status, timer.ElapsedMilliseconds, report.Address, Environment.NewLine));
                if (report.Address.Scheme == "https") certificateAddress = report.Address;
            }
            catch (OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                append(entry + " · " + L10n.T("檢查逾時") + Environment.NewLine);
            }
            catch (Exception ex)
            {
                append(entry + " · " + ex.Message + Environment.NewLine);
                if (uri.Scheme == "https") certificateAddress = uri;
            }
            if (certificateAddress != null) append("    TLS · " + (await ReadCertificate(certificateAddress, token)) + Environment.NewLine);
        }
    }

    static async Task<string> ReadCertificate(Uri uri, CancellationToken token)
    {
        using (var deadline = RequestTimeout(token))
        using (var client = new TcpClient())
        using (deadline.Token.Register(client.Close))
        {
            DateTime? expires = null;
            SslPolicyErrors validation = SslPolicyErrors.None;
            try
            {
                await client.ConnectAsync(uri.IdnHost, uri.Port).ConfigureAwait(false);
                using (var tls = new SslStream(client.GetStream(), false, (sender, certificate, chain, errors) =>
                {
                    validation = errors;
                    if (certificate != null)
                        using (var leaf = new X509Certificate2(certificate)) expires = leaf.NotAfter.ToUniversalTime();
                    return errors == SslPolicyErrors.None;
                }))
                {
                    try { await tls.AuthenticateAsClientAsync(uri.IdnHost, null, SslProtocols.None, false).ConfigureAwait(false); }
                    catch (AuthenticationException) { if (!expires.HasValue) throw; }
                    if (expires.HasValue)
                    {
                        int days = (int)Math.Floor((expires.Value - DateTime.UtcNow).TotalDays);
                        string result = expires.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                            + " · " + String.Format(L10n.T("剩餘 {0} 天"), days);
                        return validation == SslPolicyErrors.None ? result : result + " · " + L10n.T("憑證驗證未通過") + " (" + validation + ")";
                    }
                }
                return L10n.T("無法取得憑證");
            }
            catch (Exception ex)
            {
                token.ThrowIfCancellationRequested();
                return deadline.IsCancellationRequested ? L10n.T("檢查逾時") : L10n.T("無法取得憑證") + " · " + ex.Message;
            }
        }
    }

    static async Task Launch(Uri uri, CancellationToken token, Action<string> append)
    {
        WebsiteTechnologyAnalyzer.Report home;
        using (var deadline = RequestTimeout(token))
            home = await WebsiteTechnologyAnalyzer.Fetch(uri, deadline.Token);
        append("HTTP " + home.Status + " · " + home.Address + Environment.NewLine + Environment.NewLine);
        append(SeoSummary(home));
        var origin = new Uri(home.Address.GetLeftPart(UriPartial.Authority));
        WebsiteTechnologyAnalyzer.Report robots = await CheckResource(new Uri(origin, "/robots.txt"), token, append);
        WebsiteTechnologyAnalyzer.Report sitemap = await CheckResource(new Uri(origin, "/sitemap.xml"), token, append);
        if (robots != null && Successful(robots.Status))
        {
            var advertised = Regex.Matches(robots.Html, @"^\s*Sitemap:\s*(\S+)", RegexOptions.IgnoreCase | RegexOptions.Multiline)
                .Cast<Match>().Select(match => match.Groups[1].Value).Distinct().Take(10);
            foreach (string location in advertised)
                append("robots.txt Sitemap: " + location + Environment.NewLine);
        }
        if (sitemap != null && Successful(sitemap.Status)
            && !Regex.IsMatch(sitemap.Html, @"<(?:[\w.-]+:)?(?:urlset|sitemapindex)(?:\s|>)", RegexOptions.IgnoreCase))
            append(L10n.T("sitemap.xml 回應未見 Sitemap XML 標記。") + Environment.NewLine);
    }

    static bool Successful(int code) { return code >= 200 && code < 300; }

    static async Task<WebsiteTechnologyAnalyzer.Report> CheckResource(Uri uri, CancellationToken token, Action<string> append)
    {
        try
        {
            using (var deadline = RequestTimeout(token))
            {
                var report = await WebsiteTechnologyAnalyzer.Fetch(uri, deadline.Token, null, true, true);
                append(uri.AbsolutePath + " · HTTP " + report.Status + " · " + report.Address + Environment.NewLine);
                return report;
            }
        }
        catch (Exception ex)
        {
            token.ThrowIfCancellationRequested();
            append(uri.AbsolutePath + " · " + ex.Message + Environment.NewLine);
            return null;
        }
    }

    internal static string SeoSummary(WebsiteTechnologyAnalyzer.Report report)
    {
        var canonical = new List<string>();
        var directives = new List<string>();
        string header;
        if (report.Headers.TryGetValue("X-Robots-Tag", out header)) directives.Add("X-Robots-Tag: " + header);

        string markup = Regex.Replace(report.Html, @"<!--.*?(?:-->|\z)|<script\b[^>]*>.*?</script\s*>", "",
            RegexOptions.Singleline | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        foreach (Match tag in Regex.Matches(markup, @"<(link|meta)\b(?:[^""'<>]|""[^""]*""|'[^']*')*>",
            RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)))
        {
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match attribute in Regex.Matches(tag.Value, @"\s([\w:-]+)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))",
                RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                string value = attribute.Groups[2].Success ? attribute.Groups[2].Value
                    : attribute.Groups[3].Success ? attribute.Groups[3].Value : attribute.Groups[4].Value;
                attributes[attribute.Groups[1].Value] = WebUtility.HtmlDecode(value);
            }

            string kind, valueText;
            if (tag.Groups[1].Value.Equals("link", StringComparison.OrdinalIgnoreCase)
                && attributes.TryGetValue("rel", out kind)
                && kind.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Contains("canonical", StringComparer.OrdinalIgnoreCase)
                && attributes.TryGetValue("href", out valueText))
            {
                Uri normalized;
                canonical.Add(Uri.TryCreate(report.Address, valueText, out normalized) ? normalized.AbsoluteUri : valueText);
            }
            if (tag.Groups[1].Value.Equals("meta", StringComparison.OrdinalIgnoreCase)
                && attributes.TryGetValue("name", out kind)
                && (kind.Equals("robots", StringComparison.OrdinalIgnoreCase) || kind.StartsWith("googlebot", StringComparison.OrdinalIgnoreCase)
                    || kind.Equals("bingbot", StringComparison.OrdinalIgnoreCase))
                && attributes.TryGetValue("content", out valueText))
                directives.Add(kind + ": " + valueText);
        }

        var text = new StringBuilder();
        text.AppendLine("canonical · " + (canonical.Count == 0 ? L10n.T("未偵測到") : String.Join(" | ", canonical)));
        if (canonical.Distinct().Count() > 1) text.AppendLine(L10n.T("找到多個不同的 canonical 網址。"));
        foreach (string directive in directives) text.AppendLine(directive);
        bool noindex = directives.Any(value => Regex.IsMatch(value, @"\b(?:noindex|none)\b", RegexOptions.IgnoreCase));
        text.AppendLine("noindex · " + L10n.T(noindex ? "已偵測到" : "未偵測到"));
        return text.AppendLine().ToString();
    }
}
