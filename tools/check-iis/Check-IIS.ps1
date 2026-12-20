#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateRange(1, 3650)]
    [int]$RecentDays = 30,
    [switch]$DesktopReport
)

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

$iisAssembly = Join-Path $env:windir 'System32\inetsrv\Microsoft.Web.Administration.dll'
$webService = Get-Service -Name W3SVC -ErrorAction SilentlyContinue
$activationService = Get-Service -Name WAS -ErrorAction SilentlyContinue
$iisExpress = Get-Process -Name iisexpress -ErrorAction SilentlyContinue
if ($iisExpress) {
    Write-Host 'IIS Express is running separately from IIS Web Server'
    $iisExpress | Select-Object ProcessName, Id | Format-Table -AutoSize
}
$installState = $null
try {
    $feature = Get-CimInstance -ClassName Win32_OptionalFeature -Filter "Name='IIS-WebServer'" -ErrorAction Stop
    $installState = $feature.InstallState
} catch {
    Write-Warning 'Unable to read Windows optional feature status.'
}
if (-not $webService -and $installState -notin 1, 2, 3 -and $isAdmin) {
    try {
        $featureState = (Get-WindowsOptionalFeature -Online -FeatureName IIS-WebServer -ErrorAction Stop).State
        switch ($featureState) {
            'Enabled' { $installState = 1 }
            'Disabled' { $installState = 2 }
            'DisabledWithPayloadRemoved' { $installState = 3 }
        }
    } catch {
        Write-Warning 'Unable to read IIS feature status through Windows servicing.'
    }
}

if ($webService -or $installState -eq 1) {
    Write-Host 'IIS Web Server: installed'
} elseif ($installState -in 2, 3) {
    Write-Host 'IIS Web Server: not installed (Windows feature disabled or absent)'
    return
} else {
    Write-Host 'IIS Web Server: installation could not be confirmed'
    if (-not $isAdmin) {
        Write-Warning 'Run PowerShell as Administrator to check again.'
    }
    return
}

@($webService, $activationService) | Where-Object { $_ } |
    Select-Object Name, Status | Format-Table -AutoSize
if ($webService) {
    if ($DesktopReport) {
        Write-Host ('CHECK_IIS_WEB_SERVICE ' + $webService.Status)
    }
    $dependents = @($webService.DependentServices)
    if ($dependents.Count -gt 0) {
        Write-Host 'Windows services that depend on W3SVC'
        $dependents | Select-Object Name, DisplayName, Status | Format-Table -AutoSize
    }
}

if (-not $isAdmin) {
    Write-Warning 'Run PowerShell as Administrator to list IIS sites, applications and worker processes.'
    return
}
if (-not [Environment]::Is64BitProcess -and [Environment]::Is64BitOperatingSystem) {
    Write-Warning 'Open a 64-bit PowerShell window and run the script again to inspect IIS.'
    return
}
if (-not (Test-Path -LiteralPath $iisAssembly -PathType Leaf)) {
    Write-Warning 'The IIS management library is missing. Site and application details are unavailable.'
    return
}

