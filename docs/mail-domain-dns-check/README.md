# 郵件網域 DNS 檢查

輸入郵件地址 @ 後面的網域，例如 `example.com`，再按「開始檢查」。工具查詢網域的 MX、SPF，以及 `_dmarc` 的 DMARC TXT。

若要查詢 DKIM，請另填寄信服務提供的 selector。工具會查詢 `<selector>._domainkey.<網域>` 的 TXT。請使用實際收發郵件的網域，DNS 查詢使用本機設定的解析器。
