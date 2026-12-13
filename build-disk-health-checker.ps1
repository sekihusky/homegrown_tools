$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Windows .NET Framework C# compiler was not found.' }

$release = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Force -Path $release | Out-Null
& $compiler /nologo "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" /target:winexe /optimize+ /platform:anycpu /codepage:65001 /utf8output `
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    "/win32icon:$(Join-Path $PSScriptRoot 'assets\icons\disk-health-checker.ico')" `
    "/resource:$(Join-Path $PSScriptRoot 'tools\disk-health-checker\Get-DiskHealth.ps1'),Get-DiskHealth.ps1" `
    "/out:$(Join-Path $release 'DiskHealthChecker.exe')" (Join-Path $PSScriptRoot 'DiskHealthChecker.cs') (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code: $LASTEXITCODE" }
Write-Host 'Build complete: release/DiskHealthChecker.exe'
