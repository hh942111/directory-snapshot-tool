# Directory Snapshot Test Suite

This directory contains comprehensive unit tests, integration tests, and performance benchmarks for the Directory Snapshot application.

## 📁 Test Structure

```
tests/
├── DirectorySnapshot.Core.Tests/              # Unit tests for core services
├── DirectorySnapshot.Infrastructure.Tests/    # Unit tests for infrastructure layer
├── DirectorySnapshot.Desktop.Tests/          # Unit tests for desktop services
├── DirectorySnapshot.IntegrationTests/       # Integration tests
├── DirectorySnapshot.PerformanceTests/       # Performance benchmarks
├── DirectorySnapshot.Tests.Common/           # Common test utilities
├── coverlet.runsettings                      # Coverage configuration
├── run-tests.ps1                            # PowerShell test runner
├── run-tests.sh                             # Bash test runner
└── README.md                                # This file
```

## 🧪 Test Categories

### Unit Tests
- **SnapshotService**: Comprehensive tests for snapshot creation, deletion, and management
- **DirectoryConfigService**: Tests for directory configuration management
- **FileOperationsService**: Tests for file operations (copy, delete, backup, etc.)
- **JsonStorageService**: Tests for JSON storage with encryption and backup support
- **GlobalHotkeyService**: Tests for global hotkey registration and handling
- **SystemTrayService**: Tests for system tray functionality

### Integration Tests
- End-to-end testing with real file system operations
- Multi-service interaction testing
- Performance testing with large file systems

### Performance Tests
- Benchmarks for file operations
- Memory usage analysis
- Scalability testing

## 🚀 Running Tests

### Prerequisites
- .NET 8.0 SDK
- Windows (for Windows-specific features like system tray and global hotkeys)

### Quick Start

#### Windows (PowerShell)
```powershell
# Run all tests
.\run-tests.ps1

# Run with coverage
.\run-tests.ps1 -Coverage -GenerateReport -OpenReport

# Run specific test category
.\run-tests.ps1 -Filter "Category=Unit"

# Run performance tests
.\run-tests.ps1 -Performance

# Verbose output
.\run-tests.ps1 -Verbose
```

#### Linux/macOS (Bash)
```bash
# Run all tests
./run-tests.sh

# Run with coverage
./run-tests.sh --coverage --generate-report --open-report

# Run specific test category
./run-tests.sh --filter "Category=Unit"

# Run performance tests
./run-tests.sh --performance

# Verbose output
./run-tests.sh --verbose
```

### Manual Test Execution

#### Run All Tests
```bash
dotnet test --configuration Release
```

#### Run Specific Test Project
```bash
dotnet test tests/DirectorySnapshot.Core.Tests --configuration Release
```

#### Run with Coverage
```bash
dotnet test --collect:"XPlat Code Coverage" --settings tests/coverlet.runsettings
```

#### Run Performance Tests
```bash
cd tests/DirectorySnapshot.PerformanceTests
dotnet run --configuration Release
```

## 📊 Code Coverage

The test suite includes comprehensive code coverage reporting using Coverlet and ReportGenerator.

### Coverage Configuration
- **Target**: All source code except test projects
- **Formats**: JSON, Cobertura, LCOV, TeamCity, OpenCover
- **Exclusions**: Generated code, test assemblies, Program classes
- **Output**: HTML reports with detailed line-by-line coverage

### Coverage Thresholds
- **Minimum Line Coverage**: 80%
- **Minimum Branch Coverage**: 75%
- **Critical Services Coverage**: 90%+ (Core services like SnapshotService, FileOperationsService)

## 🛠 Test Framework and Tools

### Testing Frameworks
- **xUnit**: Primary testing framework
- **FluentAssertions**: Readable assertions
- **Moq**: Mocking framework for dependencies

### Testing Utilities
- **Test Data Builders**: Builder pattern for creating test objects
- **Test Helpers**: Utilities for file system operations, test data creation
- **Test Fixtures**: Shared test infrastructure with automatic cleanup

### Performance Testing
- **BenchmarkDotNet**: Performance benchmarking framework
- **Memory Diagnostics**: Memory usage analysis
- **Statistical Analysis**: Performance trend analysis

