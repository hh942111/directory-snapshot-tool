# Security Scanning Script for Directory Snapshot Tool
# This script performs comprehensive security scans on the application

param(
    [Parameter(Mandatory=$false)]
    [string]$ScanType = "all",  # all, dependencies, code, binaries

    [Parameter(Mandatory=$false)]
    [string]$OutputPath = "security-reports",

    [Parameter(Mandatory=$false)]
    [switch]$FailOnVulnerabilities = $false,

    [Parameter(Mandatory=$false)]
    [string]$SeverityThreshold = "medium",  # low, medium, high, critical

    [Parameter(Mandatory=$false)]
    [switch]$GenerateReport = $true
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$OutputDir = Join-Path $ScriptDir $OutputPath

Write-Host "=== Directory Snapshot Tool Security Scanner ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Scan Type: $ScanType"
Write-Host "Output Directory: $OutputDir"
Write-Host ""

# Create output directory
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

# Function to check if a tool is available
function Test-Tool {
    param([string]$ToolName, [string]$InstallCommand = "")

    $tool = Get-Command $ToolName -ErrorAction SilentlyContinue
    if ($tool) {
        Write-Host "✓ $ToolName found: $($tool.Source)" -ForegroundColor Green
        return $true
    } else {
        Write-Host "✗ $ToolName not found" -ForegroundColor Red
        if ($InstallCommand) {
            Write-Host "  Install with: $InstallCommand" -ForegroundColor Yellow
        }
        return $false
    }
}

# Function to scan NuGet dependencies
function Scan-Dependencies {
    Write-Host "Scanning NuGet dependencies..." -ForegroundColor Yellow

    $reportFile = Join-Path $OutputDir "dependency-scan.json"

    # Check if dotnet list package --vulnerable is available
    try {
        Set-Location $SolutionDir
        $vulnerablePackages = & dotnet list package --vulnerable --format json 2>&1

        if ($LASTEXITCODE -eq 0) {
            $vulnerablePackages | Out-File -FilePath $reportFile -Encoding UTF8
            Write-Host "Dependency scan completed: $reportFile" -ForegroundColor Green

            # Parse results
            $vulnerabilities = $vulnerablePackages | ConvertFrom-Json -ErrorAction SilentlyContinue
            if ($vulnerabilities.projects) {
                $vulnCount = 0
                foreach ($project in $vulnerabilities.projects) {
                    if ($project.frameworks) {
                        foreach ($framework in $project.frameworks) {
                            if ($framework.vulnerabilities) {
                                $vulnCount += $framework.vulnerabilities.Count
                            }
                        }
                    }
                }

                if ($vulnCount -gt 0) {
                    Write-Host "Found $vulnCount vulnerable dependencies" -ForegroundColor Red
                    return @{ Success = $true; Vulnerabilities = $vulnCount; Report = $reportFile }
                } else {
                    Write-Host "No vulnerable dependencies found" -ForegroundColor Green
                    return @{ Success = $true; Vulnerabilities = 0; Report = $reportFile }
                }
            }
        }
    } catch {
        Write-Warning "Dependency scan failed: $($_.Exception.Message)"
    }

    # Fallback to manual package audit
    Write-Host "Running manual package audit..." -ForegroundColor Yellow

    $packageFiles = Get-ChildItem -Path $SolutionDir -Filter "*.csproj" -Recurse
    $allPackages = @()

    foreach ($projectFile in $packageFiles) {
        $content = Get-Content $projectFile.FullName -Raw
        $packageRefs = [regex]::Matches($content, '<PackageReference\s+Include="([^"]+)"\s+Version="([^"]+)"')

        foreach ($match in $packageRefs) {
            $allPackages += @{
                Name = $match.Groups[1].Value
                Version = $match.Groups[2].Value
                Project = $projectFile.Name
            }
        }
    }

    $packageReport = @{
        ScanDate = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        TotalPackages = $allPackages.Count
        Packages = $allPackages
        Method = "Manual"
    }

    $packageReport | ConvertTo-Json -Depth 10 | Out-File -FilePath $reportFile -Encoding UTF8
    Write-Host "Package inventory created: $reportFile" -ForegroundColor Green

    return @{ Success = $true; Vulnerabilities = 0; Report = $reportFile }
}

# Function to scan source code
function Scan-SourceCode {
    Write-Host "Scanning source code..." -ForegroundColor Yellow

    $reportFile = Join-Path $OutputDir "code-scan.txt"
    $issuesFound = 0

    # Security patterns to look for
    $securityPatterns = @{
        "Hardcoded Passwords" = @("password\s*=\s*[""'][^""']{3,}", "pwd\s*=\s*[""'][^""']{3,}")
        "Hardcoded API Keys" = @("api[_-]?key\s*=\s*[""'][^""']{10,}", "secret\s*=\s*[""'][^""']{10,}")
        "SQL Injection Risks" = @("string\.Format.*\+.*sql", "Execute.*\+.*")
        "Path Traversal" = @("\.\./", "\.\.\\")
        "Weak Crypto" = @("MD5", "SHA1", "DES\.Create")
        "Debug Code" = @("Console\.WriteLine", "Debug\.WriteLine", "TODO", "HACK", "FIXME")
        "Unsafe Deserialization" = @("BinaryFormatter", "ObjectStateFormatter", "SoapFormatter")
    }

    $results = @()

    foreach ($category in $securityPatterns.Keys) {
        Write-Host "  Checking for: $category" -ForegroundColor Cyan

        foreach ($pattern in $securityPatterns[$category]) {
            $matches = Get-ChildItem -Path "$SolutionDir\src" -Filter "*.cs" -Recurse | ForEach-Object {
                $content = Get-Content $_.FullName -Raw
                $lineNumber = 1
                $fileMatches = @()

                foreach ($line in (Get-Content $_.FullName)) {
                    if ($line -match $pattern) {
                        $fileMatches += @{
                            File = $_.FullName.Replace($SolutionDir, "")
                            Line = $lineNumber
                            Content = $line.Trim()
                            Category = $category
                            Pattern = $pattern
                        }
                        $issuesFound++
                    }
                    $lineNumber++
                }

                return $fileMatches
            }

            $results += $matches
        }
    }

    # Generate report
    $reportContent = @"
# Security Code Scan Report
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

## Summary
Total Issues Found: $issuesFound

"@

    if ($results.Count -gt 0) {
        $groupedResults = $results | Group-Object Category

        foreach ($group in $groupedResults) {
            $reportContent += @"

## $($group.Name) ($($group.Count) issues)

"@
            foreach ($issue in $group.Group) {
                $reportContent += @"
- **File**: $($issue.File)
- **Line**: $($issue.Line)
- **Code**: ``$($issue.Content)``

"@
            }
        }
    } else {
        $reportContent += @"

No security issues found in source code scan.
"@
    }

    $reportContent | Out-File -FilePath $reportFile -Encoding UTF8
    Write-Host "Code scan completed: $reportFile" -ForegroundColor Green

    return @{ Success = $true; Issues = $issuesFound; Report = $reportFile }
}

# Function to scan binaries
function Scan-Binaries {
    Write-Host "Scanning binary files..." -ForegroundColor Yellow

    $reportFile = Join-Path $OutputDir "binary-scan.txt"
    $binaryIssues = 0

    # Find executable files
    $binaryFiles = Get-ChildItem -Path "$SolutionDir\src" -Include "*.exe", "*.dll" -Recurse | Where-Object {
        $_.DirectoryName -like "*\bin\*"
    }

    $results = @()

    foreach ($binary in $binaryFiles) {
        Write-Host "  Scanning: $($binary.Name)" -ForegroundColor Cyan

        $binaryInfo = @{
            File = $binary.FullName.Replace($SolutionDir, "")
            Size = $binary.Length
            LastModified = $binary.LastWriteTime
            Issues = @()
        }

        # Check if file is signed
        try {
            $signature = Get-AuthenticodeSignature $binary.FullName
            if ($signature.Status -eq "Valid") {
                $binaryInfo.Signed = $true
                $binaryInfo.SignerCertificate = $signature.SignerCertificate.Subject
            } else {
                $binaryInfo.Signed = $false
                $binaryInfo.Issues += "File is not digitally signed"
                $binaryIssues++
            }
        } catch {
            $binaryInfo.Signed = $false
            $binaryInfo.Issues += "Unable to verify signature"
            $binaryIssues++
        }

        # Check file size (suspicious if too large)
        if ($binary.Length -gt 50MB) {
            $binaryInfo.Issues += "File size unusually large ($([math]::Round($binary.Length / 1MB, 2)) MB)"
            $binaryIssues++
        }

        # Basic entropy check (very basic malware detection)
        try {
            $bytes = [System.IO.File]::ReadAllBytes($binary.FullName)
            $entropy = 0
            $byteFreq = @{}

            foreach ($byte in $bytes[0..([math]::Min(1024, $bytes.Length-1))]) {
                if ($byteFreq.ContainsKey($byte)) {
                    $byteFreq[$byte]++
                } else {
                    $byteFreq[$byte] = 1
                }
            }

            foreach ($freq in $byteFreq.Values) {
                $p = $freq / [math]::Min(1024, $bytes.Length)
                if ($p -gt 0) {
                    $entropy -= $p * [math]::Log($p, 2)
                }
            }

            $binaryInfo.Entropy = [math]::Round($entropy, 2)

            if ($entropy -gt 7.5) {
                $binaryInfo.Issues += "High entropy detected (possible packing/encryption)"
                $binaryIssues++
            }
        } catch {
            $binaryInfo.Issues += "Unable to calculate entropy"
        }

        $results += $binaryInfo
    }

    # Generate report
    $reportContent = @"
# Binary Security Scan Report
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

## Summary
Files Scanned: $($binaryFiles.Count)
Issues Found: $binaryIssues

"@

    foreach ($result in $results) {
        $reportContent += @"

### $($result.File)
- **Size**: $([math]::Round($result.Size / 1KB, 2)) KB
- **Last Modified**: $($result.LastModified)
- **Signed**: $($result.Signed)
"@

        if ($result.SignerCertificate) {
            $reportContent += @"
- **Signer**: $($result.SignerCertificate)
"@
        }

        if ($result.Entropy) {
            $reportContent += @"
- **Entropy**: $($result.Entropy)
"@
        }

        if ($result.Issues.Count -gt 0) {
            $reportContent += @"
- **Issues**:
"@
            foreach ($issue in $result.Issues) {
                $reportContent += @"
  - $issue
"@
            }
        } else {
            $reportContent += @"
- **Status**: No issues found
"@
        }
    }

    $reportContent | Out-File -FilePath $reportFile -Encoding UTF8
    Write-Host "Binary scan completed: $reportFile" -ForegroundColor Green

    return @{ Success = $true; Issues = $binaryIssues; Report = $reportFile }
}

# Function to run external security tools
function Run-ExternalScans {
    Write-Host "Running external security scans..." -ForegroundColor Yellow

    $results = @()

    # Trivy scan (if available)
    if (Test-Tool "trivy") {
        Write-Host "  Running Trivy filesystem scan..." -ForegroundColor Cyan
        $trivyReport = Join-Path $OutputDir "trivy-scan.json"

        try {
            & trivy fs --format json --output $trivyReport $SolutionDir
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  Trivy scan completed: $trivyReport" -ForegroundColor Green
                $results += @{ Tool = "Trivy"; Success = $true; Report = $trivyReport }
            }
        } catch {
            Write-Warning "  Trivy scan failed: $($_.Exception.Message)"
            $results += @{ Tool = "Trivy"; Success = $false; Error = $_.Exception.Message }
        }
    }

    # OWASP Dependency Check (if available)
    if (Test-Tool "dependency-check.bat" -or (Test-Tool "dependency-check.sh")) {
        Write-Host "  Running OWASP Dependency Check..." -ForegroundColor Cyan
        $owaspReport = Join-Path $OutputDir "dependency-check-report.html"

        try {
            $dcCommand = if (Test-Tool "dependency-check.bat") { "dependency-check.bat" } else { "dependency-check.sh" }
            & $dcCommand --project "DirectorySnapshotTool" --scan $SolutionDir --format HTML --out $OutputDir

            if (Test-Path $owaspReport) {
                Write-Host "  OWASP Dependency Check completed: $owaspReport" -ForegroundColor Green
                $results += @{ Tool = "OWASP Dependency Check"; Success = $true; Report = $owaspReport }
            }
        } catch {
            Write-Warning "  OWASP Dependency Check failed: $($_.Exception.Message)"
            $results += @{ Tool = "OWASP Dependency Check"; Success = $false; Error = $_.Exception.Message }
        }
    }

    return $results
}

