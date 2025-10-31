# Directory Snapshot Tool - Deployment Infrastructure

This directory contains the complete deployment infrastructure for the Directory Snapshot Tool, providing multiple deployment methods, security configurations, monitoring capabilities, and comprehensive documentation.

## 📁 Directory Structure

```
deployment/
├── 📁 msi/                      # MSI Installer Configuration
│   ├── DirectorySnapshot.wxs    # WiX source file
│   └── build-msi.ps1           # MSI build script
├── 📁 clickonce/               # ClickOnce Deployment
│   ├── app.manifest            # Application manifest
│   ├── DirectorySnapshot.App.csproj.publish  # Publish configuration
│   └── publish-clickonce.ps1   # ClickOnce publish script
├── 📁 portable/                # Portable Distribution
│   └── create-portable.ps1     # Portable package creator
├── 📁 ci-cd/                   # CI/CD Pipeline Configuration
│   ├── azure-pipelines.yml     # Azure DevOps pipeline
│   └── version-management.ps1  # Version management script
├── 📁 security/                # Security and Code Signing
│   ├── code-signing.ps1        # Code signing script
│   └── security-scan.ps1       # Security scanning script
├── 📁 validation/              # Deployment Testing
│   ├── deployment-tests.ps1    # Comprehensive deployment tests
│   └── upgrade-tests.ps1       # Upgrade path testing
├── 📁 documentation/           # Deployment Documentation
│   ├── RELEASE_CHECKLIST.md    # Complete release checklist
│   └── DEPLOYMENT_GUIDE.md     # Comprehensive deployment guide
├── 📁 app-store/              # App Store Submission
│   └── microsoft-store-submission.md  # Microsoft Store guide
├── 📁 monitoring/             # Monitoring and Backup
│   ├── telemetry-setup.ps1    # Telemetry configuration
│   └── backup-strategy.ps1    # Backup and monitoring setup
└── 📁 scripts/               # Utility Scripts
    └── [Generated deployment scripts]
```

## 🚀 Quick Start

### 1. Build All Deployment Packages

```powershell
# Set version for all packages
$version = "1.0.0.0"

# Build MSI installer
cd deployment/msi
.\build-msi.ps1 -Version $version

# Create ClickOnce package
cd ../clickonce
.\publish-clickonce.ps1 -Version $version

# Create portable distribution
cd ../portable
.\create-portable.ps1 -Version $version
```

### 2. Set up CI/CD Pipeline

```powershell
# Configure version management
cd deployment/ci-cd
.\version-management.ps1 -UpdateFiles -Version $version

# For GitHub Actions, use the workflow file:
# .github/workflows/build-and-deploy.yml

# For Azure DevOps, use:
# deployment/ci-cd/azure-pipelines.yml
```

### 3. Configure Security

```powershell
# Set up code signing
cd deployment/security
.\code-signing.ps1 -CertificatePath "path\to\certificate.pfx" -CertificatePassword "password"

# Run security scan
.\security-scan.ps1 -ScanType all
```

### 4. Validate Deployment

```powershell
# Run comprehensive tests
cd deployment/validation
.\deployment-tests.ps1 -TestSuite all -Version $version

# Test upgrade paths
.\upgrade-tests.ps1 -OldVersion "0.9.0.0" -NewVersion $version
```

## 📦 Deployment Methods

### MSI Installer (Enterprise)
- **Use Case**: Enterprise environments, domain deployment, Group Policy
- **Features**: System-wide installation, Windows Installer technology, repair/rollback
- **Requirements**: Administrator privileges
- **Output**: `DirectorySnapshotTool-{version}.msi`

### ClickOnce (Web Deployment)
- **Use Case**: Web-based installation, automatic updates, limited privileges
- **Features**: Browser installation, auto-updates, user-level deployment
- **Requirements**: .NET 8.0 Desktop Runtime, internet connection
- **Output**: `setup.exe` and `.application` files

### Portable (Standalone)
- **Use Case**: USB deployment, isolated environments, no installation
- **Features**: Self-contained, no registry changes, multiple instances
- **Requirements**: None (includes runtime)
- **Output**: ZIP archive with portable application

## 🔧 Configuration

### Environment Variables
```powershell
# Set these environment variables for automated builds
$env:SIGNING_CERTIFICATE_PATH = "path\to\certificate.pfx"
$env:SIGNING_CERTIFICATE_PASSWORD = "secure_password"
$env:APPLICATION_INSIGHTS_KEY = "your_instrumentation_key"
$env:DEPLOYMENT_ENVIRONMENT = "production"  # or staging, development
```

### Build Configuration
```xml
<!-- Project file settings for deployment -->
<PropertyGroup>
  <Version>1.0.0.0</Version>
  <AssemblyVersion>1.0.0.0</AssemblyVersion>
  <FileVersion>1.0.0.0</FileVersion>
  <Configuration>Release</Configuration>
  <Platform>Any CPU</Platform>
</PropertyGroup>
```

