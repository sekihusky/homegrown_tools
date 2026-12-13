using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class CurrencyConverter : ConversionForm
{
    private sealed class Quote
    {
        public string result { get; set; }
        public string base_code { get; set; }
        public long time_last_update_unix { get; set; }
        public Dictionary<string, decimal> rates { get; set; }
    }

    private readonly Button refresh;
    private readonly Label timestamp = Caption(L10n.T("正在取得每日參考匯率…"));
    private readonly Dictionary<string, string> currencies = new Dictionary<string, string> {
        { "USD", L10n.T("美元") }, { "TWD", L10n.T("新台幣") }, { "JPY", L10n.T("日圓") }, { "EUR", L10n.T("歐元") },
        { "CNY", L10n.T("人民幣") }, { "HKD", L10n.T("港幣") }, { "KRW", L10n.T("韓元") }, { "GBP", L10n.T("英鎊") },
        { "AUD", L10n.T("澳幣") }, { "CAD", L10n.T("加幣") }, { "SGD", L10n.T("新加坡元") }, { "THB", L10n.T("泰銖") },
        { "MYR", L10n.T("馬來西亞令吉") }, { "VND", L10n.T("越南盾") }, { "INR", L10n.T("印度盧比") }, { "CHF", L10n.T("瑞士法郎") }
    };
    private Dictionary<string, decimal> rates;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new CurrencyConverter());
    }

    private CurrencyConverter() : base(L10n.T("貨幣換算"))
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        refresh = ActionButton(L10n.T("更新匯率"), LoadRates);
        AddRow(Row(refresh, timestamp));
        AddConversionFields();
        var link = new LinkLabel { Text = "Rates By Exchange Rate API", AutoSize = true };
        link.LinkClicked += delegate {
            try { Process.Start("https://www.exchangerate-api.com/"); }
            catch (System.ComponentModel.Win32Exception ex) { Status.Text = ex.Message; }
        };
        AddRow(link);
        Shown += LoadRates;
    }

    private async void LoadRates(object sender, EventArgs args)
    {
        refresh.Enabled = false;
        try
        {
            if (!NetworkInterface.GetIsNetworkAvailable())
            {
                Warn(L10n.T("目前沒有可用的網路連線。"));
                return;
            }
            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 262144 })
            {
                using (var response = await client.GetAsync("https://open.er-api.com/v6/latest/USD"))
                {
                    if (IsDisposed) return;
                    if (!response.IsSuccessStatusCode)
                    {
                        Warn(String.Format(L10n.T("匯率服務暫時無法使用（HTTP {0}）。"), (int)response.StatusCode));
                        return;
                    }
                    string json = await response.Content.ReadAsStringAsync();
                    if (!IsDisposed) ApplyQuote(json);
                }
            }
        }
        catch (HttpRequestException) { Warn(L10n.T("無法連線至匯率 API，請檢查網路連線。")); }
        catch (OperationCanceledException) { Warn(L10n.T("匯率 API 連線逾時，請檢查網路連線。")); }
        catch (Exception ex)
        {
            if (!(ex is ArgumentException ||
                ex is InvalidOperationException || ex is FormatException || ex is OverflowException ||
                ex is System.Reflection.TargetInvocationException)) throw;
            Warn(L10n.T("匯率 API 回傳的資料不完整，請稍後再試。"));
        }
        finally { if (!IsDisposed) refresh.Enabled = true; }
    }

    private void Warn(string reason)
    {
        if (IsDisposed || Disposing) return;
        string detail;
        if (rates == null)
        {
            timestamp.Text = L10n.T("尚未取得匯率");
            detail = L10n.T("目前無法換算。");
        }
        else
        {
            detail = String.Format(L10n.T("仍沿用上次取得的匯率（{0}）。"), timestamp.Text);
        }
        Status.Text = detail;
        MessageBox.Show(this, reason + "\r\n" + detail + L10n.T("\r\n請按「更新匯率」重試。"),
            L10n.T("匯率更新失敗"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ApplyQuote(string json)
    {
        Quote data = new JavaScriptSerializer().Deserialize<Quote>(json);
        if (data == null || data.result != "success" || data.base_code != "USD" || data.rates == null ||
            !data.rates.ContainsKey("USD") || !data.rates.ContainsKey("TWD") ||
            data.rates.Any(pair => pair.Value <= 0) || data.time_last_update_unix <= 0)
            throw new InvalidOperationException(L10n.T("匯率資料不完整"));
        DateTime date = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(data.time_last_update_unix);
        var codes = currencies.Keys.Where(data.rates.ContainsKey)
            .Concat(data.rates.Keys.Where(code => !currencies.ContainsKey(code)).OrderBy(code => code)).ToList();
        int source = codes.IndexOf(From.Text.Split(' ')[0]);
        int target = codes.IndexOf(To.Text.Split(' ')[0]);
        rates = data.rates;
        timestamp.Text = L10n.T("每日參考匯率　") + date.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        SetOptions(codes.Select(code => currencies.ContainsKey(code) ? code + " " + currencies[code] : code).ToArray(),
            source >= 0 ? source : codes.IndexOf("USD"), target >= 0 ? target : codes.IndexOf("TWD"));
    }

    protected override string Calculate(decimal input)
    {
        string source = From.Text.Split(' ')[0];
        string target = To.Text.Split(' ')[0];
        decimal rate = rates[target] / rates[source];
        Status.Text = String.Format("1 {0} ≈ {1:G10} {2}", source, rate, target);
        return (input * rate).ToString("G12");
    }
}
