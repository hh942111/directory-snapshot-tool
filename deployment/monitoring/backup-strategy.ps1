# Backup and Recovery Strategy for Directory Snapshot Tool Deployment
# This script implements comprehensive backup and monitoring strategies

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupLocation = "D:\Backups\DirectorySnapshotTool",

    [Parameter(Mandatory=$false)]
    [string]$MonitoringType = "local",  # local, azure, aws, custom

    [Parameter(Mandatory=$false)]
    [int]$RetentionDays = 30,

    [Parameter(Mandatory=$false)]
    [switch]$SetupScheduledTasks = $true,

    [Parameter(Mandatory=$false)]
    [switch]$CreateRecoveryDocumentation = $true
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$DeploymentDir = Join-Path $SolutionDir "deployment"

Write-Host "=== Directory Snapshot Tool Backup & Monitoring Setup ===" -ForegroundColor Green
Write-Host "Backup Location: $BackupLocation"
Write-Host "Monitoring Type: $MonitoringType"
Write-Host "Retention Period: $RetentionDays days"
Write-Host ""

# Create backup directory structure
if (-not (Test-Path $BackupLocation)) {
    New-Item -ItemType Directory -Path $BackupLocation -Force | Out-Null
}

$BackupDirs = @("Source", "Configurations", "Deployments", "Documentation", "Logs")
foreach ($dir in $BackupDirs) {
    $dirPath = Join-Path $BackupLocation $dir
    if (-not (Test-Path $dirPath)) {
        New-Item -ItemType Directory -Path $dirPath -Force | Out-Null
    }
}

# Function to create source code backup script
function New-SourceBackupScript {
    param([string]$OutputPath)

    $backupScript = @'
# Source Code Backup Script for Directory Snapshot Tool
param(
    [Parameter(Mandatory=$false)]
    [string]$BackupRoot = "D:\Backups\DirectorySnapshotTool",

    [Parameter(Mandatory=$false)]
    [switch]$IncludeBinaries = $false,

    [Parameter(Mandatory=$false)]
    [switch]$CompressBackup = $true
)

$ErrorActionPreference = "Stop"

$SolutionDir = Split-Path -Parent $PSScriptRoot
$BackupDate = Get-Date -Format "yyyyMMdd_HHmmss"
$BackupName = "SourceBackup_$BackupDate"
$BackupPath = Join-Path $BackupRoot "Source\$BackupName"

Write-Host "=== Source Code Backup ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Backup Path: $BackupPath"
Write-Host ""

# Create backup directory
if (-not (Test-Path $BackupPath)) {
    New-Item -ItemType Directory -Path $BackupPath -Force | Out-Null
}

# Define what to backup
$IncludePatterns = @(
    "*.cs",
    "*.csproj",
    "*.sln",
    "*.md",
    "*.json",
    "*.xml",
    "*.config",
    "*.ps1",
    "*.bat",
    "*.yml",
    "*.yaml"
)

# Define what to exclude
$ExcludePatterns = @(
    "bin\*",
    "obj\*",
    ".vs\*",
    "packages\*",
    "TestResults\*",
    "*.user",
    "*.suo",
    "*.cache",
    "*.tmp"
)

if (-not $IncludeBinaries) {
    $ExcludePatterns += @("*.exe", "*.dll", "*.pdb")
}

try {
    Write-Host "Backing up source files..." -ForegroundColor Yellow

    # Use robocopy for efficient file copying
    $robocopyArgs = @(
        $SolutionDir
        $BackupPath
        "/E"                    # Copy subdirectories including empty ones
        "/MT:8"                 # Multi-threaded copying
        "/R:3"                  # Retry 3 times on failure
        "/W:5"                  # Wait 5 seconds between retries
        "/LOG:$BackupPath\backup.log"
        "/TEE"                  # Output to console and log file
    )

    # Add exclude patterns
    foreach ($pattern in $ExcludePatterns) {
        $robocopyArgs += "/XD"
        $robocopyArgs += $pattern
    }

    # Execute robocopy
    & robocopy @robocopyArgs

    # Robocopy exit codes: 0-7 are success, 8+ are errors
    if ($LASTEXITCODE -gt 7) {
        Write-Warning "Robocopy completed with warnings (exit code: $LASTEXITCODE)"
    }

    # Create backup manifest
    $manifest = @{
        BackupDate = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        BackupType = "Source"
        SourcePath = $SolutionDir
        BackupPath = $BackupPath
        IncludeBinaries = $IncludeBinaries
        FileCount = (Get-ChildItem -Path $BackupPath -Recurse -File).Count
        TotalSize = (Get-ChildItem -Path $BackupPath -Recurse -File | Measure-Object -Property Length -Sum).Sum
        ExcludePatterns = $ExcludePatterns
    }

    $manifestPath = Join-Path $BackupPath "backup-manifest.json"
    $manifest | ConvertTo-Json -Depth 10 | Out-File -FilePath $manifestPath -Encoding UTF8

    Write-Host "Source backup completed successfully" -ForegroundColor Green
    Write-Host "Files: $($manifest.FileCount)"
    Write-Host "Size: $([math]::Round($manifest.TotalSize / 1MB, 2)) MB"
    Write-Host "Manifest: $manifestPath"

    # Compress backup if requested
    if ($CompressBackup) {
        Write-Host "Compressing backup..." -ForegroundColor Yellow

        $zipPath = "$BackupPath.zip"
        Compress-Archive -Path "$BackupPath\*" -DestinationPath $zipPath -CompressionLevel Optimal

        if (Test-Path $zipPath) {
            $zipInfo = Get-Item $zipPath
            Write-Host "Compressed backup: $zipPath ($([math]::Round($zipInfo.Length / 1MB, 2)) MB)" -ForegroundColor Green

            # Remove uncompressed backup
            Remove-Item $BackupPath -Recurse -Force
        }
    }

} catch {
    Write-Error "Source backup failed: $($_.Exception.Message)"
    exit 1
}
'@

    $scriptPath = Join-Path $OutputPath "backup-source.ps1"
    $backupScript | Out-File -FilePath $scriptPath -Encoding UTF8
    Write-Host "Source backup script created: $scriptPath" -ForegroundColor Green
    return $scriptPath
}

