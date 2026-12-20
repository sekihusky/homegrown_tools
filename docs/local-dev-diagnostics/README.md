# 本機開發診斷

從工具總覽選擇「開發工具」→「本機開發診斷」，或直接執行 [LocalDevDiagnostics.exe](../../release/LocalDevDiagnostics.exe)。

- 「連接埠占用」預設顯示常用連接埠上正在監聽的 TCP 與已綁定的 UDP，並列出本機位址、PID 和程式名稱。勾選「顯示所有連接埠」查看完整清單。
- 「開發環境版本」依診斷程式繼承的 PATH 尋找 PHP、Node.js、Git，並顯示找到的執行檔路徑與版本。如果要檢查某個終端機的 PATH，請從該終端機直接執行工具。
- 改動連接埠或安裝工具後，可按「重新整理」。如果在工具啟動後才修改外部終端機的 PATH，請從該終端機重新開啟工具。

## 建置

在專案根目錄執行 `.\build-local-dev-diagnostics.ps1`。
