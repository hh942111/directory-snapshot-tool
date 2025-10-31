# Code Signing Script for Directory Snapshot Tool
# This script handles code signing for all deployment artifacts

param(
    [Parameter(Mandatory=$false)]
    [string]$CertificatePath = "",

    [Parameter(Mandatory=$false)]
    [string]$CertificatePassword = "",

    [Parameter(Mandatory=$false)]
    [string]$CertificateThumbprint = "",

    [Parameter(Mandatory=$false)]
    [string]$TimestampServer = "http://timestamp.digicert.com",

    [Parameter(Mandatory=$false)]
    [string]$FilesToSign = "",

    [Parameter(Mandatory=$false)]
    [switch]$UseAzureKeyVault = $false,

    [Parameter(Mandatory=$false)]
    [string]$KeyVaultUrl = "",

    [Parameter(Mandatory=$false)]
    [string]$KeyVaultCertName = "",

    [Parameter(Mandatory=$false)]
    [switch]$ValidateOnly = $false
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)

Write-Host "=== Directory Snapshot Tool Code Signing ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Use Azure Key Vault: $UseAzureKeyVault"
Write-Host "Validation Only: $ValidateOnly"
Write-Host ""

# Function to check if SignTool is available
function Test-SignTool {
    $signTool = Get-Command "signtool.exe" -ErrorAction SilentlyContinue
    if (-not $signTool) {
        Write-Warning "SignTool not found. Checking Windows SDK paths..."

        # Common SignTool locations
        $sdkPaths = @(
            "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe",
            "${env:ProgramFiles}\Windows Kits\10\bin\*\x64\signtool.exe",
            "${env:ProgramFiles(x86)}\Microsoft SDKs\Windows\*\bin\signtool.exe"
        )

        foreach ($sdkPath in $sdkPaths) {
            $found = Get-ChildItem -Path $sdkPath -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
            if ($found) {
                $env:PATH += ";$(Split-Path $found.FullName)"
                Write-Host "Found SignTool: $($found.FullName)" -ForegroundColor Green
                return $true
            }
        }

        Write-Error "SignTool not found. Please install Windows SDK."
        return $false
    }

    Write-Host "SignTool found: $($signTool.Source)" -ForegroundColor Green
    return $true
}

# Function to get certificate information
function Get-CertificateInfo {
    param(
        [string]$CertPath,
        [string]$Password,
        [string]$Thumbprint
    )

    if ($CertPath -and (Test-Path $CertPath)) {
        Write-Host "Using certificate file: $CertPath" -ForegroundColor Green

        if ($Password) {
            $securePassword = ConvertTo-SecureString $Password -AsPlainText -Force
            $cert = Get-PfxCertificate -FilePath $CertPath -Password $securePassword
        } else {
            $cert = Get-PfxCertificate -FilePath $CertPath
        }

        return @{
            Subject = $cert.Subject
            Thumbprint = $cert.Thumbprint
            NotAfter = $cert.NotAfter
            FilePath = $CertPath
        }
    } elseif ($Thumbprint) {
        Write-Host "Using certificate from store: $Thumbprint" -ForegroundColor Green

        $cert = Get-ChildItem -Path "Cert:\CurrentUser\My\$Thumbprint" -ErrorAction SilentlyContinue
        if (-not $cert) {
            $cert = Get-ChildItem -Path "Cert:\LocalMachine\My\$Thumbprint" -ErrorAction SilentlyContinue
        }

        if ($cert) {
            return @{
                Subject = $cert.Subject
                Thumbprint = $cert.Thumbprint
                NotAfter = $cert.NotAfter
                Store = "Certificate Store"
            }
        } else {
            Write-Warning "Certificate with thumbprint $Thumbprint not found in certificate store"
            return $null
        }
    } else {
        Write-Warning "No certificate specified"
        return $null
    }
}

# Function to sign a file
function Sign-File {
    param(
        [string]$FilePath,
        [hashtable]$CertInfo,
        [string]$Password,
        [string]$TimestampUrl
    )

    if (-not (Test-Path $FilePath)) {
        Write-Warning "File not found: $FilePath"
        return $false
    }

    Write-Host "Signing: $FilePath" -ForegroundColor Yellow

    $signArgs = @(
        "sign"
        "/v"  # Verbose
        "/fd", "SHA256"  # File digest algorithm
        "/td", "SHA256"  # Timestamp digest algorithm
    )

    # Add certificate parameters
    if ($CertInfo.FilePath) {
        $signArgs += "/f", $CertInfo.FilePath
        if ($Password) {
            $signArgs += "/p", $Password
        }
    } elseif ($CertInfo.Thumbprint) {
        $signArgs += "/sha1", $CertInfo.Thumbprint
    }

    # Add timestamp server
    if ($TimestampUrl) {
        $signArgs += "/tr", $TimestampUrl
    }

    # Add description
    $signArgs += "/d", "Directory Snapshot Tool"
    $signArgs += "/du", "https://github.com/your-repo/directory-snapshot-tool"

    # Add file to sign
    $signArgs += $FilePath

    try {
        & signtool.exe @signArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Host "Successfully signed: $FilePath" -ForegroundColor Green
            return $true
        } else {
            Write-Warning "Failed to sign: $FilePath (Exit code: $LASTEXITCODE)"
            return $false
        }
    } catch {
        Write-Warning "Error signing $FilePath : $($_.Exception.Message)"
        return $false
    }
}

