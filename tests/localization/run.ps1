$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$cultures = 'zh-TW', 'zh-CN', 'en-US', 'ja-JP', 'ko-KR'
$release = Join-Path $root 'release'
$catalog = Get-Content (Join-Path $root 'README.md') -Encoding UTF8
$entries = foreach ($row in $catalog) {
    if ($row -match '^\| ([^|]+) \| ([^|]+) \| .*?\]\(release/([^)]+\.exe)\)') {
        [pscustomobject]@{ Name = $Matches[1]; Description = $Matches[2]; File = $Matches[3] }
    }
}
if ($entries.Count -lt 27) { throw 'Incomplete tool catalog' }

foreach ($file in 'Messages.tsv', 'Help.tsv') {
    $lines = Get-Content (Join-Path $root "Localization\$file") -Encoding UTF8
    if ($lines[0] -ne ($cultures -join [char]9)) { throw "Invalid header in $file" }
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($line in $lines | Select-Object -Skip 1) {
        $fields = $line.Split([char]9)
        if ($fields.Count -ne 5 -or $fields -contains '' -or !$seen.Add($fields[0])) {
            throw "Invalid or duplicate translation in $file for $($fields[0])"
        }
        foreach ($literal in '_圖片壓縮備份', '處理報告.csv', '「壓縮完成」') {
            if ($fields[0].Contains($literal)) {
                $name = $literal.Trim([char[]]'「」')
                foreach ($field in $fields) {
                    if (!$field.Contains($name)) { throw "Missing literal file or directory name $name in $file" }
                }
            }
        }
        $tokens = foreach ($value in $fields) {
            ([regex]::Matches($value, '\{\d+[^}]*\}').Value | Sort-Object) -join ','
        }
        if (($tokens | Select-Object -Unique | Measure-Object).Count -ne 1) {
            throw "Inconsistent format placeholders in $file for $($fields[0])"
        }
    }
}

$flags = [Reflection.BindingFlags]'Static, NonPublic'
foreach ($entry in $entries) {
    $assembly = [Reflection.Assembly]::LoadFile((Join-Path $release $entry.File))
    $manager = $assembly.GetType('L10n', $true)
    if ($assembly.GetManifestResourceNames() -notcontains 'Messages.tsv') { throw $entry.File }
    $translate = $manager.GetMethod('T', $flags)
    foreach ($locale in $cultures) {
        $manager.GetMethod('Use', $flags).Invoke($null, @($locale))
        if ($assembly.GetName().Name -eq 'DiskHealthChecker') {
            $format = $assembly.GetType('DiskHealthChecker.StorageQuery', $true).GetMethod('TranslateReport', $flags)
            $details = '  磁碟'
            $eventText = $format.Invoke($null, @("最近 7 天找到 3 筆符合條件的儲存事件。`r`n$details", 'Events'))
            if (!$eventText.EndsWith($details) -or !$eventText.Contains('3')) { throw $eventText }
            $model = $format.Invoke($null, @('磁碟 0  溫度：', 'Disks'))
            if (!$model.EndsWith('0  溫度：')) { throw $model }
            if ($locale -eq 'en-US' -and !$eventText.StartsWith('Matching storage events')) { throw $eventText }
        }
        foreach ($value in $entry.Name, $entry.Description) {
            $actual = $translate.Invoke($null, @($value))
            if ($locale -eq 'en-US' -and $actual -match '\p{IsCJKUnifiedIdeographs}') { throw $value }
            if ($locale -eq 'zh-TW' -and $actual -cne $value) { throw $value }
        }
    }
}
$examples = @{ 'zh-HK'='zh-TW'; 'zh-MO'='zh-TW'; 'zh-SG'='zh-CN'; 'zh-CN'='zh-CN';
    'ja-JP'='ja-JP'; 'ko-KR'='ko-KR'; 'fr-FR'='en-US'; 'en-GB'='en-US' }
foreach ($item in $examples.GetEnumerator()) {
    $actual = $manager.GetMethod('Resolve', $flags).Invoke($null, @([Globalization.CultureInfo]::GetCultureInfo($item.Key)))
    if ($actual -ne $item.Value) { throw "Unexpected language for $($item.Key)" }
}
Write-Host "PASS $($entries.Count) applications, five languages, fallback and format placeholders"
