$ErrorActionPreference = 'Stop'
$release = Join-Path $PSScriptRoot 'release'
$ffmpeg = Join-Path $release 'VideoCompressor\ffmpeg.exe'
if (!(Test-Path -LiteralPath $ffmpeg -PathType Leaf)) {
    & (Join-Path $PSScriptRoot 'build-video-compressor.ps1')
}
if (!(Test-Path -LiteralPath $ffmpeg -PathType Leaf)) { throw 'FFmpeg dependency is missing.' }
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$compiler) { throw 'Windows .NET Framework C# compiler was not found.' }
$output = Join-Path $release 'MediaFormatConverter.exe'
& $compiler /nologo /codepage:65001 /target:winexe /optimize+ /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" `
    "/win32icon:$(Join-Path $PSScriptRoot 'assets\icons\video-compressor.ico')" `
    "/out:$output" (Join-Path $PSScriptRoot 'MediaFormatConverter.cs') (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
Write-Host "Build complete: $output"
