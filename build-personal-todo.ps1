param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'release'))
$ErrorActionPreference = 'Stop'
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Windows .NET Framework C# compiler was not found.' }

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$output = Join-Path $OutputDirectory 'PersonalTodo.exe'
& $compiler /nologo "/resource:$(Join-Path $PSScriptRoot 'Localization\Messages.tsv'),Messages.tsv" /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    "/win32icon:$(Join-Path $PSScriptRoot 'assets\icons\personal-todo.ico')" `
    "/out:$output" (Join-Path $PSScriptRoot 'PersonalTodo.cs') (Join-Path $PSScriptRoot 'PersonalTodoStore.cs') (Join-Path $PSScriptRoot 'Localization\LanguageManager.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code: $LASTEXITCODE" }
Write-Host "Build complete: $output"
