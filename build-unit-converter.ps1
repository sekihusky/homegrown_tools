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
    "/win32icon:$(Join-Path $PSScriptRoot 'assets\icons\unit-converter.ico')" `
    "/out:$(Join-Path $release 'UnitConverter.exe')" `
    (Join-Path $PSScriptRoot 'PersonalToolForm.cs') (Join-Path $PSScriptRoot 'ConversionForm.cs') (Join-Path $PSScriptRoot 'UnitConverter.cs') (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code: $LASTEXITCODE" }
Write-Host 'Build complete: release/UnitConverter.exe'
