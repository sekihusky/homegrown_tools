# 硬體規格偵測

## 功能

- **CPU**｜型號、核心數、邏輯處理器數、SMBIOS 回報時脈與插槽。
- **記憶體**｜已安裝總容量，以及各記憶體裝置的位置、容量、類型、設定速度、廠牌與料號。
- **顯示卡**｜列出顯示卡型號、專用顯示記憶體，以及顯示卡可使用的共用系統記憶體上限。
- **主機板與 BIOS**｜廠牌、主機板型號及版本、BIOS 版本。
- **實體磁碟**｜型號、容量、媒體類型、介面及韌體版本。Windows 只提供基本磁碟資料時，畫面會標示讀取範圍。

## 使用方式

1. 從工具總覽開啟「硬體規格偵測」，或雙擊 `release/HardwareSpecs.exe`。
2. 開啟後自動偵測。更換硬體後可按「重新偵測」，也可以按「複製規格」複製成純文字。
3. 欄位顯示「未提供」時，代表韌體、驅動程式或 Windows 未回報該項資料。

工具使用 Windows 的本機唯讀資料，報告不包含硬體序號。

## 系統需求

- Windows 10／11，使用內建 WMI、DXGI 及 .NET Framework。
- 一般使用不需系統管理員權限，也不需網路。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-hardware-specs.ps1
```

成品位於 `release/HardwareSpecs.exe`。