# Function to verify signature
function Test-FileSignature {
    param([string]$FilePath)

    if (-not (Test-Path $FilePath)) {
        Write-Warning "File not found: $FilePath"
        return $false
    }

    try {
        $result = & signtool.exe verify /pa /v $FilePath 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Host "Signature valid: $FilePath" -ForegroundColor Green
            return $true
        } else {
            Write-Warning "Invalid signature: $FilePath"
            Write-Host $result -ForegroundColor Red
            return $false
        }
    } catch {
        Write-Warning "Error verifying $FilePath : $($_.Exception.Message)"
        return $false
    }
}

# Function to sign with Azure Key Vault
function Sign-WithAzureKeyVault {
    param(
        [string]$FilePath,
        [string]$KeyVaultUrl,
        [string]$CertName,
        [string]$TimestampUrl
    )

    # Check if AzureSignTool is available
    $azureSignTool = Get-Command "AzureSignTool.exe" -ErrorAction SilentlyContinue
    if (-not $azureSignTool) {
        Write-Error "AzureSignTool not found. Please install: dotnet tool install --global AzureSignTool"
        return $false
    }

    Write-Host "Signing with Azure Key Vault: $FilePath" -ForegroundColor Yellow

    $signArgs = @(
        "sign"
        "-kvu", $KeyVaultUrl
        "-kvc", $CertName
        "-fd", "SHA256"
        "-td", "SHA256"
        "-d", "Directory Snapshot Tool"
        "-du", "https://github.com/your-repo/directory-snapshot-tool"
    )

    if ($TimestampUrl) {
        $signArgs += "-tr", $TimestampUrl
    }

    $signArgs += $FilePath

    try {
        & AzureSignTool.exe @signArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Host "Successfully signed with Azure Key Vault: $FilePath" -ForegroundColor Green
            return $true
        } else {
            Write-Warning "Failed to sign with Azure Key Vault: $FilePath"
            return $false
        }
    } catch {
        Write-Warning "Error signing with Azure Key Vault: $($_.Exception.Message)"
        return $false
    }
}

# Function to find files to sign
function Get-FilesToSign {
    param([string]$Pattern)

    $filesToSign = @()

    if ($Pattern) {
        $filesToSign += Get-ChildItem -Path $Pattern -ErrorAction SilentlyContinue
    } else {
        # Default patterns for executable files
        $patterns = @(
            "$SolutionDir\src\**\bin\Release\**\*.exe",
            "$SolutionDir\src\**\bin\Release\**\*.dll",
            "$SolutionDir\deployment\msi\**\*.msi",
            "$SolutionDir\deployment\portable\**\*.exe"
        )

        foreach ($pattern in $patterns) {
            $filesToSign += Get-ChildItem -Path $pattern -Recurse -ErrorAction SilentlyContinue
        }
    }

    # Filter out already signed files if not forced
    $unsignedFiles = @()
    foreach ($file in $filesToSign) {
        if ($ValidateOnly -or -not (Test-FileSignature $file.FullName)) {
            $unsignedFiles += $file
        } else {
            Write-Host "Already signed: $($file.FullName)" -ForegroundColor Cyan
        }
    }

    return $unsignedFiles
}

