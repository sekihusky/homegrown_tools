# Homegrown Tools

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en-US.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

Windows 10 및 11에서 사용할 수 있는 휴대용 도구 여러입니다. [도구 모음](release/ToolLauncher.exe)에서 Ctrl+F로 검색하거나 아래 표에서 선택하세요. Esc로 홈에 돌아갑니다. 각 도구의 폴더에 필요한 파일을 함께 보관하세요.

Windows 표시 언어를 따르며 지원하지 않는 언어는 영어로 표시합니다. 상단에서 언어를 변경하면 다른 도구는 다음 실행 때 적용됩니다. 카드의 도움말에서 사용법을 확인하세요.

일부 기능은 인터넷 또는 관리자 권한이 필요합니다. [빌드 안내(번체 중국어)](README.md)를 참고하세요.

## 개발 도구

- [API 테스트](release/ApiTester.exe) — HTTP 요청의 인증과 본문 설정, 응답 확인 및 요청 저장
- [폴더에서 명령 실행](release/FolderCommandLauncher.exe) — 폴더를 선택한 후 일반 또는 시스템 관리자 권한으로 명령 프롬프트를 엽니다.
- [개발 도구 상자](release/DevToolbox.exe) — 인코딩/디코딩, 해싱, JSON 및 URL 형식
- [로컬 개발 진단](release/LocalDevDiagnostics.exe) — 포트 사용 현황 및 PHP, Node.js, Git 버전 확인

## 웹 및 도메인

- [SSL 인증서 만료 확인](release/SslCertificateChecker.exe) — 만료 날짜, 남은 일수 및 인증서 체인을 보려면 로컬 인증서를 선택하십시오.
- [HTTP 프로토콜 검사](release/HttpProtocolChecker/HttpProtocolChecker.exe) — URL을 입력하고 HTTP/1.1, HTTP/2, HTTP/3을 측정하고 상태 코드와 시간 소비를 표시합니다.
- [IP 및 DNS 조회](release/DomainDnsTool.exe) — 도메인 등록일, DNS, IP의 ISP/ASN/예상지역 조회
- [DNS 전파 확인](release/DnsPropagationChecker.exe) — 주요 공용 DNS의 A/AAAA 응답을 비교하여 IP가 일치하는지 확인하세요.
- [글로벌 URL 검사](release/GlobalUrlChecker.exe) — 주요 도시의 URL 응답 시간을 측정하여 HTTP, 연결 실패 및 시간 초과를 표시합니다.
- [웹사이트 기술 분석](release/WebsiteTechnologyAnalyzer.exe) — CMS, 프레임워크, 서버, CDN을 식별하고 공개 근거와 백엔드 추정을 구분
- [URL 리디렉션 및 소요 시간](release/WebsiteRedirectCheck.exe) — 각 HTTP 상태 코드, Location 및 소요 시간 확인
- [메일 도메인 DNS 검사](release/MailDomainDnsCheck.exe) — MX, SPF, DMARC 및 선택기를 지정한 DKIM 조회
- [웹사이트 목록 검사](release/WebsiteListMonitor.exe) — URL 목록을 저장하고 최대 30개의 HTTP 상태, 소요 시간, 인증서 만료일 확인
- [웹사이트 출시 검사](release/WebsiteLaunchCheck.exe) — robots.txt, sitemap.xml, canonical 및 noindex 확인

## 네트워크 관리

- [네트워크 복구](release/NetworkHelper.exe) — DNS 캐시 지우기, DHCP IP 업데이트, 네트워크 설정 및 DNS/Ping 테스트
- [네트워크 경로 진단](release/PathDiagnostics.exe) — tracert와 pathping으로 경로, 지연 및 패킷 손실 확인
- [포트 연결 테스트](release/PortChecker.exe) — Telnet에 의존하지 않고 TCP 포트, SSL/TLS 핸드셰이크 및 인증서 상태를 테스트합니다.
- [Hosts 파일 편집기](release/HostsFileEditor.exe) — Windows 호스트 규칙 검색, 편집, 비활성화 및 백업
- [LAN 장치 검색](release/LanDeviceScanner.exe) — 동일한 C 클래스 네트워크 세그먼트 내에서 사용 중인 IP, 이름, 유형 및 MAC 검색

## 시스템 유지 관리

- [디스크 정리](release/DiskCleanupHelper.exe) — 오래된 임시 파일와 충돌 보고서를 미리 보고 확인한 후 휴지통으로 옮깁니다.
- [디스크 상태 검사](release/DiskHealthChecker.exe) — 지난 7일 동안의 부팅 디스크, SSD/HDD 신뢰성 데이터 및 스토리지 이벤트 보기
- [하드웨어 사양](release/HardwareSpecs.exe) — CPU, 메모리, 그래픽 카드, 마더보드, BIOS 및 물리적 디스크 사양 나열
- [SSH 연결 관리](release/SshManager.exe) — SSH 사이트 관리, 비밀번호 또는 개인 키로 연결 및 나란히 보기를 위한 여러 터미널 지원
- [IIS 검사](release/Check-IIS.exe) — 로컬 IIS 설정, 가능한 관련 소프트웨어 및 활동 단서를 확인하세요.
- [.NET Framework 검사](tools/check-dotnet-framework/Check-DotNetFramework.cmd) — 설치된 버전과 앱이 선언한 런타임 확인

## 미디어 도구

- [웹 이미지 압축](release/ImageCompressor/ImageCompressor.exe) — JPG, PNG, WebP를 해상도 변경 없이 일괄 압축하고 원본 자동 백업
- [동영상 압축](release/VideoCompressor/VideoCompressor.exe) — 화질을 미리 확인하고 MP4 동영상 압축
- [동영상 일괄 압축](release/FolderVideoCompressor/FolderVideoCompressor.exe) — 폴더의 비디오를 일괄 압축하고 원본 파일을 유지합니다.
- [동영상 자르기](release/VideoTrimmer/VideoTrimmer.exe) — MP4의 지정된 시작 및 종료 시간 세그먼트를 유지합니다.
- [형식 변환](release/MediaFormatConverter.exe) — 동영상, 오디오, 이미지 형식 변환

## 개인 도구

- [할 일 목록](release/PersonalTodo.exe) — 할 일 항목을 로컬에서 추가, 구성 및 추적합니다.
- [비밀번호 생성기](release/PasswordGenerator.exe) — 임의의 비밀번호를 생성하려면 길이와 문자 유형을 설정하세요.
- [파일 이름 일괄 변경](release/BatchRenamer.exe) — 대체 텍스트, 접미사, 일련 번호를 미리 보고 파일 이름 충돌을 확인하세요.
- [단위 변환](release/UnitConverter.exe) — 길이, 무게, 온도, 면적, 용량, 속도 및 데이터 크기 변환
- [환율 계산기](release/CurrencyConverter.exe) — 일일 기준 환율을 확인하고 신대만 달러, 미국 달러, 일본 엔 등의 통화를 변환하세요.
