# Homegrown Tools

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en-US.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

Windows 10・11 用のポータブルツール集です。[ツール一覧](release/ToolLauncher.exe) で Ctrl+F を押して検索するか、以下の一覧から選択します。Esc でホームに戻ります。各ツールのフォルダーは依存ファイルと一緒にコピーしてください。

Windows の表示言語を使用し、未対応の言語では英語になります。一覧上部で言語を選択すると、他のツールは次回の起動時に切り替わります。各カードの「使い方」で説明を表示できます。

一部の機能にはネット接続や管理者権限が必要です。[ビルド手順（繁体字）](README.md)もご覧ください。

## 開発ツール

- [API テスト](release/ApiTester.exe) — 認証と本文を設定して HTTP リクエストを送信し、応答の確認やリクエストの保存が可能
- [フォルダーでコマンド実行](release/FolderCommandLauncher.exe) — フォルダーを選択した後、通常の権限またはシステム管理者権限でコマンド プロンプトを開きます。
- [開発ツールボックス](release/DevToolbox.exe) — エンコード/デコード、ハッシュ、JSON、URL フォーマット
- [ローカル開発診断](release/LocalDevDiagnostics.exe) — ポートの使用状況と PHP、Node.js、Git のバージョンを確認

## ウェブとドメイン

- [SSL 証明書の有効期限](release/SslCertificateChecker.exe) — ローカル証明書を選択して、有効期限、残り日数、証明書チェーンを表示します。
- [HTTP プロトコル確認](release/HttpProtocolChecker/HttpProtocolChecker.exe) — URLを入力してHTTP/1.1、HTTP/2、HTTP/3を計測し、ステータスコードと消費時間を表示します。
- [IP・DNS 検索](release/DomainDnsTool.exe) — ドメインの登録日、DNS、IP の ISP/ASN/推定地域をクエリします
- [DNS 反映状況](release/DnsPropagationChecker.exe) — 主要なパブリック DNS からの A/AAAA 応答を比較して、IP が一貫しているかどうかを確認します。
- [世界各地からの URL 確認](release/GlobalUrlChecker.exe) — 主要都市からの URL 応答時間を測定し、HTTP、接続失敗、タイムアウトを表示します。
- [ウェブ技術分析](release/WebsiteTechnologyAnalyzer.exe) — CMS、フレームワーク、サーバー、CDN を識別し、公開情報とバックエンドの推定を区別
- [URL リダイレクトと所要時間](release/WebsiteRedirectCheck.exe) — 各ホップの HTTP ステータス、Location、所要時間を確認
- [メールドメイン DNS チェック](release/MailDomainDnsCheck.exe) — MX、SPF、DMARC とセレクタ指定による DKIM の照会
- [サイト一覧チェック](release/WebsiteListMonitor.exe) — URL 一覧を保存し、最大 30 件の応答、所要時間、証明書の期限を確認
- [サイト公開チェック](release/WebsiteLaunchCheck.exe) — robots.txt、sitemap.xml、canonical、noindex を確認

## ネットワーク管理

- [ネットワーク修復](release/NetworkHelper.exe) — DNS キャッシュのクリア、DHCP IP、ネットワーク設定、DNS/Ping テストの更新
- [ネットワーク経路診断](release/PathDiagnostics.exe) — tracert と pathping で経路・遅延・パケット損失を確認
- [ポート接続テスト](release/PortChecker.exe) — Telnet に依存せずに TCP ポート、SSL/TLS ハンドシェイク、証明書ステータスをテストします。
- [Hosts ファイル編集](release/HostsFileEditor.exe) — Windows ホスト ルールの検索、編集、非アクティブ化、バックアップ
- [LAN 機器スキャン](release/LanDeviceScanner.exe) — 同じ C クラス ネットワーク セグメント内で使用されている IP、名前、タイプ、および MAC を検索します

## システム保守

- [ディスクのクリーンアップ](release/DiskCleanupHelper.exe) — 古い一時ファイルとクラッシュ レポートをプレビューして確認し、ごみ箱に移動します
- [ディスクの状態確認](release/DiskHealthChecker.exe) — 過去 7 日間のブートディスク、SSD/HDD の信頼性データ、ストレージ イベントを表示します。
- [ハードウェア仕様](release/HardwareSpecs.exe) — CPU、メモリ、グラフィックス カード、マザーボード、BIOS、物理ディスクの仕様をリストします。
- [SSH 接続管理](release/SshManager.exe) — SSH サイトを管理し、パスワードまたは秘密キーで接続し、複数の端末を並べて表示できるようにサポートします。
- [IIS チェック](release/Check-IIS.exe) — ローカルの IIS 設定、関連する可能性のあるソフトウェア、およびアクティビティの手がかりを確認します。
- [.NET Framework チェッカー](tools/check-dotnet-framework/Check-DotNetFramework.cmd) — インストール済みのバージョンとアプリが宣言するランタイムを確認

## メディアツール

- [ウェブ画像圧縮](release/ImageCompressor/ImageCompressor.exe) — JPG・PNG・WebP の寸法を保って一括圧縮し、原本を自動保存
- [動画圧縮](release/VideoCompressor/VideoCompressor.exe) — 画質を確認しながら MP4 動画を圧縮
- [動画の一括圧縮](release/FolderVideoCompressor/FolderVideoCompressor.exe) — フォルダー内のビデオをバッチ圧縮し、元のファイルを保持します
- [動画の切り出し](release/VideoTrimmer/VideoTrimmer.exe) — MP4 の指定された開始時間セグメントと終了時間セグメントを保持します
- [形式変換](release/MediaFormatConverter.exe) — 動画、音声、画像の形式を変換

## 個人用ツール

- [タスク管理](release/PersonalTodo.exe) — To Do アイテムをローカルで追加、整理、追跡する
- [パスワード生成](release/PasswordGenerator.exe) — 長さと文字の種類を設定してランダムなパスワードを生成します
- [ファイル名の一括変更](release/BatchRenamer.exe) — テキスト置換、サフィックス、シリアル番号をプレビューし、ファイル名の競合をチェックします
- [単位換算](release/UnitConverter.exe) — 長さ、重さ、温度、面積、容量、速度、データサイズを変換
- [通貨換算](release/CurrencyConverter.exe) — 毎日の参考為替レートを確認し、新台湾ドル、米ドル、日本円などの通貨を変換します。
