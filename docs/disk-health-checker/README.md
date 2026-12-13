# 硬碟健康檢查

## 功能

- 查看 Windows 可辨識的磁碟，並標示 Windows 所在磁碟和含開機檔案的磁碟。
- 查看 Windows 回報的健康與運作狀態，以及裝置提供的溫度、磨耗、通電時間、無法更正的讀寫錯誤。磨耗是已用比例，100% 代表已達預估磨耗上限。
- 查看最近 7 天符合篩選條件的 Windows 系統儲存事件，最多顯示最新 40 筆，包含壞區塊、I/O 重試、控制器重設和檔案系統錯誤。
- 支援複製完整報告。工具執行唯讀查詢。

## 使用方式

1. 開啟 `release/DiskHealthChecker.exe`，程式會自動檢查。
2. 在「磁碟狀態」找到 Windows 所在磁碟。出現「注意」或反覆出現開機異常時，先把重要檔案備份到另一個裝置。
3. 在「儲存事件」比對問題發生的時間與事件原始訊息中的裝置。事件可能來自其他硬碟、控制器或檔案系統。
4. 遇到存取拒絕時，可點「以系統管理員身分開啟」重試。部分 SSD、USB 外接盒與 RAID 控制器不會提供完整的計數器。欄位顯示「未提供」時，該項目仍待確認；若需要完整的裝置診斷，可使用硬碟原廠工具。

Windows 回報 Healthy 只代表當下可取得的狀態。反覆開機異常仍值得排查，尤其是事件有記錄磁碟 I/O 重試或重設時。

## 系統需求

- Windows 10／11，使用內建 Windows PowerShell、Storage 模組及 .NET Framework。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-disk-health-checker.ps1
```

成品位於 `release/DiskHealthChecker.exe`。

## 參考資料

- [Microsoft Learn 的儲存可靠性計數器欄位定義](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-storagereliabilitycounter)
- [Microsoft Learn 的磁碟與檔案系統事件排查說明](https://learn.microsoft.com/en-us/troubleshoot/windows-server/backup-and-storage/troubleshoot-data-corruption-and-disk-errors)