## 🔐 Security Features

### Code Signing
- Digital signatures for all executables and packages
- Support for both file-based certificates and Azure Key Vault
- Automatic timestamp server integration
- Signature validation and verification

### Security Scanning
- Dependency vulnerability scanning
- Static code analysis for security issues
- Binary analysis and entropy checking
- Automated security report generation

### Privacy Compliance
- GDPR and CCPA compliance measures
- User consent management
- Data anonymization and encryption
- Privacy policy integration

## 📊 Monitoring and Telemetry

### Application Insights Integration
```json
{
  "TelemetryProvider": "ApplicationInsights",
  "InstrumentationKey": "your_key_here",
  "Features": {
    "CrashReporting": true,
    "UsageTracking": true,
    "PerformanceTracking": true
  }
}
```

### Custom Monitoring
```powershell
# Set up local monitoring
cd deployment/monitoring
.\monitoring.ps1 -MonitoringMode local -CheckIntervalMinutes 5
```

### Backup Strategy
```powershell
# Configure automated backups
.\backup-strategy.ps1 -BackupLocation "D:\Backups\DirectorySnapshotTool" -SetupScheduledTasks
```

## 🧪 Testing Strategy

### Automated Testing
- Unit tests for all deployment scripts
- Integration tests for installation processes
- Upgrade path validation
- Cross-platform compatibility testing

### Manual Testing Checklist
- [ ] Fresh installation on clean system
- [ ] Upgrade from previous version
- [ ] Uninstallation cleanup verification
- [ ] Multiple deployment method compatibility
- [ ] Security scanning and validation

## 📚 Documentation

### User Documentation
- [Deployment Guide](documentation/DEPLOYMENT_GUIDE.md) - Comprehensive deployment instructions
- [Release Checklist](documentation/RELEASE_CHECKLIST.md) - Complete release validation checklist

### Developer Documentation
- [Microsoft Store Submission](app-store/microsoft-store-submission.md) - App store publication guide
- CI/CD pipeline configuration and usage
- Security best practices and implementation

## 🔄 Release Process

### 1. Pre-Release (Development)
```powershell
# Update version numbers
.\version-management.ps1 -VersionType minor -UpdateFiles -CommitChanges

# Run security scans
.\security-scan.ps1 -ScanType all -FailOnVulnerabilities

# Build and test all packages
.\deployment-tests.ps1 -TestSuite all
```

### 2. Release (Production)
```powershell
# Sign all packages
.\code-signing.ps1 -CertificatePath $env:SIGNING_CERTIFICATE_PATH

# Upload to distribution channels
# (Manual or automated via CI/CD)

# Monitor deployment health
.\monitoring.ps1 -EnableDashboard
```

### 3. Post-Release
```powershell
# Backup release artifacts
.\backup-strategy.ps1 -BackupLocation "D:\Archives\Release_$version"

# Monitor for issues
# Review telemetry data
# Prepare hotfixes if necessary
```

## 🛠️ Troubleshooting

### Common Issues

#### Build Failures
```powershell
# Clean build environment
dotnet clean
Remove-Item bin,obj -Recurse -Force -ErrorAction SilentlyContinue

# Rebuild with verbose logging
dotnet build --verbosity detailed
```

#### Signing Issues
```powershell
# Verify certificate
Get-PfxCertificate -FilePath "certificate.pfx"

# Check certificate store
Get-ChildItem -Path "Cert:\CurrentUser\My\"
```

#### Deployment Test Failures
```powershell
# Run tests with detailed output
.\deployment-tests.ps1 -TestSuite msi -OutputPath "detailed-results"

# Check installation logs
Get-Content "C:\Windows\Logs\DirectorySnapshot\install.log"
```

### Support Resources
- Check the comprehensive [Deployment Guide](documentation/DEPLOYMENT_GUIDE.md)
- Review the [Release Checklist](documentation/RELEASE_CHECKLIST.md)
- Examine CI/CD pipeline logs
- Contact the development team for assistance

## 🔗 Related Resources

- [Main Project README](../README.md)
- [Development Setup Guide](../docs/DEVELOPMENT.md)
- [User Documentation](../docs/USER_GUIDE.md)
- [API Documentation](../docs/API.md)

## 🤝 Contributing

When contributing to the deployment infrastructure:

1. Test all changes in a staging environment
2. Update documentation for any new features
3. Ensure backward compatibility with existing deployments
4. Follow the established PowerShell coding standards
5. Add appropriate error handling and logging

## 📄 License

This deployment infrastructure is part of the Directory Snapshot Tool project and follows the same licensing terms as the main application.

---

For questions or support regarding deployment, please contact the development team or consult the comprehensive documentation provided in this directory.