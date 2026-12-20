using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class WebsiteTechnologyAnalyzer : Form
{
    const int HtmlLimit = 512 * 1024;
    const int RedirectLimit = 8;
    readonly TextBox address = new TextBox { Dock = DockStyle.Fill };
    readonly Button analyze = new Button { Text = L10n.T("分析網站"), AutoSize = true };
    readonly Label status = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    readonly DataGridView results = new DataGridView
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = SystemColors.Window
    };
    CancellationTokenSource active;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new WebsiteTechnologyAnalyzer());
    }

    internal WebsiteTechnologyAnalyzer()
    {
        Text = L10n.T("網站技術分析");
        ClientSize = new Size(920, 510);
        MinimumSize = new Size(660, 360);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft JhengHei UI", 10);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 3, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = L10n.T("網址"), AutoSize = true, Padding = new Padding(0, 5, 5, 0) }, 0, 0);
        layout.Controls.Add(address, 1, 0);
        layout.Controls.Add(analyze, 2, 0);
        layout.Controls.Add(status, 0, 1);
        layout.SetColumnSpan(status, 3);
        results.Columns.Add("category", L10n.T("類別"));
        results.Columns.Add("technology", L10n.T("技術"));
        results.Columns.Add("confidence", L10n.T("判定類型"));
        results.Columns.Add("evidence", L10n.T("判斷依據"));
        results.Columns[0].FillWeight = 75;
        results.Columns[1].FillWeight = 85;
        results.Columns[2].FillWeight = 75;
        results.Columns[3].FillWeight = 165;
        layout.Controls.Add(results, 0, 2);
        layout.SetColumnSpan(results, 3);
        var explanation = new Label
        {
            Text = L10n.T("直接線索來自公開回應；推測依已辨識的技術推導。結果可能不完整。"),
            AutoSize = true, Padding = new Padding(0, 7, 0, 0)
        };
        layout.Controls.Add(explanation, 0, 3);
        layout.SetColumnSpan(explanation, 3);
        Controls.Add(layout);
        AcceptButton = analyze;
        analyze.Click += async delegate { await Analyze(); };
        FormClosed += delegate { if (active != null) active.Cancel(); };
    }

    async Task Analyze()
    {
        Uri target = ParseAddress(address.Text);
        if (target == null)
        {
            status.Text = L10n.T("請輸入有效的 HTTP 或 HTTPS 網址。");
            return;
        }

        results.Rows.Clear();
        analyze.Enabled = false;
        status.Text = L10n.T("正在分析網站…");
        using (var request = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
        {
            active = request;
            try
            {
                Report report = await Fetch(target, request.Token);
                if (IsDisposed) return;
                foreach (string[] row in Detect(report.Headers, report.Html)) results.Rows.Add(row);
                status.Text = "HTTP " + report.Status + " · " + report.Address.AbsoluteUri;
                if (results.Rows.Count == 0) status.Text += " · " + L10n.T("未偵測到可辨識的技術");
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) status.Text = L10n.T("分析逾時");
            }
            catch (Exception ex)
            {
                if (!IsDisposed) status.Text = L10n.T("無法分析網站") + " · " + ex.Message;
            }
            finally
            {
                active = null;
                if (!IsDisposed) analyze.Enabled = true;
            }
        }
    }

    internal static Uri ParseAddress(string input)
    {
        string text = input.Trim();
        if (text.Length == 0) return null;
        if (!text.Contains("://")) text = "https://" + text;
        Uri uri;
        return Uri.TryCreate(text, UriKind.Absolute, out uri) && IsWebAddress(uri) ? uri : null;
    }

    static bool IsWebAddress(Uri uri)
    {
        return (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.Host.Length > 0 && uri.UserInfo.Length == 0;
    }

    internal sealed class Report
    {
        public Uri Address;
        public int Status;
        public string Html;
        public Dictionary<string, string> Headers;
    }

    internal static async Task<Report> Fetch(Uri target, CancellationToken token,
        Action<Uri, int, Uri, long> onResponse = null, bool readBody = true, bool readNonHtml = false)
    {
        using (var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false, UseCookies = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        })
        using (var client = new HttpClient(handler))
        {
            var visited = new HashSet<Uri>();
            for (int i = 0; i <= RedirectLimit; i++)
            {
                if (!visited.Add(target)) break;
                var timer = System.Diagnostics.Stopwatch.StartNew();
                using (var response = await client.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false))
                {
                    int code = (int)response.StatusCode;
                    Uri location = response.Headers.Location;
                    if (onResponse != null) onResponse(target, code, location, timer.ElapsedMilliseconds);
                    if (location != null && (code == 301 || code == 302 || code == 303 || code == 307 || code == 308))
                    {
                        Uri next = new Uri(target, location);
                        if (!IsWebAddress(next)) throw new InvalidOperationException(L10n.T("網站轉址到不支援的網址。"));
                        target = next;
                        continue;
                    }

                    var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var header in response.Headers) headers[header.Key] = String.Join(", ", header.Value);
                    var type = response.Content.Headers.ContentType;
                    bool html = type == null || type.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase)
                        || type.MediaType.Equals("application/xhtml+xml", StringComparison.OrdinalIgnoreCase);
                    return new Report
                    {
                        Address = target, Status = code, Headers = headers,
                        Html = readBody && (html || readNonHtml) ? await ReadHtml(response.Content, type == null ? null : type.CharSet, token).ConfigureAwait(false) : ""
                    };
                }
            }
            throw new InvalidOperationException(L10n.T("網站轉址過多或出現循環。"));
        }
    }

    static async Task<string> ReadHtml(HttpContent content, string charset, CancellationToken token)
    {
        Encoding encoding = Encoding.UTF8;
        if (!String.IsNullOrWhiteSpace(charset))
        {
            try { encoding = Encoding.GetEncoding(charset.Trim('"')); }
            catch (ArgumentException) { }
        }

        using (var stream = await content.ReadAsStreamAsync().ConfigureAwait(false))
        using (token.Register(stream.Dispose))
        using (var bytes = new MemoryStream())
        {
            try
            {
                var buffer = new byte[8192];
                while (bytes.Length < HtmlLimit)
                {
                    int count = await stream.ReadAsync(buffer, 0, Math.Min(buffer.Length, HtmlLimit - (int)bytes.Length), token).ConfigureAwait(false);
                    if (count == 0) break;
                    bytes.Write(buffer, 0, count);
                }

                token.ThrowIfCancellationRequested();
                bytes.Position = 0;
                using (var reader = new StreamReader(bytes, encoding, true)) return reader.ReadToEnd();
            }
            catch (IOException) { token.ThrowIfCancellationRequested(); throw; }
            catch (ObjectDisposedException) { token.ThrowIfCancellationRequested(); throw; }
        }
    }

    internal static List<string[]> Detect(IDictionary<string, string> headers, string html)
    {
        // Inspect markup signals and public headers. Header values are self-reported.
        var found = new List<string[]>();
        string markup = Regex.Replace(html, @"<!--.*?(?:-->|\z)", "", RegexOptions.Singleline, TimeSpan.FromSeconds(1));
        string assets = MatchValues(markup, @"<(?:script|link|img)\b[^>]*?\s(?:src|href)\s*=\s*[""']([^""']+)[""']");
        string generators = MatchValues(markup, @"<meta\b(?=[^>]*\sname\s*=\s*[""']generator[""'])[^>]*\scontent\s*=\s*[""']([^""']+)[""']");
        string server = Header(headers, "Server"), poweredBy = Header(headers, "X-Powered-By");
        Add(found, "CMS", "WordPress", Has(assets, "/wp-content/") ? "wp-content" : Has(assets, "/wp-includes/") ? "wp-includes" : Has(generators, "WordPress") ? "generator" : "");
        Add(found, "CMS", "Drupal", Has(generators, "Drupal") ? "generator" : Header(headers, "X-Drupal-Cache").Length > 0 ? "X-Drupal-Cache" : "");
        Add(found, "CMS", "Joomla", Has(generators, "Joomla"), "generator");
        Add(found, "CMS", "Ghost", Has(generators, "Ghost"), "generator");
        Add(found, "CMS", "Webflow", Has(generators, "Webflow") ? "generator" : Has(markup, "data-wf-page=") ? "data-wf-page" : "");
        Add(found, "電商", "Shopify", Has(assets, "cdn.shopify.com/") ? "cdn.shopify.com" : Header(headers, "X-ShopId").Length > 0 ? "X-ShopId" : "");
        Add(found, "電商", "WooCommerce", Has(assets, "/plugins/woocommerce/") ? "plugins/woocommerce" : Has(generators, "WooCommerce") ? "generator" : "");
        Add(found, "前端框架", "Next.js", Has(assets, "/_next/") ? "/_next/" : Has(markup, "id=\"__NEXT_DATA__\"") ? "__NEXT_DATA__" : Has(poweredBy, "Next.js") ? "X-Powered-By" : "");
        Add(found, "前端框架", "Nuxt", Has(assets, "/_nuxt/") ? "/_nuxt/" : Has(markup, "id=\"__NUXT_DATA__\"") ? "__NUXT_DATA__" : "");
        Add(found, "前端框架", "Angular", Has(markup, " ng-version="), "ng-version");
        Add(found, "前端框架", "Gatsby", Has(generators, "Gatsby") ? "generator" : Has(markup, "id=\"___gatsby\"") ? "___gatsby" : "");
        Add(found, "前端框架", "jQuery", Has(assets, "/jquery") || Has(assets, "jquery.min.js"), "jQuery script");
        Add(found, "執行環境", "ASP.NET", Has(poweredBy, "ASP.NET") ? "X-Powered-By" : Header(headers, "X-AspNet-Version").Length > 0 ? "X-AspNet-Version" : "");
        Add(found, "執行環境", "PHP", Has(poweredBy, "PHP"), "X-Powered-By");
        Add(found, "執行環境", "Express", Has(poweredBy, "Express"), "X-Powered-By");
        Add(found, "伺服器", "nginx", Has(server, "nginx"), "Server");
        Add(found, "伺服器", "Apache HTTP Server", Has(server, "Apache"), "Server");
        Add(found, "伺服器", "Microsoft IIS", Has(server, "Microsoft-IIS"), "Server");
        Add(found, "伺服器", "LiteSpeed", Has(server, "LiteSpeed"), "Server");
        Add(found, "CDN／代管", "Cloudflare", Has(server, "cloudflare") ? "Server" : Header(headers, "CF-Ray").Length > 0 ? "CF-Ray" : "");
        Add(found, "CDN／代管", "Vercel", Has(server, "Vercel") ? "Server" : Header(headers, "X-Vercel-Id").Length > 0 ? "X-Vercel-Id" : "");
        Add(found, "CDN／代管", "Netlify", Has(server, "Netlify") ? "Server" : Header(headers, "X-Nf-Request-Id").Length > 0 ? "X-Nf-Request-Id" : "");
        Add(found, "CDN／代管", "Amazon CloudFront", Header(headers, "X-Amz-Cf-Id").Length > 0, "X-Amz-Cf-Id");
        Add(found, "分析與行銷", "Google Tag Manager", Has(assets, "googletagmanager.com/gtm.js") || Has(markup, "www.googletagmanager.com/gtm.js?id=GTM-"), "gtm.js");
        Add(found, "分析與行銷", "Google Analytics", Has(assets, "google-analytics.com/") ? "google-analytics.com" : Has(assets, "googletagmanager.com/gtag/js?id=G-") ? "gtag" : "");
        Add(found, "分析與行銷", "Meta Pixel", Has(assets, "connect.facebook.net/") && Has(assets, "fbevents.js"), "fbevents.js");
        AddBackendInferences(found);
        return found;
    }

    static void AddBackendInferences(List<string[]> found)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string[] row in found) names.Add(row[1]);

        if (!names.Contains("PHP"))
        {
            foreach (string cms in new[] { "WordPress", "Drupal", "Joomla" })
            {
                if (!names.Contains(cms)) continue;
                found.Add(new[] { L10n.T("執行環境"), "PHP", L10n.T("推測"), cms + " · " + L10n.T("依 CMS 的執行環境推測") });
                break;
            }
        }

        if (names.Contains("WordPress"))
        {
            found.Add(new[] { L10n.T("資料庫"), "MySQL / MariaDB", L10n.T("推測"), L10n.T("WordPress 常用其一，公開回應無法區分。") });
        }
    }

    static string MatchValues(string html, string pattern)
    {
        var values = new StringBuilder();
        foreach (Match match in Regex.Matches(html, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)))
            values.AppendLine(WebUtility.HtmlDecode(match.Groups[1].Value));
        return values.ToString();
    }

    static string Header(IDictionary<string, string> headers, string name)
    {
        string value;
        return headers.TryGetValue(name, out value) ? value : "";
    }

    static bool Has(string text, string marker)
    {
        return text.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static void Add(List<string[]> found, string category, string name, string evidence)
    {
        if (evidence.Length > 0) found.Add(new[] { L10n.T(category), name, L10n.T("直接線索"), evidence });
    }

    static void Add(List<string[]> found, string category, string name, bool matched, string evidence)
    {
        if (matched) Add(found, category, name, evidence);
    }
}
