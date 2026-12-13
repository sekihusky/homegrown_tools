# 檔案批次改名

## 功能

預覽文字取代、前後綴與流水號，檢查檔名衝突。

## 使用方式

從工具總覽的「個人應用」或直接執行 `release/BatchRenamer.exe` 開啟。

按「加入檔案」多選，依清單順序設定取代、前後綴及流水號。流水號至少三位，放在副檔名前。文字取代區分大小寫，保留最後一段副檔名。目標名稱已占用、重複或無效時會停用執行按鈕。核對預覽後按「執行改名」並確認。中途失敗時會嘗試依反向順序復原並列出無法復原的檔案。

## 系統需求

Windows 10／11，使用內建 .NET Framework。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-batch-renamer.ps1
```
