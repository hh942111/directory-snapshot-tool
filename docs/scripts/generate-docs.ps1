# Documentation Generation Script
# This script automates documentation generation and maintenance

param(
    [string]$Action = "all",
    [string]$OutputPath = "docs/generated",
    [switch]$Verbose,
    [switch]$Force
)

# Script configuration
$ErrorActionPreference = "Stop"
$ScriptPath = Split-Path -Parent $MyInvocation.MyCommand.Definition
$RootPath = Split-Path -Parent (Split-Path -Parent $ScriptPath)

# Logging function
function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $logMessage = "[$timestamp] [$Level] $Message"
    Write-Host $logMessage
    if ($Verbose) {
        Add-Content -Path "$OutputPath/generation.log" -Value $logMessage
    }
}

# Initialize output directory
function Initialize-OutputDirectory {
    Write-Log "Initializing output directory: $OutputPath"

    if (Test-Path $OutputPath) {
        if ($Force) {
            Remove-Item $OutputPath -Recurse -Force
            Write-Log "Cleaned existing output directory"
        }
    }

    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
    Write-Log "Output directory ready"
}

# Generate API documentation from XML comments
function Generate-ApiDocumentation {
    Write-Log "Generating API documentation..."

    $xmlFiles = Get-ChildItem -Path "$RootPath/src" -Recurse -Filter "*.xml" | Where-Object {
        $_.FullName -notmatch "\\obj\\" -and $_.FullName -notmatch "\\bin\\"
    }

    $apiDocsPath = "$OutputPath/api"
    New-Item -ItemType Directory -Path $apiDocsPath -Force | Out-Null

    foreach ($xmlFile in $xmlFiles) {
        Write-Log "Processing XML documentation: $($xmlFile.Name)"

        # Convert XML to markdown (simplified example)
        $projectName = [System.IO.Path]::GetFileNameWithoutExtension($xmlFile.Name)
        $markdownPath = "$apiDocsPath/$projectName.md"

        # This would typically use a tool like DocFX or custom XML parsing
        # For now, create a placeholder
        $content = @"
# $projectName API Documentation

> Generated from XML documentation on $(Get-Date)

This document contains the API reference for $projectName.

For complete API documentation, see the [main API documentation](../api/index.html).

## Namespaces

(This would be populated by parsing the XML documentation file)

## Classes

(This would contain class documentation extracted from XML)

## Methods

(This would contain method documentation with parameters and examples)
"@

        Set-Content -Path $markdownPath -Value $content
        Write-Log "Generated API documentation: $markdownPath"
    }

    Write-Log "API documentation generation completed"
}

