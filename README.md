# Homegrown Tools

繁體中文 · [简体中文](README.zh-CN.md) · [English](README.en-US.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

Homegrown Tools 是一套 Windows 10／11 可攜式工具，涵蓋開發、網站與網域、網路管理、系統維護、多媒體與個人應用。

## 快速開始

1. 下載或複製專案，保留 `release/` 裡的資料夾結構。
2. 開啟 [工具總覽](release/ToolLauncher.exe)，選擇分類或按 **Ctrl+F** 搜尋。按 **Esc** 返回分類首頁。
3. 卡片的「開啟工具」會啟動獨立程式，「使用說明」會開啟該工具的文件。有依賴的工具可依卡片提示安裝。

若要換電腦使用，請一併保留所需依賴。格式轉換使用 `release/VideoCompressor/ffmpeg.exe`，可從總覽補齊，或執行 [格式轉換建置腳本](build-media-format-converter.ps1)。

## 網站與網域

這五個工具各有獨立卡片，可從「網站與網域」直接開啟。

- **網站技術分析**會辨識公開回應中的 CMS、前端框架、伺服器和 CDN，並標示直接線索和後端推測。例如從 WordPress 特徵推測 PHP 與 MySQL／MariaDB。[使用說明](docs/website-technology-analyzer/README.md)
- **網址轉址與耗時**逐跳列出 HTTP 狀態碼、Location、收到回應標頭的時間及最終網址。[使用說明](docs/website-redirect-check/README.md)
- **郵件網域 DNS 檢查**查詢 MX、SPF 和 DMARC。填入郵件服務的 selector 也能查詢 DKIM。[使用說明](docs/mail-domain-dns-check/README.md)
- **網站清單巡檢**可儲存網址清單，每次手動檢查最多 30 筆的 HTTP 狀態、耗時和 HTTPS 憑證到期日。[使用說明](docs/website-list-monitor/README.md)
- **網站上線檢查**讀取最終頁面的 canonical 和 noindex，並檢查 `robots.txt` 與 `sitemap.xml`。[使用說明](docs/website-launch-check/README.md)

## 開發、系統與多媒體

- **JSON／文字比對**在開發工具箱內使用。API 測試工具的「送到比對」可保留第一次回應作為基準。[開發工具箱](docs/dev-toolbox/README.md) · [API 測試工具](docs/api-tester/README.md)
- **本機開發診斷**列出連接埠占用及 PHP、Node.js、Git 的版本和 PATH 位置。[使用說明](docs/local-dev-diagnostics/README.md)
- **.NET Framework 檢查工具**顯示本機 3.5／4.x 狀態，也能查看指定程式的 `.exe.config` 所宣告的執行階段。[使用說明](docs/check-dotnet-framework/README.md)
- **格式轉換**支援影片、音訊與圖片，共 13 種輸出格式。[使用說明](docs/media-format-converter/README.md)

## 介面語言

工具總覽與支援多語的工具預設跟隨 Windows 顯示語言，支援繁體中文、簡體中文、英文、日文和韓文。其他語言預設使用英文。日期及數值沿用 Windows 地區格式，技術輸出依來源顯示。

從工具總覽上方的語言選單切換，總覽會重新開啟。已開啟的工具在下次啟動時套用。選擇「自動偵測」可恢復跟隨 Windows。偏好只儲存在 `%LOCALAPPDATA%\HomegrownTools\language.json`。介面和說明翻譯已內嵌，可離線使用。

## 工具列表

| 工具 | 用途 | 執行檔 | 文件 | 依賴／安裝 | 分類 |
| --- | --- | --- | --- | --- | --- |
| 網站圖片減肥 | 選取資料夾批次壓縮 JPG、PNG、WebP，保留尺寸並自動備份 | [`ImageCompressor.exe`](release/ImageCompressor/ImageCompressor.exe) | [使用說明](docs/image-compressor/README.md) | [Magick.NET-Q8-x64.dll, Magick.NET.Core.dll, Magick.Native-Q8-x64.dll](build-image-compressor.ps1) | 多媒體工具 |
| API 測試工具 | 編輯 HTTP 請求、驗證與 Body，查看回應並儲存收藏 | [`ApiTester.exe`](release/ApiTester.exe) | [使用說明](docs/api-tester/README.md) | — | 開發工具 |
| C 槽清理助手 | 預覽舊暫存檔與當機報告，勾選後移到資源回收筒 | [`DiskCleanupHelper.exe`](release/DiskCleanupHelper.exe) | [使用說明](docs/disk-cleanup-helper/README.md) | — | 系統維護 |
| 硬碟健康檢查 | 查看開機磁碟、SSD／HDD 可靠性資料及最近 7 天的儲存事件 | [`DiskHealthChecker.exe`](release/DiskHealthChecker.exe) | [使用說明](docs/disk-health-checker/README.md) | — | 系統維護 |
| 硬體規格偵測 | 列出 CPU、記憶體、顯示卡、主機板、BIOS 與實體磁碟規格 | [`HardwareSpecs.exe`](release/HardwareSpecs.exe) | [使用說明](docs/hardware-specs/README.md) | — | 系統維護 |
| SSL 憑證到期檢測 | 選取本機憑證，查看到期日、剩餘天數與憑證鏈 | [`SslCertificateChecker.exe`](release/SslCertificateChecker.exe) | [使用說明](docs/ssl-certificate-checker/README.md) | — | 網站與網域 |
| HTTP 協定檢測 | 輸入網址實測 HTTP/1.1、HTTP/2、HTTP/3，顯示狀態碼與耗時 | [`HttpProtocolChecker.exe`](release/HttpProtocolChecker/HttpProtocolChecker.exe) | [使用說明](docs/http-protocol-checker/README.md) | [curl.exe, libcurl-x64.dll](build-http-protocol-checker.ps1) | 網站與網域 |
| 網路修復小幫手 | 清除 DNS 快取、更新 DHCP IP、網路設定及 DNS／Ping 測試 | [`NetworkHelper.exe`](release/NetworkHelper.exe) | [使用說明](docs/network-helper/README.md) | — | 網路管理 |
| 網路路徑診斷 | 使用 tracert 與 pathping 追蹤路徑、延遲及封包遺失 | [`PathDiagnostics.exe`](release/PathDiagnostics.exe) | [使用說明](docs/path-diagnostics/README.md) | — | 網路管理 |
| Port 連線測試工具 | 不依賴 Telnet，測試 TCP Port、SSL/TLS 握手與憑證狀態 | [`PortChecker.exe`](release/PortChecker.exe) | [使用說明](docs/port-checker/README.md) | — | 網路管理 |
| 網域 IP / DNS 查詢工具 | 查詢網域註冊日期、DNS，以及 IP 的 ISP／ASN／推估地區 | [`DomainDnsTool.exe`](release/DomainDnsTool.exe) | [使用說明](docs/domain-dns-tool/README.md) | — | 網站與網域 |
| DNS 更新檢查工具 | 比較主要公共 DNS 的 A／AAAA 回應，查看 IP 是否一致 | [`DnsPropagationChecker.exe`](release/DnsPropagationChecker.exe) | [使用說明](docs/dns-propagation-checker/README.md) | — | 網站與網域 |
| Hosts 檔案編輯器 | 搜尋、編輯、停用及備份 Windows hosts 規則 | [`HostsFileEditor.exe`](release/HostsFileEditor.exe) | [使用說明](docs/hosts-file-editor/README.md) | — | 網路管理 |
| 區域網路裝置掃描器 | 搜尋同一 C Class 網段內使用中的 IP、名稱、類型與 MAC | [`LanDeviceScanner.exe`](release/LanDeviceScanner.exe) | [使用說明](docs/lan-device-scanner/README.md) | — | 網路管理 |
| SSH 站台管理器 | 管理 SSH 站台，以密碼或私鑰連線並支援多台終端並排檢視 | [`SshManager.exe`](release/SshManager.exe) | [使用說明](docs/ssh-manager/README.md) | — | 系統維護 |
| 資料夾命令提示字元 | 選擇資料夾後，以一般或系統管理員權限開啟命令提示字元 | [`FolderCommandLauncher.exe`](release/FolderCommandLauncher.exe) | [使用說明](docs/folder-command-launcher/README.md) | — | 開發工具 |
| 全球網址回應測試 | 從主要城市測量網址回應時間，顯示 HTTP、連線失敗及逾時 | [`GlobalUrlChecker.exe`](release/GlobalUrlChecker.exe) | [使用說明](docs/global-url-checker/README.md) | — | 網站與網域 |
| 網站技術分析 | 輸入網址辨識 CMS、前端框架、伺服器與 CDN | [`WebsiteTechnologyAnalyzer.exe`](release/WebsiteTechnologyAnalyzer.exe) | [使用說明](docs/website-technology-analyzer/README.md) | — | 網站與網域 |
| 網址轉址與耗時 | 逐跳查看 HTTP 轉址、狀態碼及耗時 | [`WebsiteRedirectCheck.exe`](release/WebsiteRedirectCheck.exe) | [使用說明](docs/website-redirect-check/README.md) | — | 網站與網域 |
| 郵件網域 DNS 檢查 | 查詢郵件網域的 MX、SPF、DMARC 與 DKIM | [`MailDomainDnsCheck.exe`](release/MailDomainDnsCheck.exe) | [使用說明](docs/mail-domain-dns-check/README.md) | — | 網站與網域 |
| 網站清單巡檢 | 儲存網址並批次查看回應、耗時與憑證到期日 | [`WebsiteListMonitor.exe`](release/WebsiteListMonitor.exe) | [使用說明](docs/website-list-monitor/README.md) | — | 網站與網域 |
| 網站上線檢查 | 檢查 robots.txt、sitemap.xml、canonical 與 noindex | [`WebsiteLaunchCheck.exe`](release/WebsiteLaunchCheck.exe) | [使用說明](docs/website-launch-check/README.md) | — | 網站與網域 |
| 影片減肥 | 盡量保留視覺畫質，壓縮 MP4 並可先試壓 | [`VideoCompressor.exe`](release/VideoCompressor/VideoCompressor.exe) | [使用說明](docs/video-compressor/README.md) | [ffmpeg.exe, ffprobe.exe](build-video-compressor.ps1) | 多媒體工具 |
| 影片減肥 · 資料夾版 | 批次壓縮資料夾內的影片並保留原始檔 | [`FolderVideoCompressor.exe`](release/FolderVideoCompressor/FolderVideoCompressor.exe) | [使用說明](docs/folder-video-compressor/README.md) | [ffmpeg.exe, ffprobe.exe](build-folder-video-compressor.ps1) | 多媒體工具 |
| 影片剪輯 | 保留 MP4 指定的起訖時間片段 | [`VideoTrimmer.exe`](release/VideoTrimmer/VideoTrimmer.exe) | [使用說明](docs/video-trimmer/README.md) | [ffmpeg.exe](build-video-trimmer.ps1) | 多媒體工具 |
| 格式轉換 | 轉換常用影片、音訊與圖片格式 | [`MediaFormatConverter.exe`](release/MediaFormatConverter.exe) | [使用說明](docs/media-format-converter/README.md) | [VideoCompressor/ffmpeg.exe](build-media-format-converter.ps1) | 多媒體工具 |
| 開發工具箱 | 編碼／解碼、雜湊、JSON 與 URL 格式化 | [`DevToolbox.exe`](release/DevToolbox.exe) | [使用說明](docs/dev-toolbox/README.md) | — | 開發工具 |
| 本機開發診斷 | 查看連接埠占用與 PHP、Node.js、Git 版本 | [`LocalDevDiagnostics.exe`](release/LocalDevDiagnostics.exe) | [使用說明](docs/local-dev-diagnostics/README.md) | — | 開發工具 |
| IIS 檢查工具 | 檢查本機 IIS 的設定、可能相關的軟體與活動線索 | [`Check-IIS.exe`](release/Check-IIS.exe) | [使用說明](docs/check-iis/README.md) | — | 系統維護 |
| .NET Framework 檢查工具 | 查看 3.5、4.x 安裝狀態及程式設定檔宣告的版本需求 | [`Check-DotNetFramework.cmd`](tools/check-dotnet-framework/Check-DotNetFramework.cmd) | [使用說明](docs/check-dotnet-framework/README.md) | — | 系統維護 |
| 個人待辦 Todo | 在本機新增、整理及追蹤待辦事項 | [`PersonalTodo.exe`](release/PersonalTodo.exe) | [使用說明](docs/personal-todo/README.md) | — | 個人應用 |
| 密碼產生器 | 設定長度與字元種類，產生隨機密碼 | [`PasswordGenerator.exe`](release/PasswordGenerator.exe) | [使用說明](docs/password-generator/README.md) | — | 個人應用 |
| 檔案批次改名 | 預覽文字取代、前後綴與流水號，檢查檔名衝突 | [`BatchRenamer.exe`](release/BatchRenamer.exe) | [使用說明](docs/batch-renamer/README.md) | — | 個人應用 |
| 單位換算 | 換算長度、重量、溫度、面積、容量、速度與資料大小 | [`UnitConverter.exe`](release/UnitConverter.exe) | [使用說明](docs/unit-converter/README.md) | — | 個人應用 |
| 貨幣換算 | 查詢每日參考匯率，換算新台幣、美元、日圓等貨幣 | [`CurrencyConverter.exe`](release/CurrencyConverter.exe) | [使用說明](docs/currency-converter/README.md) | — | 個人應用 |
| 工具總覽 | 瀏覽工具、了解用途並開啟對應程式 | [`ToolLauncher.exe`](release/ToolLauncher.exe) | [使用說明](docs/tool-launcher/README.md) | — | — |

## 使用需求

- Windows 10 或 Windows 11
- 個別工具所需的執行環境請見其使用說明
- 工具皆以免安裝使用為原則

個別工具可能需要網路連線或系統管理員權限，請參閱各自的使用說明。

## 重建網站工具與總覽

在專案根目錄開啟 PowerShell，再執行所需的建置腳本。

```powershell
.\build-website-technology-analyzer.ps1
.\build-website-checks.ps1
.\build-tool-launcher.ps1
```

`build-website-checks.ps1` 會產出轉址、郵件 DNS、清單巡檢和上線檢查四支獨立執行檔。更新工具列表或使用說明後，重建工具總覽可同步更新內嵌的目錄和說明。

## 在其他電腦重新建置影片減肥工具

`VideoCompressor` 使用 FFmpeg 壓縮影片。由於 FFmpeg 執行檔超過一般 GitHub repository 的單檔大小限制，GitHub 上只保留建置腳本，不直接保存 `ffmpeg.exe` 與 `ffprobe.exe`。

在另一台 Windows 電腦 clone 或 pull 專案後，請先確認該電腦可以連線到網際網路，再執行以下任一方式：

```powershell
powershell -ExecutionPolicy Bypass -File .\build-video-compressor.ps1
```

或直接雙擊專案根目錄的 `build-video-compressor.cmd`。

建置腳本會從 FFmpeg Windows essentials build 下載壓縮檔、驗證 SHA256，將 `ffmpeg.exe` 和 `ffprobe.exe` 放入 `release/VideoCompressor/`，並重新編譯 `VideoCompressor.exe`。完成後請複製整個 `release/VideoCompressor/` 資料夾使用，不要只複製 EXE。

## 技術與部署原則

- 新增工具不綁定 C# 或 .NET Framework；依功能需求選擇合適技術即可。
- Windows 工具以免安裝為優先：使用者應能直接從 `release/` 執行，不要求另行安裝 SSH 客戶端或其他應用程式。
- 可假設目標主機已有 .NET Framework 4.x；若採用其他執行環境，必須隨成品提供可攜式 runtime，或確認為 Windows 10／11 內建元件。
- 成品不得要求使用者額外執行安裝程序；必要相依檔須與執行檔一同發行。

## 發行目錄規則

- `release/` 固定存放已建置、打包完成且可直接使用的成品；原始碼、建置暫存與開發用相依套件放在其他目錄。
- 可獨立執行的單檔 EXE 直接放在 `release/`，例如 `release/SshManager.exe`。
- 每個完成的 EXE 都必須內嵌專屬的 Windows 圖示（`.ico`），並在其建置腳本中以編譯器的圖示選項指定；圖示來源檔應保留在 `assets/icons/`。
- 若 EXE 需要附帶 DLL、設定範本、資源或可攜式 runtime 等相關檔案，必須在 `release/<工具名稱>/` 建立專屬資料夾，將 EXE 與全部必要檔案一起放入，保留執行所需的相對路徑。
- 可獨立攜帶的多檔工具應保留整個專屬資料夾。共享依賴的工具須在工具列表與使用說明標示依賴的位置。
- 建置腳本、工具列表與使用說明中的執行檔路徑須遵循上述規則並保持一致。

## 新增工具的文件規則

為了讓工具數量增加後仍容易瀏覽，新增工具時請遵循以下規則：

1. 使用小寫英文與連字號建立 `docs/<工具代號>/README.md`，例如 `docs/port-checker/README.md`。
2. README 至少包含「功能」、「使用方式」、「系統需求」及「重新建置」。
3. 成品依「發行目錄規則」放在 `release/` 或其工具專屬資料夾，檔名應能直接辨識工具。
4. 在本頁的「工具列表」新增一列，連結執行檔與個別文件，並在「分類」填入「開發工具」、「網站與網域」、「網路管理」、「系統維護」、「多媒體工具」或「個人應用」。工具總覽會在下次開啟時讀取這張表。
5. 原始碼及建置腳本使用一致的工具名稱，避免新增後難以配對。
6. 介面文字使用 `L10n.T("繁體中文原文")`。在 [Messages.tsv](Localization/Messages.tsv) 登記名稱、用途和介面字串，在 [Help.tsv](Localization/Help.tsv) 登記說明文字。保留格式參數，更新說明後也要重新建置工具總覽。資料庫值、檔名、通訊協定等請使用固定識別值。