# Function to create deployment backup script
function New-DeploymentBackupScript {
    param([string]$OutputPath)

    $deploymentBackupScript = @'
# Deployment Artifacts Backup Script
param(
    [Parameter(Mandatory=$false)]
    [string]$BackupRoot = "D:\Backups\DirectorySnapshotTool",

    [Parameter(Mandatory=$false)]
    [string]$Version = "latest"
)

$ErrorActionPreference = "Stop"

$DeploymentDir = Join-Path (Split-Path -Parent $PSScriptRoot) "deployment"
$BackupDate = Get-Date -Format "yyyyMMdd_HHmmss"
$BackupName = "DeploymentBackup_${Version}_$BackupDate"
$BackupPath = Join-Path $BackupRoot "Deployments\$BackupName"

Write-Host "=== Deployment Backup ===" -ForegroundColor Green
Write-Host "Deployment Directory: $DeploymentDir"
Write-Host "Backup Path: $BackupPath"
Write-Host ""

# Create backup directory
if (-not (Test-Path $BackupPath)) {
    New-Item -ItemType Directory -Path $BackupPath -Force | Out-Null
}

try {
    Write-Host "Backing up deployment artifacts..." -ForegroundColor Yellow

    # Backup MSI installers
    $msiPath = Join-Path $DeploymentDir "msi\bin\installer"
    if (Test-Path $msiPath) {
        $msiBackupPath = Join-Path $BackupPath "MSI"
        Copy-Item $msiPath $msiBackupPath -Recurse -Force
        Write-Host "MSI installers backed up" -ForegroundColor Cyan
    }

    # Backup ClickOnce packages
    $clickOncePath = Join-Path $DeploymentDir "..\src\DirectorySnapshot.App\publish"
    if (Test-Path $clickOncePath) {
        $clickOnceBackupPath = Join-Path $BackupPath "ClickOnce"
        Copy-Item $clickOncePath $clickOnceBackupPath -Recurse -Force
        Write-Host "ClickOnce packages backed up" -ForegroundColor Cyan
    }

    # Backup portable distributions
    $portablePath = Join-Path $DeploymentDir "portable\portable-release"
    if (Test-Path $portablePath) {
        $portableBackupPath = Join-Path $BackupPath "Portable"
        Copy-Item $portablePath $portableBackupPath -Recurse -Force
        Write-Host "Portable distributions backed up" -ForegroundColor Cyan
    }

    # Backup deployment scripts
    $scriptsPath = Join-Path $DeploymentDir "scripts"
    if (Test-Path $scriptsPath) {
        $scriptsBackupPath = Join-Path $BackupPath "Scripts"
        Copy-Item $scriptsPath $scriptsBackupPath -Recurse -Force
        Write-Host "Deployment scripts backed up" -ForegroundColor Cyan
    }

    # Backup configuration files
    $configPath = Join-Path $DeploymentDir "*.json", "*.xml", "*.config"
    Get-ChildItem -Path $DeploymentDir -Include $configPath -Recurse | ForEach-Object {
        $relativePath = $_.FullName.Replace($DeploymentDir, "")
        $targetPath = Join-Path $BackupPath "Configurations$relativePath"
        $targetDir = Split-Path $targetPath -Parent

        if (-not (Test-Path $targetDir)) {
            New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
        }

        Copy-Item $_.FullName $targetPath -Force
    }

    # Create deployment manifest
    $fileCount = (Get-ChildItem -Path $BackupPath -Recurse -File).Count
    $totalSize = (Get-ChildItem -Path $BackupPath -Recurse -File | Measure-Object -Property Length -Sum).Sum

    $manifest = @{
        BackupDate = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        BackupType = "Deployment"
        Version = $Version
        SourcePath = $DeploymentDir
        BackupPath = $BackupPath
        FileCount = $fileCount
        TotalSize = $totalSize
        Components = @{
            MSI = Test-Path (Join-Path $BackupPath "MSI")
            ClickOnce = Test-Path (Join-Path $BackupPath "ClickOnce")
            Portable = Test-Path (Join-Path $BackupPath "Portable")
            Scripts = Test-Path (Join-Path $BackupPath "Scripts")
            Configurations = Test-Path (Join-Path $BackupPath "Configurations")
        }
    }

    $manifestPath = Join-Path $BackupPath "deployment-manifest.json"
    $manifest | ConvertTo-Json -Depth 10 | Out-File -FilePath $manifestPath -Encoding UTF8

    Write-Host "Deployment backup completed successfully" -ForegroundColor Green
    Write-Host "Files: $fileCount"
    Write-Host "Size: $([math]::Round($totalSize / 1MB, 2)) MB"
    Write-Host "Manifest: $manifestPath"

} catch {
    Write-Error "Deployment backup failed: $($_.Exception.Message)"
    exit 1
}
'@

    $scriptPath = Join-Path $OutputPath "backup-deployment.ps1"
    $deploymentBackupScript | Out-File -FilePath $scriptPath -Encoding UTF8
    Write-Host "Deployment backup script created: $scriptPath" -ForegroundColor Green
    return $scriptPath
}

