影片減肥 · 資料夾版

開啟 FolderVideoCompressor.exe，選取來源資料夾。程式依檔名順序逐支處理這一層的影片，跳過子資料夾與其他副檔名。
支援的來源副檔名：MP4、M4V、MOV、MKV、AVI、WebM、WMV、FLV、MPG、MPEG、TS、MTS、M2TS、3GP、OGV、VOB、ASF、MXF。
預設將 MP4 存在來源下的「壓縮完成」，也可指定其他輸出資料夾。原始影片會保留，輸出遇到同名會加上流水號。
選擇壓縮程度、H.265 或 H.264、處理偏好與硬體加速後，按「開始壓縮」。按「逐支試壓前 10 秒」可先比較每支影片的畫質。
保留原始解析度與音訊。HDR、損壞的影片或無法封裝到 MP4 的音軌會顯示失敗原因，程式會繼續處理下一支。
按「取消」可停止整批工作，已完成的輸出會保留。搬移工具時請整個程式資料夾一起複製。

從 GitHub 下載後，在專案根目錄執行 powershell -ExecutionPolicy Bypass -File .\build-folder-video-compressor.ps1，即可下載 FFmpeg、驗證 SHA256 並建立完整的 release\FolderVideoCompressor 程式資料夾。