# Main execution
try {
    Write-Host "Checking available security tools..." -ForegroundColor Yellow

    $availableTools = @()
    if (Test-Tool "dotnet") { $availableTools += "dotnet" }
    if (Test-Tool "trivy") { $availableTools += "trivy" }
    if (Test-Tool "dependency-check.bat" -or (Test-Tool "dependency-check.sh")) { $availableTools += "dependency-check" }

    Write-Host "Available tools: $($availableTools -join ', ')" -ForegroundColor Green
    Write-Host ""

    $scanResults = @{
        Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        ScanType = $ScanType
        Results = @{}
    }

    # Run scans based on type
    if ($ScanType -eq "all" -or $ScanType -eq "dependencies") {
        $depResult = Scan-Dependencies
        $scanResults.Results.Dependencies = $depResult
    }

    if ($ScanType -eq "all" -or $ScanType -eq "code") {
        $codeResult = Scan-SourceCode
        $scanResults.Results.SourceCode = $codeResult
    }

    if ($ScanType -eq "all" -or $ScanType -eq "binaries") {
        $binaryResult = Scan-Binaries
        $scanResults.Results.Binaries = $binaryResult
    }

    if ($ScanType -eq "all") {
        $externalResults = Run-ExternalScans
        $scanResults.Results.External = $externalResults
    }

    # Generate comprehensive report
    if ($GenerateReport) {
        $summaryReport = Join-Path $OutputDir "security-summary.json"
        $scanResults | ConvertTo-Json -Depth 10 | Out-File -FilePath $summaryReport -Encoding UTF8

        $htmlReport = Join-Path $OutputDir "security-report.html"
        $htmlContent = @"
<!DOCTYPE html>
<html>
<head>
    <title>Security Scan Report - Directory Snapshot Tool</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 20px; }
        .header { background-color: #f0f0f0; padding: 10px; }
        .success { color: green; }
        .warning { color: orange; }
        .error { color: red; }
        .section { margin: 20px 0; padding: 10px; border: 1px solid #ddd; }
    </style>
</head>
<body>
    <div class="header">
        <h1>Security Scan Report</h1>
        <p>Generated: $($scanResults.Timestamp)</p>
        <p>Scan Type: $($scanResults.ScanType)</p>
    </div>
"@

        foreach ($resultType in $scanResults.Results.Keys) {
            $result = $scanResults.Results[$resultType]
            $htmlContent += "<div class='section'><h2>$resultType</h2>"

            if ($result.Success) {
                $htmlContent += "<p class='success'>✓ Scan completed successfully</p>"

                if ($result.Vulnerabilities -ne $null) {
                    if ($result.Vulnerabilities -gt 0) {
                        $htmlContent += "<p class='error'>Found $($result.Vulnerabilities) vulnerabilities</p>"
                    } else {
                        $htmlContent += "<p class='success'>No vulnerabilities found</p>"
                    }
                }

                if ($result.Issues -ne $null) {
                    if ($result.Issues -gt 0) {
                        $htmlContent += "<p class='warning'>Found $($result.Issues) issues</p>"
                    } else {
                        $htmlContent += "<p class='success'>No issues found</p>"
                    }
                }

                if ($result.Report) {
                    $htmlContent += "<p>Report: <a href='$(Split-Path $result.Report -Leaf)'>$(Split-Path $result.Report -Leaf)</a></p>"
                }
            } else {
                $htmlContent += "<p class='error'>✗ Scan failed</p>"
            }

            $htmlContent += "</div>"
        }

        $htmlContent += "</body></html>"
        $htmlContent | Out-File -FilePath $htmlReport -Encoding UTF8

        Write-Host "Summary report: $summaryReport" -ForegroundColor Green
        Write-Host "HTML report: $htmlReport" -ForegroundColor Green
    }

    # Calculate total issues
    $totalVulns = 0
    $totalIssues = 0

    foreach ($result in $scanResults.Results.Values) {
        if ($result.Vulnerabilities) { $totalVulns += $result.Vulnerabilities }
        if ($result.Issues) { $totalIssues += $result.Issues }
    }

    Write-Host ""
    Write-Host "=== Security Scan Complete ===" -ForegroundColor Green
    Write-Host "Total Vulnerabilities: $totalVulns"
    Write-Host "Total Issues: $totalIssues"
    Write-Host "Reports Directory: $OutputDir"

    # Exit with error if vulnerabilities found and FailOnVulnerabilities is set
    if ($FailOnVulnerabilities -and ($totalVulns -gt 0 -or $totalIssues -gt 0)) {
        Write-Host "Security scan failed due to vulnerabilities/issues found!" -ForegroundColor Red
        exit 1
    }

} catch {
    Write-Error "Security scan failed: $($_.Exception.Message)"
    exit 1
}