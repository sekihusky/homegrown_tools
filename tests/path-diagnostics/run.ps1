param([switch]$Loopback)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$dir = Join-Path $root '.build\path-diagnostics'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$exe = Join-Path $dir 'Tests.exe'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /main:Smoke /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/resource:$root\Localization\Messages.tsv,Messages.tsv" "/out:$exe" "$root\PathDiagnostics.cs" "$root\Localization\LanguageManager.cs" "$PSScriptRoot\Smoke.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
& $exe $dir $Loopback.IsPresent
if ($LASTEXITCODE) { throw 'Route checks failed' }
