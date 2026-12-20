$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$compiler) { throw 'Windows .NET Framework C# compiler was not found.' }
$release = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Force $release | Out-Null
$tools = @{
    WebsiteRedirectCheck = 'http-protocol-checker.ico'
    MailDomainDnsCheck = 'domain-dns-tool.ico'
    WebsiteListMonitor = 'global-url-checker.ico'
    WebsiteLaunchCheck = 'global-url-checker.ico'
}
foreach ($name in $tools.Keys) {
    $output = Join-Path $release "$name.exe"
    $icon = Join-Path $PSScriptRoot ('assets\icons\' + $tools[$name])
    & $compiler /nologo /codepage:65001 /target:winexe /optimize+ /main:WebsiteChecks /reference:System.dll /reference:System.Core.dll `
        /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Net.Http.dll /reference:System.Runtime.Serialization.dll `
        "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" "/win32icon:$icon" "/out:$output" `
        (Join-Path $PSScriptRoot 'WebsiteChecks.cs') (Join-Path $PSScriptRoot 'WebsiteTechnologyAnalyzer.cs') `
        (Join-Path $PSScriptRoot 'DomainDnsTool.cs') (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
    if ($LASTEXITCODE) { throw "Build failed for $name." }
    Write-Host "Build complete: $output"
}
