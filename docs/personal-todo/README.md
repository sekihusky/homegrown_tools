# 個人待辦

## 使用方式與系統需求

在 Windows 10 或 11 上雙擊 [PersonalTodo.exe](../../release/PersonalTodo.exe)，即可開啟桌面待辦視窗。只需這一個檔案，可直接複製到其他資料夾使用。

## 功能

- 輸入待辦名稱後按 Enter 即可新增。從自訂清單新增時，待辦會存入該清單。從其他頁面新增的待辦可在「收件匣」找到。
- 選取待辦後點「排進今天」安排當日工作。逾期和今天到期的任務會自動出現在「今天」。即將到期頁面顯示未來七天內到期的待辦。
- 「編輯」可修改名稱、備註、到期日與清單。「已完成」可以搜尋或恢復待辦。
- 側欄提供 SQLite 備份與還原。還原會覆蓋目前資料，並在資料夾保留一份還原前備份。

資料庫位於 `%LOCALAPPDATA%\PersonalTodo\todo.sqlite`，在 Git 專案目錄之外。程式會從同一份資料庫讀取先前版本已儲存的待辦。手動匯出的備份請存到專案之外。

## 重新建置

在 Windows 上執行 [build-personal-todo.ps1](../../build-personal-todo.ps1)。腳本使用 Windows 內建的 .NET Framework C# 編譯器，並將執行檔輸出到 `release`。
