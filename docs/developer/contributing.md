# Contributing Guide

Thank you for your interest in contributing to Directory Snapshot Tool! This guide will help you understand our development process and how to submit quality contributions.

## Table of Contents
1. [Code of Conduct](#code-of-conduct)
2. [Getting Started](#getting-started)
3. [Development Workflow](#development-workflow)
4. [Coding Standards](#coding-standards)
5. [Submitting Changes](#submitting-changes)
6. [Review Process](#review-process)
7. [Community Guidelines](#community-guidelines)

## Code of Conduct

### Our Pledge
We are committed to providing a welcoming and inspiring community for all contributors regardless of age, body size, disability, ethnicity, gender identity and expression, level of experience, nationality, personal appearance, race, religion, or sexual identity and orientation.

### Expected Behavior
- Use welcoming and inclusive language
- Be respectful of differing viewpoints and experiences
- Gracefully accept constructive criticism
- Focus on what is best for the community
- Show empathy towards other community members

### Unacceptable Behavior
- Trolling, insulting/derogatory comments, and personal attacks
- Public or private harassment
- Publishing others' private information without permission
- Other conduct which could reasonably be considered inappropriate

### Enforcement
Instances of abusive behavior may be reported to the project maintainers at [maintainer-email]. All complaints will be reviewed and investigated promptly and fairly.

## Getting Started

### Prerequisites
Before contributing, ensure you have:
- Completed [Development Environment Setup](development-setup.md)
- Read the [Architecture Documentation](architecture.md)
- Familiarized yourself with the [User Manual](../user/user-manual.md)

### Types of Contributions

#### 🐛 Bug Reports
Help us improve by reporting bugs:
- Use the bug report template
- Include reproduction steps
- Provide system information
- Add relevant logs and screenshots

#### 💡 Feature Requests
Suggest new features or improvements:
- Use the feature request template
- Explain the use case and benefits
- Consider implementation complexity
- Discuss alternatives

#### 📖 Documentation
Improve documentation:
- Fix typos and grammar
- Add missing information
- Create tutorials and examples
- Translate to other languages

#### 🔧 Code Contributions
Submit code improvements:
- Bug fixes
- New features
- Performance optimizations
- Refactoring and cleanup

## Development Workflow

### 1. Fork and Clone
```bash
# Fork the repository on GitHub
# Clone your fork
git clone https://github.com/yourusername/auto-sl.git
cd auto-sl

# Add upstream remote
git remote add upstream https://github.com/originalowner/auto-sl.git
```

### 2. Create Feature Branch
```bash
# Create and switch to feature branch
git checkout -b feature/your-feature-name

# Branch naming conventions:
# feature/add-new-hotkey-system
# bugfix/fix-snapshot-corruption
# docs/update-api-documentation
# refactor/improve-error-handling
```

### 3. Make Changes
```bash
# Make your changes
# Follow coding standards (see below)
# Add/update tests
# Update documentation

# Run tests locally
dotnet test

# Format code
dotnet format
```

### 4. Commit Changes
```bash
# Stage changes
git add .

# Commit with conventional commit format
git commit -m "feat(snapshot): add automatic backup before restore

- Implement backup service interface
- Add configuration option for auto-backup
- Include backup restoration capability
- Update UI to show backup status

Fixes #123"
```

### 5. Push and Create PR
```bash
# Push to your fork
git push origin feature/your-feature-name

# Create Pull Request on GitHub
# Use the PR template
# Link related issues
```

## Coding Standards

### C# Code Style

#### General Principles
- Follow Microsoft C# Coding Conventions
- Use meaningful names for variables, methods, and classes
- Write self-documenting code with clear intent
- Keep methods small and focused on single responsibility

#### Naming Conventions
```csharp
// Classes: PascalCase
public class SnapshotService { }

// Interfaces: PascalCase with 'I' prefix
public interface ISnapshotService { }

// Methods: PascalCase
public async Task CreateSnapshotAsync() { }

// Properties: PascalCase
public string Title { get; set; }

// Fields: camelCase with underscore prefix for private
private readonly ILogger _logger;

// Constants: PascalCase
public const string DefaultTitle = "Untitled Snapshot";

// Parameters: camelCase
public void ProcessSnapshot(string directoryPath) { }

// Local variables: camelCase
var snapshotResult = await CreateSnapshot();
```

#### File Organization
```csharp
// File header (if required)
// Copyright notice

// Using statements (organized)
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using DirectorySnapshot.Core.Interfaces;

// Namespace
namespace DirectorySnapshot.Core.Services
{
    /// <summary>
    /// Manages directory snapshot operations
    /// </summary>
    public class SnapshotService : ISnapshotService
    {
        // Fields (private, readonly first)
        private readonly ILogger<SnapshotService> _logger;
        private readonly IFileOperationsService _fileService;

        // Constructors
        public SnapshotService(
            ILogger<SnapshotService> logger,
            IFileOperationsService fileService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        }

        // Properties
        public bool IsInitialized { get; private set; }

        // Public methods
        public async Task<SnapshotResult> CreateSnapshotAsync(string title)
        {
            // Implementation
        }

        // Private methods
        private void ValidateInput(string title)
        {
            // Implementation
        }
    }
}
```

#### Method Structure
```csharp
public async Task<SnapshotResult> CreateSnapshotAsync(
    Guid directoryId,
    string title,
    CancellationToken cancellationToken = default)
{
    // 1. Parameter validation
    if (directoryId == Guid.Empty)
        throw new ArgumentException("Invalid directory ID", nameof(directoryId));

    if (string.IsNullOrWhiteSpace(title))
        throw new ArgumentException("Title cannot be empty", nameof(title));

    // 2. Early returns for edge cases
    if (!await _directoryService.ExistsAsync(directoryId))
        return SnapshotResult.Failure("Directory not found");

    // 3. Main logic
    try
    {
        _logger.LogInformation("Creating snapshot for directory {DirectoryId}", directoryId);

        var snapshot = await PerformSnapshotCreation(directoryId, title, cancellationToken);

        _logger.LogInformation("Snapshot created successfully: {SnapshotId}", snapshot.Id);

        return SnapshotResult.Success(snapshot);
    }
    catch (OperationCanceledException)
    {
        _logger.LogWarning("Snapshot creation cancelled for directory {DirectoryId}", directoryId);
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to create snapshot for directory {DirectoryId}", directoryId);
        return SnapshotResult.Failure($"Snapshot creation failed: {ex.Message}");
    }
}
```

### Documentation Standards

#### XML Documentation
```csharp
/// <summary>
/// Creates a new snapshot of the specified directory with optional screenshot
/// </summary>
/// <param name="directoryId">Unique identifier for the target directory configuration</param>
/// <param name="title">User-provided descriptive title for the snapshot</param>
/// <param name="description">Optional detailed description of the snapshot</param>
/// <param name="screenshotPath">Path to the captured screenshot file, if available</param>
/// <param name="cancellationToken">Token to cancel the operation if needed</param>
/// <returns>
/// A task representing the asynchronous operation. The task result contains a <see cref="SnapshotResult"/>
/// indicating success or failure, along with the created snapshot information or error details.
/// </returns>
/// <exception cref="ArgumentException">Thrown when directoryId is empty or title is null/empty</exception>
/// <exception cref="DirectoryNotFoundException">Thrown when the specified directory doesn't exist</exception>
/// <exception cref="UnauthorizedAccessException">Thrown when insufficient permissions to access directory</exception>
/// <example>
/// <code>
/// var result = await snapshotService.CreateSnapshotAsync(
///     directoryId: myDirectoryId,
///     title: "Before refactoring",
///     description: "Stable state before major code changes"
/// );
///
/// if (result.Success)
/// {
///     Console.WriteLine($"Snapshot created: {result.Snapshot.Id}");
/// }
/// else
/// {
///     Console.WriteLine($"Error: {result.ErrorMessage}");
/// }
/// </code>
/// </example>
public async Task<SnapshotResult> CreateSnapshotAsync(...)
```

### Testing Standards

#### Unit Test Structure
```csharp
[TestClass]
public class SnapshotServiceTests
{
    private Mock<ILogger<SnapshotService>> _mockLogger;
    private Mock<IFileOperationsService> _mockFileService;
    private SnapshotService _snapshotService;

    [TestInitialize]
    public void Setup()
    {
        _mockLogger = new Mock<ILogger<SnapshotService>>();
        _mockFileService = new Mock<IFileOperationsService>();
        _snapshotService = new SnapshotService(_mockLogger.Object, _mockFileService.Object);
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithValidInput_ReturnsSuccessResult()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";
        _mockFileService.Setup(x => x.DirectoryExistsAsync(directoryId))
                       .ReturnsAsync(true);

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Snapshot.Should().NotBeNull();
        result.Snapshot.Title.Should().Be(title);
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithEmptyTitle_ThrowsArgumentException()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var emptyTitle = string.Empty;

        // Act & Assert
        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => _snapshotService.CreateSnapshotAsync(directoryId, emptyTitle));
    }
}
```

#### Test Categories
```csharp
[TestMethod]
[TestCategory("Unit")]
public void UnitTest_Method() { }

[TestMethod]
[TestCategory("Integration")]
public void IntegrationTest_Method() { }

[TestMethod]
[TestCategory("Performance")]
public void PerformanceTest_Method() { }
```

### Performance Guidelines

#### Async/Await Best Practices
```csharp
// ✅ Good - Proper async method
public async Task<bool> ProcessDataAsync()
{
    var data = await GetDataAsync();
    return await ProcessAsync(data);
}

// ❌ Bad - Blocking async call
public bool ProcessData()
{
    var data = GetDataAsync().Result; // Don't do this
    return ProcessAsync(data).Result; // Don't do this
}

// ✅ Good - ConfigureAwait for library code
public async Task<string> GetConfigValueAsync()
{
    var config = await LoadConfigAsync().ConfigureAwait(false);
    return config.Value;
}
```

#### Memory Management
```csharp
// ✅ Good - Using statement for disposable resources
public async Task ProcessFileAsync(string filePath)
{
    using var stream = File.OpenRead(filePath);
    using var reader = new StreamReader(stream);
    var content = await reader.ReadToEndAsync();
    // Resources automatically disposed
}

// ✅ Good - Disposing large objects
public async Task ProcessLargeDataset()
{
    var largeObject = new LargeObject();
    try
    {
        await ProcessAsync(largeObject);
    }
    finally
    {
        largeObject?.Dispose();
    }
}
```

## Submitting Changes

### Pull Request Process

#### 1. Pre-submission Checklist
- [ ] Code follows style guidelines
- [ ] Self-review completed
- [ ] Tests added/updated and passing
- [ ] Documentation updated
- [ ] No merge conflicts
- [ ] Branch is up to date with main

#### 2. Pull Request Template
```markdown
## Description
Brief description of changes and motivation.

## Type of Change
- [ ] Bug fix (non-breaking change that fixes an issue)
- [ ] New feature (non-breaking change that adds functionality)
- [ ] Breaking change (fix or feature that causes existing functionality to change)
- [ ] Documentation update

## How Has This Been Tested?
Describe testing performed:
- [ ] Unit tests
- [ ] Integration tests
- [ ] Manual testing

## Screenshots (if applicable)
Add screenshots for UI changes.

## Checklist
- [ ] My code follows the style guidelines
- [ ] I have performed a self-review
- [ ] I have commented my code where necessary
- [ ] I have made corresponding changes to documentation
- [ ] My changes generate no new warnings
- [ ] I have added tests that prove my fix/feature works
- [ ] New and existing unit tests pass locally
```

#### 3. Commit Message Format
```
type(scope): subject

body

footer
```

**Types:**
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Code style changes (formatting, etc.)
- `refactor`: Code refactoring
- `test`: Adding or updating tests
- `chore`: Maintenance tasks

**Examples:**
```
feat(snapshot): add automatic compression option

- Implement ZIP compression for snapshots
- Add configuration setting for compression level
- Update UI to display compression status
- Include decompression logic for restore

Closes #456

fix(hotkey): resolve global hotkey conflict detection

The hotkey service was not properly detecting conflicts with
system-reserved key combinations. This fix improves the
validation logic to check against Windows reserved keys.

Fixes #789
```

## Review Process

### Review Criteria

#### Code Quality
- Follows coding standards and conventions
- Includes appropriate error handling
- Has adequate test coverage
- Performance considerations addressed
- Security implications considered

#### Functionality
- Meets requirements specified in issue/feature request
- Doesn't break existing functionality
- Handles edge cases appropriately
- Provides good user experience

#### Documentation
- Code is well-documented
- Public APIs have XML documentation
- User-facing changes include documentation updates
- Complex logic is explained

### Review Timeline
- Initial review: Within 48 hours
- Feedback response: Within 24 hours
- Final approval: Within 72 hours of submission

### Feedback Process
1. **Constructive Feedback**: Reviews focus on improving code quality
2. **Specific Comments**: Clear, actionable feedback with examples
3. **Discussion**: Open dialogue encouraged for complex changes
4. **Learning Opportunity**: Reviews are learning experiences for all

## Community Guidelines

### Communication Channels

#### GitHub Discussions
- General questions and help
- Feature discussions
- Architecture discussions
- Community showcase

#### GitHub Issues
- Bug reports
- Feature requests
- Documentation improvements
- Project planning

#### Pull Requests
- Code reviews
- Implementation discussions
- Testing feedback

### Recognition
Contributors are recognized through:
- Contributors section in README
- Release notes acknowledgments
- Community highlights
- Contributor badges

### Mentorship
New contributors can:
- Request mentorship from experienced contributors
- Pair program on complex features
- Get help with development environment setup
- Receive guidance on best practices

### Inclusive Environment
We strive to maintain an inclusive environment by:
- Welcoming contributors of all skill levels
- Providing helpful feedback and guidance
- Celebrating diverse perspectives and approaches
- Supporting learning and growth

## Additional Resources

### Learning Materials
- [C# Programming Guide](https://docs.microsoft.com/en-us/dotnet/csharp/)
- [.NET Application Architecture Guides](https://docs.microsoft.com/en-us/dotnet/architecture/)
- [WPF Documentation](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)

### Tools and Extensions
- [EditorConfig](https://editorconfig.org/) for consistent formatting
- [StyleCop Analyzers](https://github.com/DotNetAnalyzers/StyleCopAnalyzers) for style enforcement
- [SonarAnalyzer.CSharp](https://www.nuget.org/packages/SonarAnalyzer.CSharp/) for code quality

### Project Resources
- [Architecture Documentation](architecture.md)
- [Development Setup](development-setup.md)
- [API Documentation](../api/index.html)
- [User Manual](../user/user-manual.md)

---

Thank you for contributing to Directory Snapshot Tool! Your contributions help make this project better for everyone. 🎉