# Main execution
try {
    # Check prerequisites
    Write-Host "Checking prerequisites..." -ForegroundColor Yellow

    if (-not (Test-SignTool)) {
        exit 1
    }

    # Get certificate information
    $certInfo = $null
    if (-not $UseAzureKeyVault) {
        $certInfo = Get-CertificateInfo -CertPath $CertificatePath -Password $CertificatePassword -Thumbprint $CertificateThumbprint

        if (-not $certInfo) {
            Write-Error "No valid certificate found. Please provide either a certificate file or thumbprint."
            exit 1
        }

        Write-Host ""
        Write-Host "Certificate Information:" -ForegroundColor Green
        Write-Host "Subject: $($certInfo.Subject)"
        Write-Host "Thumbprint: $($certInfo.Thumbprint)"
        Write-Host "Expires: $($certInfo.NotAfter)"
        if ($certInfo.FilePath) {
            Write-Host "Source: Certificate File"
        } else {
            Write-Host "Source: Certificate Store"
        }
    } else {
        if (-not $KeyVaultUrl -or -not $KeyVaultCertName) {
            Write-Error "Azure Key Vault URL and certificate name are required for Azure Key Vault signing."
            exit 1
        }

        Write-Host ""
        Write-Host "Azure Key Vault Configuration:" -ForegroundColor Green
        Write-Host "Key Vault URL: $KeyVaultUrl"
        Write-Host "Certificate Name: $KeyVaultCertName"
    }

    # Find files to sign
    Write-Host ""
    Write-Host "Finding files to sign..." -ForegroundColor Yellow

    $filesToSign = Get-FilesToSign -Pattern $FilesToSign

    if ($filesToSign.Count -eq 0) {
        Write-Host "No files found to sign." -ForegroundColor Yellow
        exit 0
    }

    Write-Host "Found $($filesToSign.Count) files to sign:" -ForegroundColor Green
    foreach ($file in $filesToSign) {
        Write-Host "  $($file.FullName)" -ForegroundColor Cyan
    }

    # Validation only mode
    if ($ValidateOnly) {
        Write-Host ""
        Write-Host "Validation mode - checking existing signatures..." -ForegroundColor Yellow

        $validCount = 0
        $invalidCount = 0

        foreach ($file in $filesToSign) {
            if (Test-FileSignature $file.FullName) {
                $validCount++
            } else {
                $invalidCount++
            }
        }

        Write-Host ""
        Write-Host "Validation Results:" -ForegroundColor Green
        Write-Host "Valid signatures: $validCount"
        Write-Host "Invalid/missing signatures: $invalidCount"

        exit 0
    }

    # Sign files
    Write-Host ""
    Write-Host "Signing files..." -ForegroundColor Yellow

    $successCount = 0
    $failureCount = 0

    foreach ($file in $filesToSign) {
        $success = $false

        if ($UseAzureKeyVault) {
            $success = Sign-WithAzureKeyVault -FilePath $file.FullName -KeyVaultUrl $KeyVaultUrl -CertName $KeyVaultCertName -TimestampUrl $TimestampServer
        } else {
            $success = Sign-File -FilePath $file.FullName -CertInfo $certInfo -Password $CertificatePassword -TimestampUrl $TimestampServer
        }

        if ($success) {
            $successCount++
        } else {
            $failureCount++
        }
    }

    # Verify all signatures
    Write-Host ""
    Write-Host "Verifying signatures..." -ForegroundColor Yellow

    $verificationFailures = 0
    foreach ($file in $filesToSign) {
        if (-not (Test-FileSignature $file.FullName)) {
            $verificationFailures++
        }
    }

    # Generate signing report
    $reportContent = @"
# Code Signing Report
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

## Summary
- Files processed: $($filesToSign.Count)
- Successfully signed: $successCount
- Failed to sign: $failureCount
- Verification failures: $verificationFailures

## Certificate Information
"@

    if ($UseAzureKeyVault) {
        $reportContent += @"
- Method: Azure Key Vault
- Key Vault URL: $KeyVaultUrl
- Certificate Name: $KeyVaultCertName
"@
    } else {
        $reportContent += @"
- Method: Local Certificate
- Subject: $($certInfo.Subject)
- Thumbprint: $($certInfo.Thumbprint)
- Expires: $($certInfo.NotAfter)
"@
    }

    $reportContent += @"

## Timestamp Server
- URL: $TimestampServer

## Files Processed
"@

    foreach ($file in $filesToSign) {
        $status = if (Test-FileSignature $file.FullName) { "✓ Signed" } else { "✗ Failed" }
        $reportContent += "`n- $status : $($file.FullName)"
    }

    $reportPath = Join-Path $ScriptDir "signing-report.md"
    $reportContent | Out-File -FilePath $reportPath -Encoding UTF8

    Write-Host ""
    Write-Host "=== Code Signing Complete ===" -ForegroundColor Green
    Write-Host "Successfully signed: $successCount/$($filesToSign.Count)"
    Write-Host "Verification failures: $verificationFailures"
    Write-Host "Report: $reportPath"

    if ($failureCount -gt 0 -or $verificationFailures -gt 0) {
        Write-Host "Some files failed to sign properly. Check the report for details." -ForegroundColor Red
        exit 1
    } else {
        Write-Host "All files signed successfully!" -ForegroundColor Green
    }

} catch {
    Write-Error "Code signing failed: $($_.Exception.Message)"
    exit 1
}