$uninstallKeys = @(
    'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'
    'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'
)
$installedProducts = @(Get-ItemProperty -Path $uninstallKeys -ErrorAction SilentlyContinue |
    Where-Object { $_.DisplayName -and $_.InstallLocation } |
    ForEach-Object {
        $location = [Environment]::ExpandEnvironmentVariables($_.InstallLocation.Trim().Trim('"'))
        $location = $location.Replace('/', '\').TrimEnd('\')
        if ($location -match '^[A-Za-z]:\\.+') {
            [pscustomobject]@{ Name = $_.DisplayName; Location = $location }
        }
    })

$server = $null
try {
    Add-Type -LiteralPath $iisAssembly -ErrorAction Stop
    $server = [Microsoft.Web.Administration.ServerManager]::new()
    $sites = @($server.Sites)
    $loggingMode = $null
    try {
        $loggingMode = $server.GetApplicationHostConfiguration().
            GetSection('system.applicationHost/log').GetAttributeValue('centralLogFileMode')
    } catch {
        Write-Warning 'Unable to determine IIS logging mode.'
    }
    $fixedDrives = @([IO.DriveInfo]::GetDrives() | Where-Object DriveType -eq 'Fixed' |
        ForEach-Object Name)
    $cutoff = [DateTime]::UtcNow.AddDays(-$RecentDays)
    Write-Host 'Configured IIS sites'
    if ($sites.Count -eq 0) {
        Write-Host 'No configured sites.'
    }
    foreach ($site in $sites) {
        try {
            $siteState = $site.State
        } catch {
            $siteState = 'Unavailable'
        }
        $lastLogWrite = $null
        $logStatus = 'Unavailable (site file logging mode could not be confirmed)'
        if ($loggingMode -eq 'Site') {
            $logStatus = 'Site logging disabled'
            if ($site.LogFile.Enabled) {
                $logStatus = 'Unavailable (log directory is not on a local fixed drive)'
                try {
                    $logRoot = [Environment]::ExpandEnvironmentVariables($site.LogFile.Directory)
                    if ([IO.Path]::GetPathRoot($logRoot) -in $fixedDrives) {
                        $logFolder = Join-Path $logRoot ('W3SVC{0}' -f $site.Id)
                        try {
                            $latestLog = Get-ChildItem -LiteralPath $logFolder -Filter '*.log' -File -ErrorAction Stop |
                                Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
                            $logStatus = 'No log files found'
                            if ($latestLog) {
                                $lastLogWrite = $latestLog.LastWriteTime
                                $logStatus = "No log file write in the last $RecentDays days"
                                if ($latestLog.LastWriteTimeUtc -ge $cutoff) {
                                    $logStatus = "Log file written in the last $RecentDays days"
                                }
                            }
                        } catch [System.Management.Automation.ItemNotFoundException] {
                            $logStatus = 'Log directory not found'
                        }
                    }
                } catch {
                    $logStatus = 'Unable to inspect the log directory'
                }
            }
        } elseif ($null -ne $loggingMode) {
            $logStatus = 'Unavailable (IIS uses centralized logging)'
        }
        [pscustomobject]@{
            Site         = $site.Name
            State        = $siteState
            Bindings     = ($site.Bindings | ForEach-Object {
                '{0} {1}' -f $_.Protocol, $_.BindingInformation
            }) -join ', '
            LogEvidence  = $logStatus
            LastLogWrite = $lastLogWrite
        } | Format-List

        foreach ($application in $site.Applications) {
            foreach ($directory in $application.VirtualDirectories) {
                $physicalPath = [Environment]::ExpandEnvironmentVariables($directory.PhysicalPath)
                $comparisonPath = $physicalPath.Replace('/', '\').TrimEnd('\')
                $productMatches = @($installedProducts | Where-Object {
                    $comparisonPath -eq $_.Location -or
                    $comparisonPath.StartsWith(($_.Location + '\'), [StringComparison]::OrdinalIgnoreCase)
                } | Select-Object -ExpandProperty Name -Unique)
                if ($DesktopReport) {
                    foreach ($product in $productMatches) {
                        Write-Host ('CHECK_IIS_PRODUCT ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($product)))
                    }
                }
                [pscustomobject]@{
                    Application      = $application.Path
                    ApplicationPool  = $application.ApplicationPoolName
                    VirtualDirectory = $directory.Path
                    PhysicalPath     = $physicalPath
                    ProductPathMatch = $productMatches -join ', '
                } | Format-List
            }
        }
    }

    if ($DesktopReport) {
        Write-Host 'CHECK_IIS_SITES_COMPLETE'
    }
    Write-Host 'Current IIS worker processes'
    if ($activationService.Status -eq 'Stopped') {
        Write-Host 'Windows Process Activation Service is stopped.'
        return
    }
    try {
        $workers = @($server.WorkerProcesses)
    } catch {
        Write-Warning 'Unable to read IIS worker process state.'
        return
    }
    if ($workers.Count -eq 0) {
        Write-Host 'No worker processes at the time of the check. Configured applications can start on demand.'
        return
    }

    foreach ($worker in $workers) {
        $children = @()
        $childInfo = 'None observed'
        try {
            $children = @(Get-CimInstance -ClassName Win32_Process -Filter "ParentProcessId=$($worker.ProcessId)" -ErrorAction Stop)
            if ($children.Count -gt 0) {
                $childInfo = ($children | ForEach-Object { '{0} (PID {1})' -f $_.Name, $_.ProcessId }) -join ', '
            }
        } catch {
            $childInfo = 'Unavailable'
        }
        [pscustomobject]@{
            ApplicationPool = $worker.AppPoolName
            WorkerProcess   = 'w3wp.exe (PID {0})' -f $worker.ProcessId
            ChildProcesses  = $childInfo
        } | Format-List
    }
} catch {
    Write-Warning 'Unable to complete the IIS inventory. Check IIS management access and configuration on this machine.'
} finally {
    if ($null -ne $server) {
        $server.Dispose()
    }
}
