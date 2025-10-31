# Development Environment Setup Guide

## Table of Contents
1. [Prerequisites](#prerequisites)
2. [Development Tools](#development-tools)
3. [Environment Setup](#environment-setup)
4. [Building the Project](#building-the-project)
5. [Running Tests](#running-tests)
6. [Debugging](#debugging)
7. [Code Quality](#code-quality)
8. [Development Workflow](#development-workflow)
9. [Troubleshooting](#troubleshooting)

## Prerequisites

### System Requirements
- **Operating System**: Windows 10 (1903+) or Windows 11
- **Architecture**: x64 (64-bit)
- **Memory**: 8 GB RAM minimum, 16 GB recommended
- **Storage**: 10 GB free space for development environment
- **Network**: Internet connection for downloading packages and tools

### Required Software

#### 1. .NET 8.0 SDK
```bash
# Download from: https://dotnet.microsoft.com/download/dotnet/8.0
# Verify installation:
dotnet --version
# Should display: 8.0.x or later
```

#### 2. Git
```bash
# Download from: https://git-scm.com/
# Verify installation:
git --version
# Should display: git version 2.x.x or later
```

## Development Tools

### Primary IDE Options

#### Option 1: Visual Studio 2022 (Recommended)
```
Download: Visual Studio Community/Professional/Enterprise 2022
Required Workloads:
├── .NET desktop development
├── Universal Windows Platform development (optional)
└── Game development with Unity (optional)

Required Individual Components:
├── .NET 8.0 Runtime
├── .NET 8.0 SDK
├── NuGet package manager
├── Git for Windows
└── Windows 10/11 SDK (latest version)
```

**Setup Steps:**
1. Download Visual Studio 2022 from [visualstudio.microsoft.com](https://visualstudio.microsoft.com/)
2. Run installer and select workloads above
3. Complete installation and restart if required
4. Launch Visual Studio and verify .NET 8.0 is available

#### Option 2: Visual Studio Code
```
Required Extensions:
├── C# Dev Kit (ms-dotnettools.csdevkit)
├── .NET Extension Pack (ms-dotnettools.vscode-dotnet-pack)
├── GitLens (eamodio.gitlens)
├── XML Tools (dotjoshjohnson.xml)
└── PowerShell (ms-vscode.powershell)
```

**Setup Steps:**
1. Download VS Code from [code.visualstudio.com](https://code.visualstudio.com/)
2. Install required extensions from marketplace
3. Configure C# settings for optimal experience
4. Install .NET 8.0 SDK if not already installed

#### Option 3: JetBrains Rider
```
Requirements:
├── JetBrains Rider 2023.3 or later
├── .NET 8.0 SDK
└── Git integration
```

### Additional Development Tools

#### Package Management
```bash
# NuGet CLI (optional, included in SDK)
dotnet tool install -g nuget

# PowerShell PackageManagement
Install-Module -Name PackageManagement -Force
```

#### Database Tools
```bash
# SQLite Browser (for local database inspection)
# Download from: https://sqlitebrowser.org/

# SQL Server Management Studio (if using SQL Server)
# Download from: Microsoft SSMS download page
```

#### Design Tools
```bash
# Figma (for UI design)
# Sketch (macOS only)
# Adobe XD (for mockups)
```

## Environment Setup

### 1. Clone Repository
```bash
# Clone the repository
git clone https://github.com/yourusername/auto-sl.git
cd auto-sl

# Set up git configuration (if not already done)
git config user.name "Your Name"
git config user.email "your.email@example.com"
```

### 2. Environment Configuration

#### Development Environment Variables
Create a `.env` file in the project root (this file is git-ignored):

```env
# Development Environment Configuration
ASPNETCORE_ENVIRONMENT=Development
DOTNET_ENVIRONMENT=Development

# Logging Configuration
SERILOG_MINIMUM_LEVEL=Debug
SERILOG_WRITE_TO=Console

# Development Database (if using)
CONNECTION_STRING=Data Source=dev_database.db

# Screenshot Storage Path (for development)
SCREENSHOT_STORAGE_PATH=C:\dev\auto-sl\dev-screenshots

# Enable Development Features
ENABLE_DEBUG_FEATURES=true
ENABLE_PERFORMANCE_MONITORING=true
```

#### PowerShell Execution Policy
```powershell
# Allow script execution for development
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

### 3. Package Restoration
```bash
# Restore all NuGet packages
dotnet restore

# Alternatively, restore specific project
dotnet restore src/DirectorySnapshot.Desktop/DirectorySnapshot.Desktop.csproj
```

### 4. Configuration Files

#### Development Configuration
Create `appsettings.Development.json` (if not exists):

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft": "Information",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "Application": {
    "EnableDebugFeatures": true,
    "LogPerformanceMetrics": true,
    "UseInMemoryDatabase": true
  },
  "Storage": {
    "BasePath": "C:\\dev\\auto-sl\\dev-data",
    "EnableCompression": false,
    "MaxSnapshots": 10
  },
  "Screenshots": {
    "Quality": 95,
    "ThumbnailSize": 256,
    "Format": "PNG"
  }
}
```

#### User Secrets (for sensitive data)
```bash
# Initialize user secrets
dotnet user-secrets init --project src/DirectorySnapshot.Desktop

# Add development secrets
dotnet user-secrets set "ApiKeys:DevelopmentKey" "dev-api-key-here"
dotnet user-secrets set "ConnectionStrings:DevDatabase" "your-dev-connection-string"
```

## Building the Project

### Command Line Build

#### Build All Projects
```bash
# Build entire solution
dotnet build

# Build specific configuration
dotnet build --configuration Debug
dotnet build --configuration Release

# Build with verbose output
dotnet build --verbosity detailed
```

#### Build Specific Projects
```bash
# Build core library
dotnet build src/DirectorySnapshot.Core/DirectorySnapshot.Core.csproj

# Build desktop application
dotnet build src/DirectorySnapshot.Desktop/DirectorySnapshot.Desktop.csproj

# Build with specific target framework
dotnet build --framework net8.0-windows
```

#### Clean and Rebuild
```bash
# Clean solution
dotnet clean

# Clean and rebuild
dotnet clean && dotnet build
```

### Visual Studio Build

#### Using GUI
1. Open `DirectorySnapshotTool.sln` in Visual Studio
2. Select build configuration (Debug/Release)
3. Use `Build > Build Solution` (Ctrl+Shift+B)
4. Check Output window for build results

#### Build Configurations
```
Debug Configuration:
├── Full debugging symbols
├── No optimizations
├── Detailed logging enabled
└── Development features enabled

Release Configuration:
├── Optimized code
├── Minimal debug symbols
├── Production logging
└── Performance optimizations
```

### MSBuild Advanced Options

#### Custom Build Targets
```bash
# Build with custom properties
dotnet build -p:Configuration=Debug -p:Platform="Any CPU"

# Build with version override
dotnet build -p:AssemblyVersion=1.0.0.0 -p:FileVersion=1.0.0.0

# Build for specific runtime
dotnet build --runtime win-x64 --self-contained
```

## Running Tests

### Unit Tests

#### Run All Tests
```bash
# Run all tests
dotnet test

# Run tests with detailed output
dotnet test --verbosity detailed

# Run tests and collect coverage
dotnet test --collect:"XPlat Code Coverage"
```

#### Run Specific Test Projects
```bash
# Run core tests only
dotnet test tests/DirectorySnapshot.Core.Tests/

# Run integration tests
dotnet test tests/DirectorySnapshot.Integration.Tests/

# Run UI tests
dotnet test tests/DirectorySnapshot.UI.Tests/
```

#### Filter Tests
```bash
# Run tests by category
dotnet test --filter "Category=Unit"
dotnet test --filter "Category=Integration"

# Run tests by name pattern
dotnet test --filter "Name~Snapshot"

# Run specific test method
dotnet test --filter "FullyQualifiedName~CreateSnapshotAsyncTest"
```

### Test Coverage

#### Generate Coverage Reports
```bash
# Install coverage tools
dotnet tool install -g dotnet-reportgenerator-globaltool

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults

# Generate HTML report
reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./TestResults/CoverageReport" -reporttypes:Html
```

#### View Coverage in Visual Studio
1. Test > Analyze Code Coverage for All Tests
2. View results in Code Coverage Results window
3. Examine line-by-line coverage in code editor

### Integration Tests

#### Database Tests
```bash
# Run with test database
dotnet test --filter "Category=Database" --logger "console;verbosity=detailed"
```

#### File System Tests
```bash
# Run with temporary directories
dotnet test --filter "Category=FileSystem" --logger "trx;LogFileName=filesystem-tests.trx"
```

## Debugging

### Visual Studio Debugging

#### Debug Configuration
1. Set DirectorySnapshot.Desktop as startup project
2. Configure launch settings in `Properties/launchSettings.json`:

```json
{
  "profiles": {
    "DirectorySnapshot.Desktop": {
      "commandName": "Project",
      "commandLineArgs": "--debug --loglevel Debug",
      "workingDirectory": "C:\\dev\\auto-sl\\src\\DirectorySnapshot.Desktop"
    },
    "DirectorySnapshot.Desktop (Minimized)": {
      "commandName": "Project",
      "commandLineArgs": "--minimized --debug",
      "workingDirectory": "C:\\dev\\auto-sl\\src\\DirectorySnapshot.Desktop"
    }
  }
}
```

#### Debugging Features
- Set breakpoints in code editor
- Use conditional breakpoints for specific scenarios
- Watch variables and expressions
- Step through code execution
- Examine call stack and memory usage

### Console Application Debugging

#### Debug Console App
```bash
# Debug console version
cd src/DirectorySnapshot.App
dotnet run --debug

# Debug with specific arguments
dotnet run --debug -- create-snapshot "C:\temp\test" --title "Test Snapshot"
```

### Advanced Debugging

#### Memory Debugging
```bash
# Install memory profiling tools
dotnet tool install -g dotnet-dump
dotnet tool install -g dotnet-counters

# Monitor memory usage
dotnet-counters monitor --process-id [PID] --counters System.Runtime
```

#### Performance Debugging
```bash
# Install performance tools
dotnet tool install -g dotnet-trace

# Collect performance trace
dotnet-trace collect --process-id [PID] --duration 00:00:30
```

## Code Quality

### Code Analysis

#### Enable Static Analysis
```xml
<!-- In Directory.Build.props -->
<PropertyGroup>
  <EnableNETAnalyzers>true</EnableNETAnalyzers>
  <AnalysisLevel>latest-all</AnalysisLevel>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  <WarningsAsErrors />
  <WarningsNotAsErrors>CS1591</WarningsNotAsErrors>
</PropertyGroup>
```

#### StyleCop Configuration
Create `stylecop.json` in each project:

```json
{
  "$schema": "https://raw.githubusercontent.com/DotNetAnalyzers/StyleCopAnalyzers/master/StyleCop.Analyzers/StyleCop.Analyzers/Settings/stylecop.schema.json",
  "settings": {
    "documentationRules": {
      "companyName": "DirectorySnapshotTool",
      "copyrightText": "Copyright (c) {companyName}. All rights reserved."
    },
    "namingRules": {
      "allowCommonHungarianPrefixes": false,
      "allowedHungarianPrefixes": []
    }
  }
}
```

#### Run Code Analysis
```bash
# Run analysis on entire solution
dotnet build --verbosity normal

# Run analysis with detailed output
msbuild /p:RunAnalyzersDuringBuild=true /p:RunCodeAnalysis=true

# Generate analysis report
dotnet build --verbosity detailed > analysis-report.txt
```

### Code Formatting

#### EditorConfig
The project includes `.editorconfig` with formatting rules:

```ini
root = true

[*]
charset = utf-8
end_of_line = crlf
insert_final_newline = true
indent_style = space
indent_size = 4
trim_trailing_whitespace = true

[*.{cs,vb}]
dotnet_analyzer_diagnostic.category-style.severity = warning
dotnet_analyzer_diagnostic.category-maintainability.severity = warning
```

#### Format Code
```bash
# Format entire solution
dotnet format

# Format specific project
dotnet format src/DirectorySnapshot.Core/DirectorySnapshot.Core.csproj

# Verify formatting without changes
dotnet format --verify-no-changes
```

## Development Workflow

### Git Workflow

#### Branch Strategy
```bash
# Create feature branch
git checkout -b feature/new-feature-name

# Create bugfix branch
git checkout -b bugfix/issue-description

# Create hotfix branch
git checkout -b hotfix/critical-fix
```

#### Commit Guidelines
```bash
# Commit message format
git commit -m "type(scope): description

Detailed explanation of changes

Fixes #123"

# Examples:
git commit -m "feat(snapshot): add quick restore functionality"
git commit -m "fix(hotkey): resolve conflict detection issue"
git commit -m "docs(api): update method documentation"
```

### Pre-commit Hooks

#### Install Hooks
```bash
# Install pre-commit framework
pip install pre-commit

# Install hooks from .pre-commit-config.yaml
pre-commit install
```

#### Hook Configuration
Create `.pre-commit-config.yaml`:

```yaml
repos:
  - repo: local
    hooks:
      - id: dotnet-format
        name: dotnet format
        entry: dotnet format --include
        language: system
        files: \.cs$
      - id: dotnet-test
        name: dotnet test
        entry: dotnet test
        language: system
        files: \.cs$
        pass_filenames: false
```

### Development Scripts

#### PowerShell Scripts
Create development helper scripts in `scripts/` directory:

```powershell
# scripts/dev-setup.ps1
Write-Host "Setting up development environment..."

# Restore packages
dotnet restore

# Build solution
dotnet build

# Run tests
dotnet test

Write-Host "Development environment ready!"
```

```powershell
# scripts/run-dev.ps1
param(
    [string]$Configuration = "Debug",
    [switch]$Watch
)

if ($Watch) {
    dotnet watch run --project src/DirectorySnapshot.Desktop --configuration $Configuration
} else {
    dotnet run --project src/DirectorySnapshot.Desktop --configuration $Configuration
}
```

## Troubleshooting

### Common Issues

#### Build Errors

**Issue**: "The reference assemblies for framework '.NET 8.0' were not found"
```bash
# Solution: Install .NET 8.0 SDK
# Download from: https://dotnet.microsoft.com/download/dotnet/8.0
```

**Issue**: "Package restore failed"
```bash
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore packages
dotnet restore --force
```

**Issue**: "CS0234: The type or namespace name does not exist"
```bash
# Check project references
dotnet list reference

# Add missing reference
dotnet add reference ../DirectorySnapshot.Core/DirectorySnapshot.Core.csproj
```

#### Runtime Errors

**Issue**: "System.PlatformNotSupportedException"
```bash
# Ensure targeting Windows platform
<TargetFramework>net8.0-windows</TargetFramework>
<UseWPF>true</UseWPF>
```

**Issue**: "Could not load file or assembly"
```bash
# Check target framework compatibility
dotnet --info

# Verify package versions
dotnet list package --outdated
```

#### Development Environment

**Issue**: "Visual Studio can't find .NET 8.0"
1. Restart Visual Studio
2. Check Visual Studio Installer for updates
3. Repair Visual Studio installation
4. Manually install .NET 8.0 SDK

**Issue**: "Git authentication fails"
```bash
# Configure Git credentials
git config --global credential.helper manager-core

# Use Personal Access Token for HTTPS
git remote set-url origin https://[token]@github.com/username/repo.git
```

### Performance Issues

#### Slow Build Times
```bash
# Use parallel builds
dotnet build --property:MaxCpuCount=0

# Enable build acceleration
<UseSharedCompilation>true</UseSharedCompilation>
<BuildInParallel>true</BuildInParallel>
```

#### Memory Issues
```bash
# Increase heap size for large solutions
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
set DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false
```

### Getting Help

#### Documentation
- [.NET Documentation](https://docs.microsoft.com/en-us/dotnet/)
- [WPF Documentation](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)
- [Visual Studio Documentation](https://docs.microsoft.com/en-us/visualstudio/)

#### Community Support
- [Stack Overflow](https://stackoverflow.com/questions/tagged/.net)
- [GitHub Discussions](../../discussions)
- [.NET Community Discord](https://discord.gg/dotnet)

#### Project Support
- Create issue in [GitHub Issues](../../issues)
- Contact development team
- Check [Troubleshooting Guide](../user/troubleshooting.md)

---

**Ready to contribute?** See our [Contributing Guide](contributing.md) for development workflow and coding standards.