# Function to create monitoring script
function New-MonitoringScript {
    param([string]$OutputPath, [string]$MonitoringType)

    $monitoringScript = @"
# Application Monitoring Script for Directory Snapshot Tool
param(
    [Parameter(Mandatory=`$false)]
    [string]`$MonitoringMode = "$MonitoringType",  # local, azure, aws, custom

    [Parameter(Mandatory=`$false)]
    [int]`$CheckIntervalMinutes = 5,

    [Parameter(Mandatory=`$false)]
    [string]`$AlertEmail = "",

    [Parameter(Mandatory=`$false)]
    [switch]`$EnableDashboard = `$true
)

`$ErrorActionPreference = "Stop"

# Monitoring configuration
`$MonitoringConfig = @{
    ApplicationName = "DirectorySnapshotTool"
    ProcessName = "DirectorySnapshot.App"
    ServiceName = "DirectorySnapshotService"  # If running as service
    HealthCheckUrl = "http://localhost:8080/health"  # If web component exists
    LogPath = "C:\ProgramData\DirectorySnapshot\Logs\application.log"
    PerformanceCounters = @(
        "\Process(DirectorySnapshot.App)\% Processor Time",
        "\Process(DirectorySnapshot.App)\Working Set",
        "\Process(DirectorySnapshot.App)\Handle Count",
        "\Process(DirectorySnapshot.App)\Thread Count"
    )
}

Write-Host "=== Directory Snapshot Tool Monitoring ===" -ForegroundColor Green
Write-Host "Monitoring Mode: `$MonitoringMode"
Write-Host "Check Interval: `$CheckIntervalMinutes minutes"
Write-Host ""

# Function to check application health
function Test-ApplicationHealth {
    `$healthStatus = @{
        Timestamp = Get-Date
        ApplicationRunning = `$false
        MemoryUsageMB = 0
        CPUUsagePercent = 0
        HandleCount = 0
        ThreadCount = 0
        LogErrors = 0
        DiskSpaceGB = 0
        Status = "Unknown"
    }

    try {
        # Check if application process is running
        `$process = Get-Process -Name `$MonitoringConfig.ProcessName -ErrorAction SilentlyContinue

        if (`$process) {
            `$healthStatus.ApplicationRunning = `$true
            `$healthStatus.MemoryUsageMB = [math]::Round(`$process.WorkingSet64 / 1MB, 2)
            `$healthStatus.HandleCount = `$process.HandleCount
            `$healthStatus.ThreadCount = `$process.Threads.Count

            # Get CPU usage (requires performance counter)
            try {
                `$cpuCounter = Get-Counter "\Process(`$(`$MonitoringConfig.ProcessName))\% Processor Time" -ErrorAction SilentlyContinue
                if (`$cpuCounter) {
                    `$healthStatus.CPUUsagePercent = [math]::Round(`$cpuCounter.CounterSamples[0].CookedValue, 2)
                }
            } catch {
                Write-Warning "Could not retrieve CPU usage: `$(`$_.Exception.Message)"
            }

            `$healthStatus.Status = "Running"
        } else {
            `$healthStatus.Status = "Not Running"
        }

        # Check log file for recent errors
        if (Test-Path `$MonitoringConfig.LogPath) {
            `$logContent = Get-Content `$MonitoringConfig.LogPath -Tail 100 -ErrorAction SilentlyContinue
            `$errorCount = (`$logContent | Where-Object { `$_ -match "ERROR|FATAL" }).Count
            `$healthStatus.LogErrors = `$errorCount
        }

        # Check disk space
        `$drive = Get-PSDrive C
        `$healthStatus.DiskSpaceGB = [math]::Round(`$drive.Free / 1GB, 2)

        # Determine overall status
        if (`$healthStatus.ApplicationRunning) {
            if (`$healthStatus.MemoryUsageMB -gt 1000 -or `$healthStatus.CPUUsagePercent -gt 80) {
                `$healthStatus.Status = "Warning"
            } elseif (`$healthStatus.LogErrors -gt 5) {
                `$healthStatus.Status = "Error"
            } else {
                `$healthStatus.Status = "Healthy"
            }
        }

    } catch {
        `$healthStatus.Status = "Error"
        Write-Error "Health check failed: `$(`$_.Exception.Message)"
    }

    return `$healthStatus
}

# Function to send alerts
function Send-Alert {
    param(
        [string]`$AlertType,
        [string]`$Message,
        [hashtable]`$HealthData
    )

    `$alertMessage = @"
Directory Snapshot Tool Alert

Alert Type: `$AlertType
Timestamp: `$(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
Message: `$Message

Current Status:
- Application Running: `$(`$HealthData.ApplicationRunning)
- Memory Usage: `$(`$HealthData.MemoryUsageMB) MB
- CPU Usage: `$(`$HealthData.CPUUsagePercent)%
- Handle Count: `$(`$HealthData.HandleCount)
- Thread Count: `$(`$HealthData.ThreadCount)
- Recent Log Errors: `$(`$HealthData.LogErrors)
- Available Disk Space: `$(`$HealthData.DiskSpaceGB) GB

Machine: `$env:COMPUTERNAME
User: `$env:USERNAME
"@

    # Write to event log
    try {
        Write-EventLog -LogName "Application" -Source "DirectorySnapshotTool" -EventId 1001 -EntryType Warning -Message `$alertMessage
    } catch {
        # Create event source if it doesn't exist
        New-EventLog -LogName "Application" -Source "DirectorySnapshotTool" -ErrorAction SilentlyContinue
        Write-EventLog -LogName "Application" -Source "DirectorySnapshotTool" -EventId 1001 -EntryType Warning -Message `$alertMessage -ErrorAction SilentlyContinue
    }

    # Send email if configured
    if (`$AlertEmail) {
        # Email configuration would go here
        Write-Host "Alert would be sent to: `$AlertEmail" -ForegroundColor Yellow
    }

    # Log to monitoring file
    `$logEntry = @{
        Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        AlertType = `$AlertType
        Message = `$Message
        HealthData = `$HealthData
    }

    `$monitoringLogPath = "C:\Logs\DirectorySnapshotMonitoring.json"
    `$logDir = Split-Path `$monitoringLogPath -Parent
    if (-not (Test-Path `$logDir)) {
        New-Item -ItemType Directory -Path `$logDir -Force | Out-Null
    }

    `$logEntry | ConvertTo-Json -Depth 10 | Add-Content -Path `$monitoringLogPath
}

# Function to create monitoring dashboard
function New-MonitoringDashboard {
    param([hashtable]`$HealthData)

    `$dashboardHtml = @"
<!DOCTYPE html>
<html>
<head>
    <title>Directory Snapshot Tool - Monitoring Dashboard</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 20px; }
        .header { background-color: #f0f0f0; padding: 15px; border-radius: 5px; }
        .status-healthy { color: green; font-weight: bold; }
        .status-warning { color: orange; font-weight: bold; }
        .status-error { color: red; font-weight: bold; }
        .metric-box { display: inline-block; margin: 10px; padding: 15px; border: 1px solid #ddd; border-radius: 5px; min-width: 150px; }
        .metric-value { font-size: 24px; font-weight: bold; }
        .metric-label { font-size: 12px; color: #666; }
        .chart-container { margin: 20px 0; }
    </style>
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
</head>
<body>
    <div class="header">
        <h1>Directory Snapshot Tool - Monitoring Dashboard</h1>
        <p><strong>Last Updated:</strong> `$(`$HealthData.Timestamp)</p>
        <p><strong>Status:</strong> <span class="status-`$(`$HealthData.Status.ToLower())">`$(`$HealthData.Status)</span></p>
    </div>

    <div class="metrics">
        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.MemoryUsageMB)</div>
            <div class="metric-label">Memory Usage (MB)</div>
        </div>

        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.CPUUsagePercent)</div>
            <div class="metric-label">CPU Usage (%)</div>
        </div>

        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.HandleCount)</div>
            <div class="metric-label">Handle Count</div>
        </div>

        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.ThreadCount)</div>
            <div class="metric-label">Thread Count</div>
        </div>

        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.LogErrors)</div>
            <div class="metric-label">Recent Errors</div>
        </div>

        <div class="metric-box">
            <div class="metric-value">`$(`$HealthData.DiskSpaceGB)</div>
            <div class="metric-label">Free Disk Space (GB)</div>
        </div>
    </div>

    <div class="chart-container">
        <canvas id="metricsChart" width="400" height="200"></canvas>
    </div>

    <script>
        // Auto-refresh every 5 minutes
        setTimeout(function() {
            location.reload();
        }, 300000);

        // Create metrics chart
        var ctx = document.getElementById('metricsChart').getContext('2d');
        var chart = new Chart(ctx, {
            type: 'line',
            data: {
                labels: ['Current'],
                datasets: [{
                    label: 'Memory Usage (MB)',
                    data: [`$(`$HealthData.MemoryUsageMB)],
                    borderColor: 'rgb(75, 192, 192)',
                    tension: 0.1
                }, {
                    label: 'CPU Usage (%)',
                    data: [`$(`$HealthData.CPUUsagePercent)],
                    borderColor: 'rgb(255, 99, 132)',
                    tension: 0.1
                }]
            },
            options: {
                responsive: true,
                scales: {
                    y: {
                        beginAtZero: true
                    }
                }
            }
        });
    </script>
</body>
</html>
"@

    `$dashboardPath = "C:\inetpub\wwwroot\DirectorySnapshotMonitoring\index.html"
    `$dashboardDir = Split-Path `$dashboardPath -Parent
    if (-not (Test-Path `$dashboardDir)) {
        New-Item -ItemType Directory -Path `$dashboardDir -Force | Out-Null
    }

    `$dashboardHtml | Out-File -FilePath `$dashboardPath -Encoding UTF8
    Write-Host "Monitoring dashboard updated: `$dashboardPath" -ForegroundColor Green
}

# Main monitoring loop
function Start-Monitoring {
    Write-Host "Starting monitoring loop..." -ForegroundColor Yellow

    while (`$true) {
        try {
            `$healthData = Test-ApplicationHealth

            Write-Host "`$(Get-Date -Format "HH:mm:ss") - Status: `$(`$healthData.Status)" -ForegroundColor Cyan

            # Check for alert conditions
            if (`$healthData.Status -eq "Error" -or `$healthData.Status -eq "Warning") {
                `$alertMessage = "Application status: `$(`$healthData.Status)"
                Send-Alert -AlertType `$healthData.Status -Message `$alertMessage -HealthData `$healthData
            }

            # Update dashboard if enabled
            if (`$EnableDashboard) {
                New-MonitoringDashboard -HealthData `$healthData
            }

            # Display current metrics
            Write-Host "  Memory: `$(`$healthData.MemoryUsageMB) MB, CPU: `$(`$healthData.CPUUsagePercent)%, Errors: `$(`$healthData.LogErrors)" -ForegroundColor Gray

        } catch {
            Write-Error "Monitoring iteration failed: `$(`$_.Exception.Message)"
            Send-Alert -AlertType "Error" -Message "Monitoring script error: `$(`$_.Exception.Message)" -HealthData @{}
        }

        Start-Sleep -Seconds (`$CheckIntervalMinutes * 60)
    }
}

# Start monitoring based on mode
switch (`$MonitoringMode.ToLower()) {
    "local" {
        Write-Host "Starting local monitoring..." -ForegroundColor Green
        Start-Monitoring
    }
    "azure" {
        Write-Host "Azure monitoring mode not implemented yet" -ForegroundColor Yellow
        # Azure monitoring implementation would go here
    }
    "aws" {
        Write-Host "AWS monitoring mode not implemented yet" -ForegroundColor Yellow
        # AWS monitoring implementation would go here
    }
    "custom" {
        Write-Host "Custom monitoring mode not implemented yet" -ForegroundColor Yellow
        # Custom monitoring implementation would go here
    }
    default {
        Write-Error "Unknown monitoring mode: `$MonitoringMode"
        exit 1
    }
}
"@

    $scriptPath = Join-Path $OutputPath "monitoring.ps1"
    $monitoringScript | Out-File -FilePath $scriptPath -Encoding UTF8
    Write-Host "Monitoring script created: $scriptPath" -ForegroundColor Green
    return $scriptPath
}

# Function to create scheduled task setup
function New-ScheduledTaskSetup {
    param([string]$OutputPath, [string]$BackupLocation)

    $taskSetupScript = @"
# Scheduled Task Setup for Directory Snapshot Tool Backup and Monitoring
param(
    [Parameter(Mandatory=`$false)]
    [switch]`$CreateBackupTasks = `$true,

    [Parameter(Mandatory=`$false)]
    [switch]`$CreateMonitoringTasks = `$true,

    [Parameter(Mandatory=`$false)]
    [string]`$BackupLocation = "$BackupLocation"
)

`$ErrorActionPreference = "Stop"

Write-Host "=== Scheduled Task Setup ===" -ForegroundColor Green
Write-Host ""

# Function to create a scheduled task
function New-ScheduledTaskWrapper {
    param(
        [string]`$TaskName,
        [string]`$Description,
        [string]`$ScriptPath,
        [string]`$Schedule,
        [string]`$StartTime = "02:00:00"
    )

    try {
        # Check if task already exists
        `$existingTask = Get-ScheduledTask -TaskName `$TaskName -ErrorAction SilentlyContinue
        if (`$existingTask) {
            Write-Host "Task '`$TaskName' already exists. Updating..." -ForegroundColor Yellow
            Unregister-ScheduledTask -TaskName `$TaskName -Confirm:`$false
        }

        # Create task action
        `$action = New-ScheduledTaskAction -Execute "PowerShell.exe" -Argument "-ExecutionPolicy Bypass -File `"`$ScriptPath`""

        # Create task trigger based on schedule
        switch (`$Schedule.ToLower()) {
            "daily" {
                `$trigger = New-ScheduledTaskTrigger -Daily -At `$StartTime
            }
            "weekly" {
                `$trigger = New-ScheduledTaskTrigger -Weekly -DaysOfWeek Sunday -At `$StartTime
            }
            "monthly" {
                `$trigger = New-ScheduledTaskTrigger -Weekly -WeeksInterval 4 -DaysOfWeek Sunday -At `$StartTime
            }
            default {
                `$trigger = New-ScheduledTaskTrigger -Daily -At `$StartTime
            }
        }

        # Create task settings
        `$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable

        # Create task principal (run as SYSTEM for full access)
        `$principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest

        # Register the task
        Register-ScheduledTask -TaskName `$TaskName -Description `$Description -Action `$action -Trigger `$trigger -Settings `$settings -Principal `$principal

        Write-Host "Created scheduled task: `$TaskName" -ForegroundColor Green

    } catch {
        Write-Error "Failed to create scheduled task '`$TaskName': `$(`$_.Exception.Message)"
    }
}

if (`$CreateBackupTasks) {
    Write-Host "Creating backup scheduled tasks..." -ForegroundColor Yellow

    # Daily source backup
    `$sourceBackupScript = Join-Path `$PSScriptRoot "backup-source.ps1"
    if (Test-Path `$sourceBackupScript) {
        New-ScheduledTaskWrapper -TaskName "DirectorySnapshotTool-SourceBackup" -Description "Daily source code backup for Directory Snapshot Tool" -ScriptPath `$sourceBackupScript -Schedule "daily" -StartTime "01:00:00"
    }

    # Weekly deployment backup
    `$deploymentBackupScript = Join-Path `$PSScriptRoot "backup-deployment.ps1"
    if (Test-Path `$deploymentBackupScript) {
        New-ScheduledTaskWrapper -TaskName "DirectorySnapshotTool-DeploymentBackup" -Description "Weekly deployment artifacts backup for Directory Snapshot Tool" -ScriptPath `$deploymentBackupScript -Schedule "weekly" -StartTime "01:30:00"
    }

    # Monthly cleanup
    `$cleanupScript = @'
# Cleanup old backups
param([string]`$BackupRoot = "D:\Backups\DirectorySnapshotTool", [int]`$RetentionDays = 30)

`$cutoffDate = (Get-Date).AddDays(-`$RetentionDays)
Get-ChildItem -Path `$BackupRoot -Recurse | Where-Object { `$_.PSIsContainer -and `$_.CreationTime -lt `$cutoffDate } | Remove-Item -Recurse -Force
Write-Host "Cleaned up backups older than `$RetentionDays days"
'@

    `$cleanupScriptPath = Join-Path `$PSScriptRoot "cleanup-backups.ps1"
    `$cleanupScript | Out-File -FilePath `$cleanupScriptPath -Encoding UTF8

    New-ScheduledTaskWrapper -TaskName "DirectorySnapshotTool-BackupCleanup" -Description "Monthly cleanup of old backups for Directory Snapshot Tool" -ScriptPath `$cleanupScriptPath -Schedule "monthly" -StartTime "03:00:00"
}

if (`$CreateMonitoringTasks) {
    Write-Host "Creating monitoring scheduled tasks..." -ForegroundColor Yellow

    # Continuous monitoring service
    `$monitoringScript = Join-Path `$PSScriptRoot "monitoring.ps1"
    if (Test-Path `$monitoringScript) {
        # Create a task that starts monitoring at system startup
        try {
            `$action = New-ScheduledTaskAction -Execute "PowerShell.exe" -Argument "-ExecutionPolicy Bypass -File `"`$monitoringScript`" -CheckIntervalMinutes 5"
            `$trigger = New-ScheduledTaskTrigger -AtStartup
            `$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 5)
            `$principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest

            Register-ScheduledTask -TaskName "DirectorySnapshotTool-Monitoring" -Description "Continuous monitoring for Directory Snapshot Tool" -Action `$action -Trigger `$trigger -Settings `$settings -Principal `$principal

            Write-Host "Created monitoring scheduled task" -ForegroundColor Green

        } catch {
            Write-Error "Failed to create monitoring task: `$(`$_.Exception.Message)"
        }
    }

    # Daily health report
    `$healthReportScript = @'
# Daily health report
param([string]`$ReportPath = "C:\Reports\DirectorySnapshotTool")

if (-not (Test-Path `$ReportPath)) {
    New-Item -ItemType Directory -Path `$ReportPath -Force | Out-Null
}

`$reportDate = Get-Date -Format "yyyy-MM-dd"
`$reportFile = Join-Path `$ReportPath "HealthReport_`$reportDate.html"

# Generate health report content
`$reportContent = @"
<html>
<head><title>Directory Snapshot Tool - Daily Health Report</title></head>
<body>
    <h1>Daily Health Report - `$reportDate</h1>
    <p>Generated at: `$(Get-Date)</p>
    <!-- Report content would be generated here -->
</body>
</html>
"@

`$reportContent | Out-File -FilePath `$reportFile -Encoding UTF8
Write-Host "Daily health report generated: `$reportFile"
'@

    `$healthReportScriptPath = Join-Path `$PSScriptRoot "health-report.ps1"
    `$healthReportScript | Out-File -FilePath `$healthReportScriptPath -Encoding UTF8

    New-ScheduledTaskWrapper -TaskName "DirectorySnapshotTool-HealthReport" -Description "Daily health report for Directory Snapshot Tool" -ScriptPath `$healthReportScriptPath -Schedule "daily" -StartTime "06:00:00"
}

Write-Host ""
Write-Host "Scheduled task setup completed!" -ForegroundColor Green
Write-Host "To view created tasks, run: Get-ScheduledTask | Where-Object { `$_.TaskName -like '*DirectorySnapshotTool*' }" -ForegroundColor Yellow
"@

    $scriptPath = Join-Path $OutputPath "setup-scheduled-tasks.ps1"
    $taskSetupScript | Out-File -FilePath $scriptPath -Encoding UTF8
    Write-Host "Scheduled task setup script created: $scriptPath" -ForegroundColor Green
    return $scriptPath
}

# Function to create recovery documentation
function New-RecoveryDocumentation {
    param([string]$OutputPath)

    $recoveryDoc = @'
# Directory Snapshot Tool - Disaster Recovery Plan

## Overview
This document outlines the disaster recovery procedures for the Directory Snapshot Tool, including backup restoration, system recovery, and business continuity processes.

## Recovery Scenarios

### 1. Source Code Loss
**Scenario**: Development workstation failure, repository corruption, or accidental deletion

**Recovery Steps**:
1. Identify the most recent source backup
2. Restore from backup location: `D:\Backups\DirectorySnapshotTool\Source\`
3. Verify backup integrity using manifest file
4. Extract compressed backup if necessary
5. Restore to development environment
6. Verify build process works correctly
7. Commit restored code to version control

**Recovery Time Objective (RTO)**: 4 hours
**Recovery Point Objective (RPO)**: 24 hours (daily backups)

**PowerShell Recovery Script**:
```powershell
# Source code recovery
$BackupLocation = "D:\Backups\DirectorySnapshotTool\Source"
$RestoreLocation = "D:\Recovery\DirectorySnapshotTool"

# Find latest backup
$LatestBackup = Get-ChildItem -Path $BackupLocation -Directory | Sort-Object CreationTime -Descending | Select-Object -First 1

if ($LatestBackup) {
    Write-Host "Restoring from: $($LatestBackup.FullName)"

    # Extract if compressed
    if (Test-Path "$($LatestBackup.FullName).zip") {
        Expand-Archive -Path "$($LatestBackup.FullName).zip" -DestinationPath $RestoreLocation
    } else {
        Copy-Item -Path $LatestBackup.FullName -Destination $RestoreLocation -Recurse
    }

    Write-Host "Source code restored to: $RestoreLocation"
} else {
    Write-Error "No source backups found"
}
```

### 2. Deployment Artifact Loss
**Scenario**: Build server failure, release repository corruption, or deployment infrastructure loss

**Recovery Steps**:
1. Locate deployment backups in `D:\Backups\DirectorySnapshotTool\Deployments\`
2. Identify backup containing required version
3. Restore MSI, ClickOnce, and Portable distributions
4. Verify package integrity and signatures
5. Redeploy to distribution infrastructure
6. Update download links and documentation

**Recovery Time Objective (RTO)**: 2 hours
**Recovery Point Objective (RPO)**: 7 days (weekly backups)

### 3. Configuration Loss
**Scenario**: Configuration server failure, accidental configuration changes, or corruption

**Recovery Steps**:
1. Access configuration backups
2. Restore telemetry, deployment, and CI/CD configurations
3. Update environment-specific settings
4. Validate configuration syntax and connectivity
5. Restart affected services

**Recovery Time Objective (RTO)**: 1 hour
**Recovery Point Objective (RPO)**: 24 hours

### 4. Complete Infrastructure Loss
**Scenario**: Data center failure, natural disaster, or major security incident

**Recovery Steps**:
1. Activate alternate development environment
2. Restore from off-site backups
3. Rebuild CI/CD infrastructure
4. Restore deployment pipelines
5. Validate all systems and processes
6. Resume normal operations

**Recovery Time Objective (RTO)**: 24 hours
**Recovery Point Objective (RPO)**: 24 hours

## Backup Validation Procedures

### Daily Validation
```powershell
# Validate daily backups
$BackupRoot = "D:\Backups\DirectorySnapshotTool"
$Today = Get-Date -Format "yyyyMMdd"

# Check if today's backup exists
$TodaysBackups = Get-ChildItem -Path $BackupRoot -Recurse | Where-Object { $_.Name -like "*$Today*" }

if ($TodaysBackups.Count -eq 0) {
    Write-Warning "No backups found for today: $Today"
    # Send alert
} else {
    Write-Host "Found $($TodaysBackups.Count) backups for today"

    # Validate backup integrity
    foreach ($backup in $TodaysBackups) {
        $manifestPath = Join-Path $backup.FullName "backup-manifest.json"
        if (Test-Path $manifestPath) {
            $manifest = Get-Content $manifestPath | ConvertFrom-Json
            Write-Host "Backup validated: $($backup.Name) ($($manifest.FileCount) files, $([math]::Round($manifest.TotalSize / 1MB, 2)) MB)"
        } else {
            Write-Warning "Manifest missing for backup: $($backup.Name)"
        }
    }
}
```

### Weekly Validation
- Perform restore test of random backup
- Verify build process from restored source
- Validate deployment packages
- Test configuration restoration

### Monthly Validation
- Full disaster recovery drill
- Document any issues or improvements
- Update recovery procedures
- Review and update RTOs/RPOs

## Emergency Contacts

### Primary Response Team
- **Development Lead**: [Name] - [Phone] - [Email]
- **DevOps Engineer**: [Name] - [Phone] - [Email]
- **IT Manager**: [Name] - [Phone] - [Email]

### Escalation Contacts
- **CTO/VP Engineering**: [Name] - [Phone] - [Email]
- **Operations Manager**: [Name] - [Phone] - [Email]

### External Vendors
- **Cloud Provider Support**: [Contact Info]
- **Backup Service Provider**: [Contact Info]
- **Security Team**: [Contact Info]

## Communication Plan

### Internal Communication
1. **Immediate**: Notify primary response team via phone/SMS
2. **15 minutes**: Send detailed incident report via email
3. **30 minutes**: Provide status update to management
4. **Hourly**: Send progress updates until resolution

### External Communication
1. **Customer Notification**: If customer-facing services affected
2. **Partner Notification**: If partner integrations affected
3. **Public Communication**: If public services affected

## Recovery Environment Setup

### Development Environment Requirements
- Windows 10/11 or Windows Server 2019/2022
- Visual Studio 2022 or later
- .NET 8.0 SDK
- Git client
- PowerShell 5.1 or later

### Build Environment Requirements
- Build server with adequate resources
- Access to source control
- Package signing certificates
- Deployment credentials

### Testing Environment
- Clean test machines for installation validation
- Various Windows versions for compatibility testing
- Network isolation for security testing

## Data Retention and Archival

### Backup Retention Schedule
- **Daily Backups**: 30 days
- **Weekly Backups**: 12 weeks
- **Monthly Backups**: 12 months
- **Yearly Archives**: 7 years

### Off-site Storage
- Cloud storage for long-term retention
- Encrypted archives for compliance
- Regular validation of archived data
- Geographic distribution for disaster protection

## Testing and Maintenance

### Recovery Testing Schedule
- **Monthly**: Restore test of random backup
- **Quarterly**: Partial disaster recovery drill
- **Annually**: Full disaster recovery drill

### Backup System Maintenance
- **Weekly**: Monitor backup job status
- **Monthly**: Validate backup integrity
- **Quarterly**: Review and update procedures
- **Annually**: Capacity planning and upgrades

## Compliance and Auditing

### Audit Requirements
- Document all recovery activities
- Maintain logs of backup operations
- Track recovery time metrics
- Review compliance with RTOs/RPOs

### Compliance Standards
- ISO 27001 for information security
- SOC 2 for service organization controls
- Industry-specific requirements as applicable

## Continuous Improvement

### Post-Incident Review
- Analyze recovery effectiveness
- Identify areas for improvement
- Update procedures and documentation
- Implement lessons learned

### Regular Updates
- Review and update RTOs/RPOs
- Test new recovery technologies
- Update contact information
- Revise based on infrastructure changes

---

**Document Version**: 1.0
**Last Updated**: [Current Date]
**Next Review**: [Date + 6 months]
**Approved By**: [Name and Title]

For emergency assistance, contact the primary response team immediately.
'@

    $docPath = Join-Path $OutputPath "DISASTER_RECOVERY_PLAN.md"
    $recoveryDoc | Out-File -FilePath $docPath -Encoding UTF8
    Write-Host "Disaster recovery documentation created: $docPath" -ForegroundColor Green
    return $docPath
}

# Main execution
try {
    Write-Host "Creating backup and monitoring infrastructure..." -ForegroundColor Yellow
    Write-Host ""

    # Create backup scripts
    $sourceBackupScript = New-SourceBackupScript -OutputPath $ScriptDir
    $deploymentBackupScript = New-DeploymentBackupScript -OutputPath $ScriptDir

    # Create monitoring script
    $monitoringScript = New-MonitoringScript -OutputPath $ScriptDir -MonitoringType $MonitoringType

    # Create scheduled task setup if requested
    if ($SetupScheduledTasks) {
        $taskSetupScript = New-ScheduledTaskSetup -OutputPath $ScriptDir -BackupLocation $BackupLocation
    }

    # Create recovery documentation if requested
    if ($CreateRecoveryDocumentation) {
        $recoveryDoc = New-RecoveryDocumentation -OutputPath $ScriptDir
    }

    Write-Host ""
    Write-Host "=== Backup and Monitoring Setup Complete ===" -ForegroundColor Green
    Write-Host "Backup Location: $BackupLocation"
    Write-Host "Source Backup Script: $sourceBackupScript"
    Write-Host "Deployment Backup Script: $deploymentBackupScript"
    Write-Host "Monitoring Script: $monitoringScript"

    if ($SetupScheduledTasks) {
        Write-Host "Scheduled Task Setup: $taskSetupScript"
    }

    if ($CreateRecoveryDocumentation) {
        Write-Host "Recovery Documentation: $recoveryDoc"
    }

    Write-Host ""
    Write-Host "Next Steps:" -ForegroundColor Yellow
    Write-Host "1. Review and customize backup locations and schedules"
    Write-Host "2. Run setup-scheduled-tasks.ps1 to create automated backups"
    Write-Host "3. Test backup and recovery procedures"
    Write-Host "4. Configure monitoring alerts and notifications"
    Write-Host "5. Establish off-site backup storage for disaster recovery"

} catch {
    Write-Error "Backup and monitoring setup failed: $($_.Exception.Message)"
    exit 1
}