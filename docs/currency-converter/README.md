# 貨幣換算

## 功能

查詢每日參考匯率，換算新台幣、美元、日圓等貨幣。

## 使用方式

從工具總覽的「個人應用」或直接執行 `release/CurrencyConverter.exe` 開啟。

開啟後自動取得每日匯率，預設美元換新台幣。輸入金額並選擇兩種貨幣，可互換方向、複製結果或更新匯率。時間以電腦本地時區顯示。匯率僅供參考，實際交易金額以金融機構報價為準。更新失敗時，視窗會保留本次已取得的資料及日期。

[Rates By Exchange Rate API](https://www.exchangerate-api.com/)。工具下載以美元為基準的匯率表，在本機計算金額。

## 系統需求

離線、連線逾時或 API 無法提供資料時會彈出警告。恢復連線後按「更新匯率」即可重試。

Windows 10／11，使用內建 .NET Framework。取得匯率需要網路。

## 重新建置

```powershell
powershell -ExecutionPolicy Bypass -File .\build-currency-converter.ps1
```
