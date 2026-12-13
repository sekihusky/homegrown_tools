# 網路路徑診斷

## 功能

快速追蹤使用 tracert 顯示各跳回應時間。完整診斷使用 pathping 統計累計、節點與前一段鏈路的封包遺失率。

## 使用方式

`release/PathDiagnostics.exe`

輸入主機名稱、IP 或網址，選擇模式和逾時後開始診斷。網址只取主機，優先使用 IPv4。每跳次數只適用於完整診斷。

空白表示無資料。中間節點可能限制 ICMP 回應，請比對目標並重測。可隨時停止、複製摘要與原始輸出，或匯出 CSV。分享前請檢查內部 IP。

## 系統需求

Windows 10／11，需內建 tracert.exe、pathping.exe 及可使用 ICMP 的網路。

## 重新建置

```powershell
.\build-path-diagnostics.ps1
```