## 🏗 Test Architecture

### Test Data Builders
Located in `DirectorySnapshot.Tests.Common/Builders/`, these provide a fluent API for creating test objects:

```csharp
var directoryConfig = TestDataBuilders.DirectoryConfig()
    .WithName("Test Directory")
    .WithPath(@"C:\TestPath")
    .AsActive()
    .WithIgnorePatterns("*.tmp", "*.log")
    .Build();
```

### Test Helpers
Located in `DirectorySnapshot.Tests.Common/Helpers/`, these provide utilities for:
- Creating temporary directories and files
- File system operations
- Test data generation
- Cleanup operations

### Test Fixtures
Located in `DirectorySnapshot.Tests.Common/Fixtures/`, these provide:
- Shared test infrastructure
- Automatic resource cleanup
- Test collection organization

## 🎯 Testing Best Practices

### Unit Tests
- **Isolation**: Each test is independent and can run in any order
- **Mocking**: External dependencies are mocked to ensure isolated testing
- **Coverage**: All public methods and critical code paths are tested
- **Edge Cases**: Boundary conditions, null inputs, and error scenarios are covered

### Integration Tests
- **Real Dependencies**: Tests use actual file system and services
- **Data Cleanup**: Automatic cleanup of test data and temporary files
- **Environment Isolation**: Tests use isolated temporary directories

### Performance Tests
- **Benchmarking**: Uses BenchmarkDotNet for accurate performance measurements
- **Memory Analysis**: Tracks memory usage and garbage collection
- **Scalability**: Tests performance with various data sizes

## 📈 Test Categories and Attributes

### Test Categories
- `[Fact]`: Standard unit tests
- `[Theory]`: Parameterized tests with multiple inputs
- `[Collection]`: Tests that share fixtures

### Custom Attributes
- Tests are organized by functionality and can be filtered using categories
- Performance tests are separate to avoid interfering with unit tests

## 🔧 CI/CD Integration

The test suite is designed for CI/CD integration with:
- **Exit Codes**: Proper exit codes for build pipeline integration
- **XML Reports**: TRX format for test result reporting
- **Coverage Reports**: Multiple formats for different CI systems
- **Parallel Execution**: Tests can run in parallel for faster execution

## 📝 Writing New Tests

### Unit Test Template
```csharp
[Fact]
public async Task MethodName_WithCondition_ShouldExpectedBehavior()
{
    // Arrange
    var service = new ServiceUnderTest(mockDependency.Object);
    var input = TestDataBuilders.SomeObject().Build();

    // Act
    var result = await service.MethodName(input);

    // Assert
    result.Should().NotBeNull();
    result.Success.Should().BeTrue();
    // Additional assertions...
}
```

### Integration Test Template
```csharp
[Fact]
public async Task Integration_RealScenario_ShouldWorkEndToEnd()
{
    // Arrange
    using var tempDirectory = TestHelpers.CreateTempDirectory();
    var service = new RealService(realDependencies);

    // Act
    var result = await service.ProcessRealData(tempDirectory);

    // Assert
    result.Should().BeSuccessful();
    // Verify actual file system changes...
}
```

## 🐛 Debugging Tests

### Test Output
- Use `ITestOutputHelper` for test-specific output
- Enable verbose logging for detailed diagnostics
- Use debugger breakpoints in test methods

### Common Issues
- **File Locks**: Ensure proper disposal of file handles
- **Async Tests**: Use `async/await` properly in test methods
- **Test Isolation**: Avoid shared state between tests

## 📊 Test Metrics

### Current Test Statistics
- **Total Tests**: 400+ tests across all projects
- **Unit Tests**: 300+ tests
- **Integration Tests**: 50+ tests
- **Performance Benchmarks**: 30+ benchmarks

### Coverage Goals
- **Overall Coverage**: Target 85%+
- **Core Services**: Target 95%+
- **Critical Paths**: Target 100%

## 🤝 Contributing

When adding new tests:
1. Follow the existing test patterns and naming conventions
2. Use the test data builders for creating test objects
3. Ensure proper cleanup of resources
4. Add appropriate test categories and documentation
5. Verify tests pass in both Debug and Release configurations
6. Update this README if adding new test categories or tools