# Directory Snapshot Tool (auto-sl)

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET Version](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Platform](https://img.shields.io/badge/Platform-Windows-brightgreen.svg)](https://www.microsoft.com/windows)
[![Build Status](https://img.shields.io/badge/Build-Passing-success.svg)](#)

A powerful Windows application for capturing, managing, and restoring complete directory snapshots with visual context. Perfect for developers, content creators, and anyone who needs to experiment with configurations while maintaining the ability to quickly rollback changes.

## 🌟 Features

### Core Functionality
- **📸 Visual Snapshots**: Automatically captures screenshots when saving directory states
- **⚡ Global Hotkeys**: Quick save/restore operations from anywhere in Windows
- **🔄 Version Management**: Organize and browse multiple snapshots with timestamps
- **🎯 Selective Restore**: Preview and restore specific versions with visual context
- **🛡️ Safety First**: Automatic backups before restore operations

### Advanced Capabilities
- **🚀 High Performance**: Efficiently handles large directories (100k+ files)
- **💾 Smart Storage**: Configurable cleanup policies and storage optimization
- **🔍 Search & Filter**: Find snapshots by title, date, or directory
- **📱 System Tray**: Unobtrusive background operation
- **⚙️ Highly Configurable**: Customize hotkeys, storage locations, and behaviors

## 🏗️ Architecture

The application follows a clean architecture pattern with clear separation of concerns:

```
src/
├── DirectorySnapshot.Core/          # Domain models and interfaces
├── DirectorySnapshot.Infrastructure/ # Data access and external services
├── DirectorySnapshot.UI/            # WPF user interface components
├── DirectorySnapshot.Desktop/       # Main WPF application
├── DirectorySnapshot.Hotkeys/       # Global hotkey management
└── DirectorySnapshot.App/           # Console application interface
```

## 🚀 Quick Start

### Prerequisites
- Windows 10/11 (64-bit)
- .NET 8.0 Runtime
- 500MB free disk space (minimum)

### Installation
1. Download the latest release from [Releases](../../releases)
2. Extract to your preferred location
3. Run `DirectorySnapshot.Desktop.exe`
4. Configure your first target directory

### Basic Usage
1. **Save Snapshot**: Press `Ctrl+Alt+S` → Enter title → Save
2. **Quick Save**: Press `Ctrl+Shift+S` → Automatically saved with timestamp
3. **Restore**: Press `Ctrl+Alt+R` → Select version → Restore
4. **Quick Restore**: Press `Ctrl+Shift+R` → Restore latest snapshot

## 📖 Documentation

### User Documentation
- [📋 Installation Guide](docs/user/installation-guide.md)
- [📘 User Manual](docs/user/user-manual.md)
- [❓ FAQ](docs/user/faq.md)
- [🔧 Troubleshooting](docs/user/troubleshooting.md)

### Developer Documentation
- [🏛️ Architecture Guide](docs/developer/architecture.md)
- [🛠️ Development Setup](docs/developer/development-setup.md)
- [📚 API Documentation](docs/api/index.html)
- [🤝 Contributing Guide](docs/developer/contributing.md)
- [🚀 Release Process](docs/developer/release-process.md)

### Technical Documentation
- [💻 System Requirements](docs/technical/system-requirements.md)
- [⚡ Performance Characteristics](docs/technical/performance.md)
- [🔒 Security Documentation](docs/technical/security.md)
- [🚀 Deployment Guide](docs/technical/deployment.md)

## 🎥 Video Tutorials

- [Getting Started (5 min)](docs/videos/getting-started.md)
- [Advanced Features (10 min)](docs/videos/advanced-features.md)
- [Configuration & Customization (8 min)](docs/videos/configuration.md)

## 🔧 Configuration

The application supports extensive configuration through JSON files:

```json
{
  "Hotkeys": {
    "SaveSnapshot": "Ctrl+Alt+S",
    "QuickSave": "Ctrl+Shift+S",
    "RestoreSnapshot": "Ctrl+Alt+R",
    "QuickRestore": "Ctrl+Shift+R"
  },
  "Storage": {
    "BasePath": "%AppData%\\DirectorySnapshot",
    "MaxSnapshots": 100,
    "AutoCleanup": true
  },
  "Screenshots": {
    "CaptureMode": "PrimaryMonitor",
    "ThumbnailSize": 256,
    "Quality": 85
  }
}
```

## 🤝 Contributing

We welcome contributions! Please see our [Contributing Guide](docs/developer/contributing.md) for details on:
- Code of Conduct
- Development workflow
- Pull request process
- Coding standards

## 📊 System Requirements

| Component | Minimum | Recommended |
|-----------|---------|-------------|
| OS | Windows 10 (1903) | Windows 11 |
| .NET | 8.0 Runtime | 8.0 SDK |
| RAM | 512 MB | 2 GB |
| Storage | 500 MB | 2 GB |
| CPU | Dual-core 1.5 GHz | Quad-core 2.0 GHz |

## 🐛 Known Issues

- Large directories (>500k files) may experience slower performance
- Some antivirus software may flag global hotkey registration
- Network drives are not fully supported in current version

## 📝 Changelog

See [CHANGELOG.md](CHANGELOG.md) for detailed release notes and version history.

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🆘 Support

- 📧 Email: support@directorysnapshoottool.com
- 💬 Discussions: [GitHub Discussions](../../discussions)
- 🐛 Bug Reports: [GitHub Issues](../../issues)
- 📖 Documentation: [Wiki](../../wiki)

## 🏆 Acknowledgments

- Built with [WPF](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/) and [.NET 8](https://dotnet.microsoft.com/)
- Icon design by [Icons8](https://icons8.com/)
- Inspired by version control systems and backup tools

---

**Made with ❤️ for Windows developers and power users**