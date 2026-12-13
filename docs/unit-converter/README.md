# 單位換算

## 功能

換算長度、重量、溫度、面積、容量、速度與資料大小。

## 使用方式

從工具總覽的「個人應用」或直接執行 `release/UnitConverter.exe` 開啟。

先選類別，再輸入數值並選擇來源、目標單位。按「互換」切換方向，按「複製結果」複製數字。資料大小採 KB 等於 1000 B、KiB 等於 1024 B。

## 系統需求

Windows 10／11，使用內建 .NET Framework。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-unit-converter.ps1
```
