#Requires -Version 5.1
[CmdletBinding()]
param([switch]$Report)

$ErrorActionPreference = 'Stop'

function Get-FrameworkStatus {
    $versions = [ordered]@{
        '4.8.1' = 533320
        '4.8'   = 528040
        '4.7.2' = 461808
        '4.7.1' = 461308
        '4.7'   = 460798
        '4.6.2' = 394802
        '4.6.1' = 394254
        '4.6'   = 393295
        '4.5.2' = 379893
        '4.5.1' = 378675
        '4.5'   = 378389
    }
    $view = if ([Environment]::Is64BitOperatingSystem) { 'Registry64' } else { 'Default' }
    $machine = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $view)
    $full = $null
    $legacy = $null
    try {
        $full = $machine.OpenSubKey('SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full')
        $legacy = $machine.OpenSubKey('SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5')
        $version = $null
        $release = $null
        if ($full) {
            $release = $full.GetValue('Release')
            foreach ($entry in $versions.GetEnumerator()) {
                if ($release -ge $entry.Value) {
                    $version = [version]$entry.Key
                    break
                }
            }
            if ($null -eq $release -and $full.GetValue('Install') -eq 1) {
                $version = [version]'4.0'
            }
        }
        $legacyState = '未偵測到'
        if ($legacy -and $legacy.GetValue('Install') -eq 1) {
            $legacyState = '已安裝'
        } else {
            try {
                $feature = Get-CimInstance Win32_OptionalFeature -Filter "Name='NetFx3'"
                switch ($feature.InstallState) {
                    1 { $legacyState = '已啟用' }
                    2 { $legacyState = '已停用' }
                    3 { $legacyState = '未安裝' }
                    4 { $legacyState = '無法確認' }
                }
            } catch {
                $legacyState = '無法確認'
            }
        }
        [pscustomobject]@{
            LegacyState = $legacyState
            Version = $version
            Release = $release
        }
    } finally {
        if ($full) { $full.Dispose() }
        if ($legacy) { $legacy.Dispose() }
        $machine.Dispose()
    }
}

function Get-ApplicationRequirements($path, $status) {
    $configPath = $path + '.config'
    if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
        return '找不到同名 .exe.config，無法從設定檔判定此程式的需求。'
    }

    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = 'Prohibit'
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($configPath, $settings)
    try {
        $config = [System.Xml.XmlDocument]::new()
        $config.XmlResolver = $null
        $config.Load($reader)
    } finally {
        $reader.Dispose()
    }

    $requirements = foreach ($runtime in $config.SelectNodes('/configuration/startup/supportedRuntime')) {
        $sku = $runtime.GetAttribute('sku')
        $clr = $runtime.GetAttribute('version')
        if ($sku -match '^\.NETFramework,\s*Version=v(4(?:\.\d+){1,2})(?:\s*,|$)') {
            $required = [version]$Matches[1]
            $result = if ($status.Version -ge $required) { '符合版本需求' } else { '未偵測到符合版本' }
            ".NET Framework $required — $result"
        } elseif ($clr -eq 'v2.0.50727') {
            "CLR 2.0（.NET Framework 2.0–3.5）— $($status.LegacyState)"
        } elseif ($clr -eq 'v4.0') {
            'CLR 4 — 設定檔未指定 .NET Framework 4.x 的最低小版本。'
        } else {
            "執行階段 $clr — 無法判定版本需求。"
        }
    }
    if ($requirements) { return $requirements -join [Environment]::NewLine }
    '設定檔沒有 supportedRuntime 宣告，無法從設定檔判定此程式的需求。'
}

if ($Report) {
    Get-FrameworkStatus
    return
}

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$form = [Windows.Forms.Form]@{
    Text = '.NET Framework 檢查工具'
    StartPosition = 'CenterScreen'
    ClientSize = [Drawing.Size]::new(720, 360)
    MinimumSize = [Drawing.Size]::new(560, 300)
    Font = [Drawing.Font]::new('Microsoft JhengHei UI', 11)
}
$toolbar = [Windows.Forms.FlowLayoutPanel]@{
    Dock = 'Top'
    AutoSize = $true
    Padding = [Windows.Forms.Padding]::new(12)
}
$refresh = [Windows.Forms.Button]@{ Text = '重新檢查'; AutoSize = $true }
$pick = [Windows.Forms.Button]@{ Text = '選取程式（EXE）'; AutoSize = $true }
$toolbar.Controls.AddRange(@($refresh, $pick))
$output = [Windows.Forms.TextBox]@{
    Dock = 'Fill'
    Multiline = $true
    ReadOnly = $true
    ScrollBars = 'Vertical'
}
$form.Controls.Add($output)
$form.Controls.Add($toolbar)

function Show-FrameworkReport([string]$path) {
    try {
        $status = Get-FrameworkStatus
        $version = if ($status.Version) { $status.Version } else { '未偵測到' }
        $lines = @(
            ".NET Framework 3.5（含 2.0、3.0）　$($status.LegacyState)"
            ".NET Framework 4.x　$version"
        )
        if ($null -ne $status.Release) { $lines += "登錄 Release 值　$($status.Release)" }
        if ($path) {
            $lines += '', $path, (Get-ApplicationRequirements $path $status)
        }
        $output.Lines = $lines
    } catch {
        $output.Text = "檢查未完成：$($_.Exception.Message)"
    }
}

$selection = @{ Path = '' }
$refresh.Add_Click({ Show-FrameworkReport $selection.Path })
$pick.Add_Click({
    $dialog = [Windows.Forms.OpenFileDialog]@{ Filter = 'Windows 程式 (*.exe)|*.exe' }
    try {
        if ($dialog.ShowDialog($form) -eq 'OK') {
            $selection.Path = $dialog.FileName
            Show-FrameworkReport $selection.Path
        }
    } finally {
        $dialog.Dispose()
    }
})
$form.Add_Shown({ Show-FrameworkReport $selection.Path })
try {
    [void]$form.ShowDialog()
} finally {
    $form.Dispose()
}