# Generate project statistics
function Generate-ProjectStatistics {
    Write-Log "Generating project statistics..."

    $statsPath = "$OutputPath/statistics.md"

    # Count files by type
    $csharpFiles = (Get-ChildItem -Path "$RootPath/src" -Recurse -Filter "*.cs" | Where-Object {
        $_.FullName -notmatch "\\obj\\" -and $_.FullName -notmatch "\\bin\\"
    }).Count

    $xamlFiles = (Get-ChildItem -Path "$RootPath/src" -Recurse -Filter "*.xaml").Count
    $testFiles = (Get-ChildItem -Path "$RootPath/tests" -Recurse -Filter "*.cs").Count
    $docFiles = (Get-ChildItem -Path "$RootPath/docs" -Recurse -Filter "*.md").Count

    # Calculate lines of code
    $codeFiles = Get-ChildItem -Path "$RootPath/src" -Recurse -Filter "*.cs" | Where-Object {
        $_.FullName -notmatch "\\obj\\" -and $_.FullName -notmatch "\\bin\\"
    }

    $totalLines = 0
    $codeLines = 0
    $commentLines = 0

    foreach ($file in $codeFiles) {
        $content = Get-Content $file.FullName
        $totalLines += $content.Count

        foreach ($line in $content) {
            $trimmedLine = $line.Trim()
            if ($trimmedLine.StartsWith("//") -or $trimmedLine.StartsWith("/*") -or $trimmedLine.StartsWith("*")) {
                $commentLines++
            } elseif (-not [string]::IsNullOrWhiteSpace($trimmedLine)) {
                $codeLines++
            }
        }
    }

    $statistics = @"
# Project Statistics

> Generated on $(Get-Date)

## File Count
- C# Source Files: $csharpFiles
- XAML Files: $xamlFiles
- Test Files: $testFiles
- Documentation Files: $docFiles

## Code Metrics
- Total Lines: $totalLines
- Code Lines: $codeLines
- Comment Lines: $commentLines
- Comment Ratio: $([math]::Round($commentLines / $totalLines * 100, 2))%

## Project Structure
``````
src/
├── DirectorySnapshot.Core/         # Core business logic
├── DirectorySnapshot.Infrastructure/ # Data access and services
├── DirectorySnapshot.UI/            # User interface components
├── DirectorySnapshot.Desktop/       # Main WPF application
├── DirectorySnapshot.Hotkeys/       # Global hotkey management
└── DirectorySnapshot.App/           # Console application

tests/
├── DirectorySnapshot.Core.Tests/     # Unit tests for core
├── DirectorySnapshot.Integration.Tests/ # Integration tests
└── DirectorySnapshot.UI.Tests/       # UI tests

docs/
├── user/                           # User documentation
├── developer/                      # Developer documentation
├── technical/                      # Technical documentation
├── api/                           # API documentation
└── videos/                        # Video tutorial scripts
``````

## Dependencies
(This would list NuGet packages and their versions)

## Recent Activity
(This would show recent commits, releases, and contributions)
"@

    Set-Content -Path $statsPath -Value $statistics
    Write-Log "Project statistics generated: $statsPath"
}

