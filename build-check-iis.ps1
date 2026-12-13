$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Windows .NET Framework C# compiler was not found.' }

$release = Join-Path $PSScriptRoot 'release'
$script = Join-Path $PSScriptRoot 'tools\check-iis\Check-IIS.ps1'
$manifest = Join-Path $PSScriptRoot 'CheckIIS.manifest'
$source = Join-Path $PSScriptRoot 'CheckIIS.cs'
$window = Join-Path $PSScriptRoot 'CheckIISWindow.cs'
$icon = Join-Path $PSScriptRoot 'assets\icons\check-iis.ico'
$output = Join-Path $release 'Check-IIS.exe'
New-Item -ItemType Directory -Force -Path $release | Out-Null
$compilerArgs = @(
    '/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', '/codepage:65001'
    '/reference:System.dll', '/reference:System.Core.dll'
    '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll'
    "/resource:$script,Check-IIS.ps1"
    "/win32manifest:$manifest"
    "/win32icon:$icon"
    "/out:$output"
    $source
    $window
)
& $compiler @compilerArgs "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host 'Build complete: release/Check-IIS.exe' -ForegroundColor Green
