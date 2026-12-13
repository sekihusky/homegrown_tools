param(
    [Parameter(Mandatory)]
    [ValidateSet('Disks', 'Events')]
    [string]$Section
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$WarningPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)

function Format-Value($Value, [string]$Suffix = '') {
    if ($null -eq $Value -or [string]::IsNullOrWhiteSpace([string]$Value)) { return '未提供' }
    return "$Value$Suffix"
}

function Find-PhysicalDisk($Disk, $Disks, $PhysicalDisks) {
    # Disk.Number and PhysicalDisk.DeviceId belong to different providers.
    foreach ($property in 'UniqueId', 'SerialNumber') {
        $id = ([string]$Disk.$property).Trim()
        if ($id -and $id -notmatch '^0+$') {
            $sameDisk = @($Disks | Where-Object { ([string]$_.$property).Trim() -eq $id })
            $matches = @($PhysicalDisks | Where-Object { ([string]$_.$property).Trim() -eq $id })
            if ($sameDisk.Count -eq 1 -and $matches.Count -eq 1) { return $matches[0] }
        }
    }
}

function Read-Counters($Disk, $PhysicalDisk, [bool]$PhysicalOnly) {
    $counter = $null
    $reason = $null
    if (-not $PhysicalOnly) {
        try { $counter = Get-StorageReliabilityCounter -Disk $Disk -ErrorAction Stop }
        catch { $reason = $_.Exception.Message }
    }
    if ($PhysicalDisk -and $null -eq $counter) {
        try { $counter = Get-StorageReliabilityCounter -PhysicalDisk $PhysicalDisk -ErrorAction Stop }
        catch { $reason = $_.Exception.Message }
    }
    [pscustomobject]@{ Data = $counter; Error = $reason }
}

function Write-Disk($Disk, $PhysicalDisk, [bool]$PhysicalOnly) {
    $counterResult = Read-Counters $Disk $PhysicalDisk $PhysicalOnly
    $data = $counterResult.Data
    $health = [string]$Disk.HealthStatus
    $physicalHealth = [string]$PhysicalDisk.HealthStatus
    $operation = @($Disk.OperationalStatus | Where-Object { $_ })
    $operation += @($PhysicalDisk.OperationalStatus | Where-Object { $_ })
    $alerts = @()
    if (@($health, $physicalHealth) -match '^(Warning|Unhealthy)$') {
        $alerts += 'Windows 回報警告或不健康'
    }
    if ($operation -match '^(Predictive Failure|Degraded|Stressed|Error|Non-Recoverable Error|Lost Communication|IO Error|Transient Error|No Contact)$') {
        $alerts += 'Windows 回報異常運作狀態'
    }
    if ($null -ne $data.Wear -and $data.Wear -ge 100) { $alerts += '已達預估磨耗上限' }
    if ($data.ReadErrorsUncorrected -gt 0 -or $data.WriteErrorsUncorrected -gt 0) {
        $alerts += '曾記錄無法更正的讀寫錯誤'
    }

    if ($PhysicalOnly) {
        "實體磁碟 $($Disk.DeviceId)  $($Disk.FriendlyName)"
    } else {
        $roles = @()
        if ($Disk.IsBoot) { $roles += 'Windows 所在磁碟' }
        if ($Disk.IsSystem) { $roles += '含開機檔案' }
        $role = if ($roles.Count) { '  [' + ($roles -join '、') + ']' }
        "磁碟 $($Disk.Number)  $($Disk.FriendlyName)$role"
    }
    if ($alerts.Count) {
        '  注意：' + ($alerts -join '、') + '。請優先備份重要檔案。'
    } elseif ($health -eq 'Healthy') {
        '  Windows 回報健康，判讀仍取決於下列可讀資料。'
    } else {
        '  健康狀態待確認。'
    }
    $size = if ($null -ne $Disk.Size) { '{0:N1}' -f ($Disk.Size / 1GB) }
    $media = if ($PhysicalDisk.MediaType -ne 'Unspecified') { $PhysicalDisk.MediaType }
    "  介面：$(Format-Value $Disk.BusType)    媒體：$(Format-Value $media)    容量：$(Format-Value $size ' GiB')"
    "  Windows 狀態：$(Format-Value $health) / $(Format-Value ($Disk.OperationalStatus -join ', '))"
    if (-not $PhysicalOnly -and $PhysicalDisk) {
        "  實體磁碟狀態：$(Format-Value $physicalHealth) / $(Format-Value ($PhysicalDisk.OperationalStatus -join ', '))"
    }
    if ($counterResult.Error -and $null -eq $data) {
        "  可靠性計數器讀取失敗：$($counterResult.Error)"
    }
    "  溫度：$(Format-Value $data.Temperature ' °C')    磨耗：$(Format-Value $data.Wear ' %（已使用）')    通電時間：$(Format-Value $data.PowerOnHours ' 小時')"
    "  無法更正的錯誤    讀取：$(Format-Value $data.ReadErrorsUncorrected)    寫入：$(Format-Value $data.WriteErrorsUncorrected)"
    ''
}