# Generate documentation index
function Generate-DocumentationIndex {
    Write-Log "Generating documentation index..."

    $indexPath = "$OutputPath/index.md"

    # Scan for all documentation files
    $userDocs = Get-ChildItem -Path "$RootPath/docs/user" -Filter "*.md" | Sort-Object Name
    $devDocs = Get-ChildItem -Path "$RootPath/docs/developer" -Filter "*.md" | Sort-Object Name
    $techDocs = Get-ChildItem -Path "$RootPath/docs/technical" -Filter "*.md" | Sort-Object Name

    $index = @"
# Documentation Index

> Complete documentation for Directory Snapshot Tool
> Generated on $(Get-Date)

## User Documentation
"@

    foreach ($doc in $userDocs) {
        $title = (Get-Content $doc.FullName -First 1) -replace "^# ", ""
        $relativePath = $doc.FullName.Replace($RootPath, "").Replace("\", "/")
        $index += "`n- [$title]($relativePath)"
    }

    $index += "`n`n## Developer Documentation"

    foreach ($doc in $devDocs) {
        $title = (Get-Content $doc.FullName -First 1) -replace "^# ", ""
        $relativePath = $doc.FullName.Replace($RootPath, "").Replace("\", "/")
        $index += "`n- [$title]($relativePath)"
    }

    $index += "`n`n## Technical Documentation"

    foreach ($doc in $techDocs) {
        $title = (Get-Content $doc.FullName -First 1) -replace "^# ", ""
        $relativePath = $doc.FullName.Replace($RootPath, "").Replace("\", "/")
        $index += "`n- [$title]($relativePath)"
    }

    $index += @"

## API Documentation
- [Complete API Reference](../api/index.html)
- [Core Interfaces](api/DirectorySnapshot.Core.md)
- [Infrastructure Services](api/DirectorySnapshot.Infrastructure.md)

## Video Tutorials
- [Getting Started (5 min)](../videos/getting-started.md)
- [Advanced Features (10 min)](../videos/advanced-features.md)
- [Configuration Guide (8 min)](../videos/configuration.md)

## Quick Links
- [Installation Guide](../user/installation-guide.md)
- [User Manual](../user/user-manual.md)
- [FAQ](../user/faq.md)
- [Troubleshooting](../user/troubleshooting.md)
- [Contributing Guide](../developer/contributing.md)
- [Architecture Overview](../developer/architecture.md)

## Project Information
- [Changelog](../../CHANGELOG.md)
- [License](../../LICENSE)
- [Project Statistics](statistics.md)
"@

    Set-Content -Path $indexPath -Value $index
    Write-Log "Documentation index generated: $indexPath"
}

# Validate documentation links
function Validate-DocumentationLinks {
    Write-Log "Validating documentation links..."

    $docFiles = Get-ChildItem -Path "$RootPath/docs" -Recurse -Filter "*.md"
    $brokenLinks = @()

    foreach ($file in $docFiles) {
        $content = Get-Content $file.FullName -Raw
        $links = [regex]::Matches($content, '\[([^\]]+)\]\(([^)]+)\)')

        foreach ($link in $links) {
            $linkPath = $link.Groups[2].Value

            # Skip external links
            if ($linkPath.StartsWith("http")) { continue }

            # Resolve relative path
            $fullPath = Join-Path (Split-Path $file.FullName) $linkPath
            $fullPath = [System.IO.Path]::GetFullPath($fullPath)

            if (-not (Test-Path $fullPath)) {
                $brokenLinks += @{
                    File = $file.FullName.Replace($RootPath, "")
                    Link = $linkPath
                    Text = $link.Groups[1].Value
                }
            }
        }
    }

    if ($brokenLinks.Count -gt 0) {
        Write-Log "Found $($brokenLinks.Count) broken links" "WARN"

        $reportPath = "$OutputPath/broken-links.md"
        $report = "# Broken Links Report`n`nGenerated on $(Get-Date)`n`n"

        foreach ($link in $brokenLinks) {
            $report += "- **File**: $($link.File)`n"
            $report += "  **Link**: $($link.Link)`n"
            $report += "  **Text**: $($link.Text)`n`n"
        }

        Set-Content -Path $reportPath -Value $report
        Write-Log "Broken links report saved: $reportPath"
    } else {
        Write-Log "No broken links found"
    }
}

# Generate table of contents for large files
function Generate-TableOfContents {
    param([string]$FilePath)

    $content = Get-Content $FilePath -Raw
    $headers = [regex]::Matches($content, '^#{1,6}\s+(.+)$', [System.Text.RegularExpressions.RegexOptions]::Multiline)

    $toc = ""
    foreach ($header in $headers) {
        $level = ($header.Value -split ' ')[0].Length - 1
        $title = $header.Groups[1].Value.Trim()
        $anchor = $title.ToLower() -replace '[^a-z0-9\s]', '' -replace '\s+', '-'

        $indent = "  " * $level
        $toc += "$indent- [$title](#$anchor)`n"
    }

    return $toc
}

# Update README with generated content
function Update-ReadmeFile {
    Write-Log "Updating README with generated content..."

    $readmePath = "$RootPath/README.md"
    if (-not (Test-Path $readmePath)) {
        Write-Log "README.md not found, skipping update" "WARN"
        return
    }

    # Add documentation statistics to README
    $stats = Get-Content "$OutputPath/statistics.md" -Raw

    # This would update specific sections of README with generated content
    Write-Log "README update completed"
}

# Main execution
function Main {
    Write-Log "Starting documentation generation with action: $Action"

    Initialize-OutputDirectory

    switch ($Action.ToLower()) {
        "api" {
            Generate-ApiDocumentation
        }
        "stats" {
            Generate-ProjectStatistics
        }
        "index" {
            Generate-DocumentationIndex
        }
        "validate" {
            Validate-DocumentationLinks
        }
        "readme" {
            Update-ReadmeFile
        }
        "all" {
            Generate-ApiDocumentation
            Generate-ProjectStatistics
            Generate-DocumentationIndex
            Validate-DocumentationLinks
            Update-ReadmeFile
        }
        default {
            Write-Log "Unknown action: $Action" "ERROR"
            Write-Host "Available actions: api, stats, index, validate, readme, all"
            exit 1
        }
    }

    Write-Log "Documentation generation completed successfully"
}

# Execute main function
try {
    Main
} catch {
    Write-Log "Error: $($_.Exception.Message)" "ERROR"
    exit 1
}