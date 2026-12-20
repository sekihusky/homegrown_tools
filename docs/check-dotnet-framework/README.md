# .NET Framework 檢查工具

在 Windows 10 或 11 上雙擊 `Check-DotNetFramework.cmd`。可將整個資料夾複製到其他電腦使用。工具使用 Windows PowerShell 5.1，檢查時只讀取系統資訊和指定程式的設定檔。

- **.NET Framework 3.5** 含 2.0 和 3.0。工具先讀取安裝登錄，再查詢 Windows 的 `NetFx3` 功能狀態。
- **.NET Framework 4.x** 使用登錄的 `Release` 值顯示可判定的最低版本，並提供原始數值。4.0 Full 則以安裝旗標判定。
- **選取程式（EXE）** 會讀取旁邊的 `.exe.config`，比對其中宣告的 `supportedRuntime`。沒有設定檔或版本宣告時，需求會顯示為無法判定。報告只涵蓋設定檔中的執行階段宣告，程式自身的元件與其他相依性需另行確認。

也可在 Windows PowerShell 執行 `./Check-DotNetFramework.ps1 -Report`，取得可供其他腳本使用的系統版本資訊。
