# 密碼產生器

## 功能

設定長度與字元種類，產生隨機密碼。

## 使用方式

從工具總覽的「個人應用」或直接執行 `release/PasswordGenerator.exe` 開啟。

選擇 4 至 256 字元及大寫、小寫、數字或符號。每個勾選的種類至少出現一次。按「重新產生」取得新密碼，按「複製密碼」寫入系統剪貼簿。

## 系統需求

Windows 10／11，使用內建 .NET Framework。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-password-generator.ps1
```
