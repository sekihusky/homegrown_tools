# Homegrown Tools

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en-US.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

适用于 Windows 10 和 11 的 一套便携工具。打开[工具总览](release/ToolLauncher.exe)，按 Ctrl+F 搜索，或从下表选择工具。按 Esc 返回主页。请保留各工具文件夹中的依赖文件。

默认跟随 Windows 显示语言，不支持的语言使用英文。在工具总览上方切换语言，其他程序在下次启动时生效。点击工具卡片上的“使用说明”查看本地化帮助。

部分功能需要网络或管理员权限。构建步骤见[开发说明](README.md)。

## 开发工具

- [API 测试工具](release/ApiTester.exe) — 编辑 HTTP 请求、身份验证和正文，查看响应并收藏请求
- [文件夹命令提示符](release/FolderCommandLauncher.exe) — 选择文件夹后，以一般或系统管理员权限开启命令提示符
- [开发工具箱](release/DevToolbox.exe) — 编码／解码、哈希、JSON 与 URL 格式化
- [本地开发诊断](release/LocalDevDiagnostics.exe) — 查看端口占用和 PHP、Node.js、Git 版本

## 网站与域名

- [SSL 证书到期检查](release/SslCertificateChecker.exe) — 选择本机证书，查看到期日、剩余天数与证书链
- [HTTP 协议检测](release/HttpProtocolChecker/HttpProtocolChecker.exe) — 输入网址实测 HTTP/1.1、HTTP/2、HTTP/3，显示状态码与耗时
- [域名 IP / DNS 查询](release/DomainDnsTool.exe) — 查询域名注册日期、DNS，以及 IP 的 ISP／ASN／推估地区
- [DNS 更新检查](release/DnsPropagationChecker.exe) — 比较主要公共 DNS 的 A／AAAA 响应，查看 IP 是否一致
- [全球网址响应测试](release/GlobalUrlChecker.exe) — 从主要城市测量网址响应时间，显示 HTTP、连接失败及逾时
- [网站技术分析](release/WebsiteTechnologyAnalyzer.exe) — 识别 CMS、前端框架、服务器和 CDN，分别标示公开线索与后端推测
- [网址重定向与耗时](release/WebsiteRedirectCheck.exe) — 逐跳查看 HTTP 状态码、Location 和耗时
- [邮件域名 DNS 检查](release/MailDomainDnsCheck.exe) — 查询 MX、SPF、DMARC，按 selector 查 DKIM
- [网站列表巡检](release/WebsiteListMonitor.exe) — 保存网址清单，每次最多检查 30 个网址的状态、耗时与证书到期时间
- [网站上线检查](release/WebsiteLaunchCheck.exe) — 检查 robots.txt、sitemap.xml、canonical 和 noindex

## 网络管理

- [网络修复助手](release/NetworkHelper.exe) — 清除 DNS 缓存、更新 DHCP IP、网络设置及 DNS／Ping 测试
- [网络路径诊断](release/PathDiagnostics.exe) — 使用 tracert 和 pathping 检查路径、延迟和丢包
- [端口连接测试](release/PortChecker.exe) — 不依赖 Telnet，测试 TCP Port、SSL/TLS 握手与证书状态
- [Hosts 文件编辑器](release/HostsFileEditor.exe) — 搜索、编辑、停用及备份 Windows hosts 规则
- [局域网设备扫描](release/LanDeviceScanner.exe) — 搜索同一 C Class 网段内使用中的 IP、名称、类型与 MAC

## 系统维护

- [C 盘清理助手](release/DiskCleanupHelper.exe) — 预览旧临时文件与崩溃报告，勾选后移到回收站
- [硬盘健康检查](release/DiskHealthChecker.exe) — 查看开机磁盘、SSD／HDD 可靠性数据及最近 7 天的存储事件
- [硬件规格检测](release/HardwareSpecs.exe) — 列出 CPU、内存、显卡、主板、BIOS 与物理磁盘规格
- [SSH 站点管理](release/SshManager.exe) — 管理 SSH 站点，以密码或私钥连接并支持多台终端并排检视
- [IIS 检查工具](release/Check-IIS.exe) — 检查本机 IIS 的设置、可能相关的软件与活动线索
- [.NET Framework 检查工具](tools/check-dotnet-framework/Check-DotNetFramework.cmd) — 查看已安装版本和应用声明的运行环境

## 多媒体工具

- [网站图片压缩](release/ImageCompressor/ImageCompressor.exe) — 选择文件夹批次压缩 JPG、PNG、WebP，保留尺寸并自动备份
- [视频压缩](release/VideoCompressor/VideoCompressor.exe) — 压缩 MP4，支持试压缩预览画质
- [视频批量压缩](release/FolderVideoCompressor/FolderVideoCompressor.exe) — 批次压缩文件夹内的视频并保留原始档
- [视频剪辑](release/VideoTrimmer/VideoTrimmer.exe) — 保留 MP4 指定的起讫时间片段
- [格式转换](release/MediaFormatConverter.exe) — 转换视频、音频和图片格式

## 个人应用

- [个人待办](release/PersonalTodo.exe) — 在本机新增、整理及追踪待办事项
- [密码生成器](release/PasswordGenerator.exe) — 设置长度与字元种类，产生随机密码
- [文件批量重命名](release/BatchRenamer.exe) — 预览文字取代、前后缀与流水号，检查文件名冲突
- [单位换算](release/UnitConverter.exe) — 换算长度、重量、温度、面积、容量、速度与数据大小
- [货币换算](release/CurrencyConverter.exe) — 查询每日参考汇率，换算新台币、美元、日圆等货币
