# 網站技術分析

從工具總覽選擇「網站與網域」→「網站技術分析」。輸入網址後按「分析網站」或 Enter。未填協定時使用 HTTPS。

工具會讀取最終頁面的 HTTP 回應標頭與最多 512 KiB 的 HTML，列出可辨識的 CMS、前端框架、執行環境、電商平台、伺服器、CDN 和分析服務。表格會標示「直接線索」或「推測」，並列出判斷依據。

例如偵測到 WordPress 時，工具會推測 PHP 與 MySQL／MariaDB。若 HTTP 標頭已直接揭露 PHP，PHP 只會列在「直接線索」。公開回應通常無法區分網站使用 MySQL 還是 MariaDB。

分析使用公開回應，不執行頁面 JavaScript，也不下載頁面引用的第三方資源。伺服器可能隱藏標頭，且同一網站的不同頁面可能使用不同技術。

在專案根目錄執行 `.\build-website-technology-analyzer.ps1` 可重建。
