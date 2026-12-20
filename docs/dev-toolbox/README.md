# 開發工具箱

## 功能

- Base64、URL、HTML、Hex 編碼與解碼
- MD5、SHA-1、SHA-256、SHA-384、SHA-512 雜湊
- JSON 美化格式化
- URL 元件解碼
- JSON／純文字比對
- 結果一鍵複製

## 使用方式

直接執行 [`release/DevToolbox.exe`](../../release/DevToolbox.exe)，不需要安裝額外 runtime。輸入文字後選擇工具並按下操作按鈕。

在「JSON／文字比對」分頁，將基準貼在左側，將要檢查的內容貼在右側，再選擇模式。JSON 模式忽略縮排與物件欄位順序，文字模式逐行列出調整。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-dev-toolbox.ps1
```

需求：Windows 10／11 及內建 .NET Framework 4.x C# 編譯器。
