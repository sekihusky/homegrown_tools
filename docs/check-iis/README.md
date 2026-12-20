# IIS 檢查工具

在 Windows 10 或 11 上直接開啟 [Check-IIS.exe](../../release/Check-IIS.exe)，並接受 Windows 的系統管理員權限提示。可只複製這個執行檔到其他電腦。檢查腳本已內嵌，執行時使用 Windows 內建的 Windows PowerShell 5.1 和 .NET Framework。

1. 按「開始檢查」。
2. 在「可能相關的軟體」查看名單。每套軟體會獨立顯示一列。
3. 需要查明關聯時，切換到「詳細結果」查看對應的站台、部署路徑、工作程序和日誌。

工具預設查看最近 30 天的站台日誌寫入時間。可在視窗上方調整為 1 到 3650 天，再按一次「開始檢查」。

工具會顯示 IIS 安裝狀態、Windows 服務及其相依性、站台與連接埠繫結、應用程式與部署路徑、工作程序和本機日誌寫入時間。執行中的 IIS Express 會另外顯示。「開始檢查」會執行唯讀檢查。

`ProductPathMatch` 表示 IIS 部署路徑與軟體的登錄安裝路徑相同，或位於該安裝路徑下。有些應用程式只有在特定操作時才呼叫本機 IIS。即使掃描未顯示活動，仍應在暫停 `W3SVC` 後實際操作常用軟體，再決定是否移除 IIS。

## 建置

「啟用 IIS」會將已安裝的 World Wide Web Publishing Service（`W3SVC`）設為自動並啟動。「停用 IIS」會在確認後停止服務並停用其啟動，期間 IIS 站台會無法連線。這兩項操作都會保留 Windows IIS 功能與站台設定，並重新執行檢查。

在專案根目錄執行以下指令，產生 `release\Check-IIS.exe`。

```powershell
.\build-check-iis.ps1
```
