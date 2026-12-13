$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Windows .NET Framework C# compiler was not found.' }

$release = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Force -Path $release | Out-Null
$output = Join-Path $release 'ToolLauncher.exe'
$docs = Join-Path $PSScriptRoot 'docs'
$helpResources = Get-ChildItem -LiteralPath $docs -Recurse -File -Filter README.md | ForEach-Object {
    $resource = 'docs/' + $_.FullName.Substring($docs.Length + 1).Replace('\', '/')
    "/resource:$($_.FullName),$resource"
}
& $compiler /nologo "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" "/resource:$(Join-Path $PSScriptRoot 'Localization\Help.tsv'),Help.tsv" /target:winexe /optimize+ /codepage:65001 /utf8output `
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    "/win32icon:$(Join-Path $PSScriptRoot 'assets\icons\tool-launcher.ico')" `
    "/resource:$(Join-Path $PSScriptRoot 'README.md'),ToolCatalog.md" `
    "/out:$output" (Join-Path $PSScriptRoot 'ToolLauncher.cs') @helpResources (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code: $LASTEXITCODE" }
Write-Host "Build complete: $output"
