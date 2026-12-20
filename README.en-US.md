# Homegrown Tools

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en-US.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

Portable tools for Windows 10 and 11. Open [Tool Launcher](release/ToolLauncher.exe) and press Ctrl+F to search, or choose a tool below. Esc returns to the home screen. Keep each tool’s dependencies in its folder.

The interface follows the Windows display language and falls back to English. Choose a language at the top of the launcher. Other tools pick up the change at their next launch. Select Help on a card for localized instructions.

Some features need internet access or administrator privileges. See the [build notes in Traditional Chinese](README.md).

## Development

- [API Tester](release/ApiTester.exe) — Send HTTP requests, configure authentication and save requests
- [Command Prompt Here](release/FolderCommandLauncher.exe) — Open a command prompt in a folder, optionally as administrator
- [Developer Toolbox](release/DevToolbox.exe) — Encode, decode, hash and format JSON or URLs
- [Local Development Diagnostics](release/LocalDevDiagnostics.exe) — Check port usage and PHP, Node.js, and Git versions

## Web & Domains

- [SSL Certificate Expiry](release/SslCertificateChecker.exe) — Inspect a local certificate, its chain and time to expiry
- [HTTP Protocol Check](release/HttpProtocolChecker/HttpProtocolChecker.exe) — Test HTTP/1.1, HTTP/2 and HTTP/3 and compare response times
- [IP & DNS Lookup](release/DomainDnsTool.exe) — Look up domain registration, DNS, ISP, ASN and approximate location
- [DNS Propagation](release/DnsPropagationChecker.exe) — Compare A and AAAA records across public DNS resolvers
- [Global URL Check](release/GlobalUrlChecker.exe) — Check response times, HTTP errors and timeouts from cities worldwide
- [Website Technology Analyzer](release/WebsiteTechnologyAnalyzer.exe) — Identify CMS, frameworks, servers and CDNs, with separate labels for public signals and backend inferences
- [URL Redirects and Timing](release/WebsiteRedirectCheck.exe) — Show each HTTP status, Location, and elapsed time
- [Mail Domain DNS Check](release/MailDomainDnsCheck.exe) — Look up MX, SPF, DMARC, and DKIM by selector
- [Website List Check](release/WebsiteListMonitor.exe) — Save up to 30 URLs per check and review HTTP status, timing and TLS certificate expiry
- [Website Launch Check](release/WebsiteLaunchCheck.exe) — Check robots.txt, sitemap.xml, canonical and noindex

## Networking

- [Network Repair](release/NetworkHelper.exe) — Flush DNS, renew DHCP and check network settings and connectivity
- [Network Path Diagnostics](release/PathDiagnostics.exe) — Trace hops, latency and packet loss with tracert and pathping
- [Port Tester](release/PortChecker.exe) — Test TCP connections, TLS handshakes and certificates
- [Hosts Editor](release/HostsFileEditor.exe) — Search, edit, disable and back up Windows hosts entries
- [LAN Device Scanner](release/LanDeviceScanner.exe) — List IP addresses, names, device types and MAC addresses on a /24 network

## System Maintenance

- [Disk Cleanup](release/DiskCleanupHelper.exe) — Review temporary files and crash reports before moving them to the Recycle Bin
- [Disk Health](release/DiskHealthChecker.exe) — Check disk health, reliability counters and storage events from the last seven days
- [Hardware Specs](release/HardwareSpecs.exe) — View CPU, RAM, graphics, motherboard, BIOS and disk specifications
- [SSH Manager](release/SshManager.exe) — Manage SSH sessions and view terminals side by side
- [IIS Inspector](release/Check-IIS.exe) — Inspect IIS settings, related software and recent activity
- [.NET Framework Checker](tools/check-dotnet-framework/Check-DotNetFramework.cmd) — Check installed versions and application runtime declarations

## Media

- [Web Image Compressor](release/ImageCompressor/ImageCompressor.exe) — Compress JPG, PNG and WebP files in bulk, preserving dimensions and backing up originals
- [Video Compressor](release/VideoCompressor/VideoCompressor.exe) — Preview and compress MP4 videos while preserving quality
- [Batch Video Compressor](release/FolderVideoCompressor/FolderVideoCompressor.exe) — Compress videos in a folder and keep the original files
- [Video Trimmer](release/VideoTrimmer/VideoTrimmer.exe) — Extract a selected time range from an MP4 video
- [Media Format Converter](release/MediaFormatConverter.exe) — Convert video, audio and images

## Personal Tools

- [To-Do List](release/PersonalTodo.exe) — Organize tasks in local lists and track completion
- [Password Generator](release/PasswordGenerator.exe) — Generate random passwords with a choice of length and character sets
- [Batch Rename](release/BatchRenamer.exe) — Preview replacements, prefixes, suffixes and numbering, and check for conflicts
- [Unit Converter](release/UnitConverter.exe) — Convert length, weight, temperature, area, volume, speed and data units
- [Currency Converter](release/CurrencyConverter.exe) — Convert currencies using daily reference rates