function Write-Disks {
    $disks = @()
    $physicalDisks = @()
    try { $disks = @(Get-Disk -ErrorAction Stop | Sort-Object Number) }
    catch { "Windows 磁碟清單無法讀取：$($_.Exception.Message)" }
    try { $physicalDisks = @(Get-PhysicalDisk -ErrorAction Stop) }
    catch { "實體磁碟清單無法讀取：$($_.Exception.Message)" }

    if ($disks.Count) {
        foreach ($disk in $disks) {
            $physical = Find-PhysicalDisk $disk $disks $physicalDisks
            Write-Disk $disk $physical $false
        }
    } elseif ($physicalDisks.Count) {
        '目前僅能讀取實體磁碟清單，無法標示 Windows 所在磁碟。'
        ''
        foreach ($physical in $physicalDisks) { Write-Disk $physical $physical $true }
    } else {
        '未取得磁碟資料。若遇到存取拒絕，可用系統管理員身分重新檢查。'
    }
}

function Write-Events {
    $eventNames = @{
        7 = '壞區塊'; 11 = '控制器錯誤'; 51 = '磁碟 I/O 錯誤'
        55 = '檔案系統損毀'; 98 = '磁碟區健康檢查'; 129 = '儲存裝置重設'
        153 = '磁碟 I/O 重試'; 157 = '磁碟意外移除'
    }
    $filter = @{
        LogName = 'System'
        StartTime = (Get-Date).AddDays(-7)
        Id = [int[]]$eventNames.Keys
    }
    $providers = '^(disk|ntfs|Microsoft-Windows-Ntfs|stornvme|storahci|storport|Microsoft-Windows-StorPort|iaStor.*|spaceport|UASPStor)$'
    try {
        # Filter providers after querying so an uninstalled driver never invalidates the query.
        $events = @(Get-WinEvent -FilterHashtable $filter -ErrorAction Stop | ForEach-Object {
            if ($_.ProviderName -match $providers) { $_ } else { $_.Dispose() }
        } | Select-Object -First 41)
    } catch {
        if ($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound,*') {
            "無法讀取系統事件記錄：$($_.Exception.Message)"
            return
        }
    }
    if (-not $events) {
        '最近 7 天未找到符合篩選條件的儲存事件。'
        return
    }

    if ($events.Count -gt 40) {
        '找到超過 40 筆儲存事件，顯示最新 40 筆。'
    } else {
        "最近 7 天找到 $($events.Count) 筆符合條件的儲存事件。"
    }
    '事件可能來自其他磁碟、控制器或檔案系統。請比對發生時間及原始訊息中的裝置。'
    ''
    foreach ($event in ($events | Select-Object -First 40)) {
        try {
            $eventId = $event.Id
            $level = Format-Value $event.LevelDisplayName
            '{0:yyyy-MM-dd HH:mm:ss}  {1}  ID {2}  {3}（{4}）' -f $event.TimeCreated, $event.ProviderName, $eventId, $eventNames[$eventId], $level
            try { $message = ([string]$event.Message -replace '\s+', ' ').Trim() }
            catch { $message = '' }
            '  ' + (Format-Value $message)
            ''
        } finally {
            $event.Dispose()
        }
    }
    if ($events.Count -gt 40) { $events[40].Dispose() }
}

switch ($Section) {
    'Disks' { Write-Disks }
    'Events' { Write-Events }
}
