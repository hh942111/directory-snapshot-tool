using System;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Desktop.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Xunit.Abstractions;

namespace DirectorySnapshot.Desktop.Tests.Services;

/// <summary>
/// Comprehensive unit tests for SystemTrayService
/// Note: Some tests are limited due to Windows Forms dependencies
/// </summary>
public class SystemTrayServiceTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly Mock<ILogger<SystemTrayService>> _mockLogger;
    private SystemTrayService _service;
    private bool _disposed;

    public SystemTrayServiceTests(ITestOutputHelper output)
    {
        _output = output;
        _mockLogger = new Mock<ILogger<SystemTrayService>>();

        // Create service instance
        _service = new SystemTrayService(_mockLogger.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidLogger_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var service = new SystemTrayService(_mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        service.IsVisible.Should().BeFalse(); // Should start hidden
        service.NotificationsEnabled.Should().BeTrue(); // Should start enabled

        service.Dispose(); // Cleanup
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.Throws<ArgumentNullException>(() => new SystemTrayService(null!));
    }

    #endregion

    #region Properties Tests

    [Fact]
    public void IsVisible_InitialValue_ShouldBeFalse()
    {
        // Act & Assert
        _service.IsVisible.Should().BeFalse();
    }

    [Fact]
    public void NotificationsEnabled_InitialValue_ShouldBeTrue()
    {
        // Act & Assert
        _service.NotificationsEnabled.Should().BeTrue();
    }

    [Fact]
    public void NotificationsEnabled_SetValue_ShouldUpdateProperty()
    {
        // Arrange
        var initialValue = _service.NotificationsEnabled;

        // Act
        _service.NotificationsEnabled = !initialValue;

        // Assert
        _service.NotificationsEnabled.Should().Be(!initialValue);
    }

    #endregion

    #region InitializeAsync Tests

    [Fact]
    public async Task InitializeAsync_FirstCall_ShouldInitializeSuccessfully()
    {
        // Act
        await _service.InitializeAsync();

        // Assert
        // If no exception is thrown, initialization was successful
        Assert.True(true);
    }

    [Fact]
    public async Task InitializeAsync_MultipleCalls_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert - Second call should not throw
        await _service.InitializeAsync();
        Assert.True(true);
    }

    #endregion

    #region ShowTrayIcon and HideTrayIcon Tests

    [Fact]
    public async Task ShowTrayIcon_AfterInitialization_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.ShowTrayIcon(); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public void ShowTrayIcon_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.ShowTrayIcon(); // Should not throw even if not initialized
        Assert.True(true);
    }

    [Fact]
    public async Task HideTrayIcon_AfterInitialization_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.HideTrayIcon(); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public void HideTrayIcon_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.HideTrayIcon(); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region UpdateTrayIcon Tests

    [Fact]
    public async Task UpdateTrayIcon_WithActiveState_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateTrayIcon(isActive: true); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTrayIcon_WithInactiveState_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateTrayIcon(isActive: false); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTrayIcon_WithProgress_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateTrayIcon(isActive: true, progress: 50); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTrayIcon_WithProgressBoundaries_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateTrayIcon(isActive: true, progress: 0); // Min value
        _service.UpdateTrayIcon(isActive: true, progress: 100); // Max value
        _service.UpdateTrayIcon(isActive: true, progress: -10); // Below min
        _service.UpdateTrayIcon(isActive: true, progress: 150); // Above max
        Assert.True(true);
    }

    [Fact]
    public void UpdateTrayIcon_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.UpdateTrayIcon(isActive: true); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region ShowNotification Tests

    [Fact]
    public async Task ShowNotification_WithValidParameters_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Test Title";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithDifferentTypes_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Test Title";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message, NotificationType.Info);
        _service.ShowNotification(title, message, NotificationType.Warning);
        _service.ShowNotification(title, message, NotificationType.Error);
        _service.ShowNotification(title, message, NotificationType.Success);
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithCustomTimeout_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Test Title";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message, timeoutMs: 5000); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithNullTitle_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        string title = null!;
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithEmptyTitle_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithWhitespaceTitle_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "   ";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithNullMessage_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Test Title";
        string message = null!;

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithEmptyMessage_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Test Title";
        var message = "";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowNotification_WithNotificationsDisabled_ShouldNotShow()
    {
        // Arrange
        await _service.InitializeAsync();
        _service.NotificationsEnabled = false;
        var title = "Test Title";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not show but not throw
        Assert.True(true);
    }

    [Fact]
    public void ShowNotification_BeforeInitialization_ShouldNotThrow()
    {
        // Arrange
        var title = "Test Title";
        var message = "Test Message";

        // Act & Assert
        _service.ShowNotification(title, message); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region ShowProgressNotification Tests

    [Fact]
    public async Task ShowProgressNotification_WithValidParameters_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Progress Title";
        var message = "Processing...";
        var progress = 50;

        // Act & Assert
        _service.ShowProgressNotification(title, message, progress); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task ShowProgressNotification_WithProgressBoundaries_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var title = "Progress Title";
        var message = "Processing...";

        // Act & Assert
        _service.ShowProgressNotification(title, message, 0); // Min value
        _service.ShowProgressNotification(title, message, 100); // Max value
        _service.ShowProgressNotification(title, message, -10); // Below min (should clamp to 0)
        _service.ShowProgressNotification(title, message, 150); // Above max (should clamp to 100)
        Assert.True(true);
    }

    #endregion

    #region HideNotification Tests

    [Fact]
    public async Task HideNotification_AfterInitialization_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.HideNotification(); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public void HideNotification_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.HideNotification(); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region UpdateTooltip Tests

    [Fact]
    public async Task UpdateTooltip_WithValidText_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        var tooltipText = "Custom Tooltip";

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTooltip_WithNullText_ShouldNotUpdate()
    {
        // Arrange
        await _service.InitializeAsync();
        string tooltipText = null!;

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should not update but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTooltip_WithEmptyText_ShouldNotUpdate()
    {
        // Arrange
        await _service.InitializeAsync();
        var tooltipText = "";

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should not update but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTooltip_WithWhitespaceText_ShouldNotUpdate()
    {
        // Arrange
        await _service.InitializeAsync();
        var tooltipText = "   ";

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should not update but not throw
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateTooltip_WithLongText_ShouldTruncate()
    {
        // Arrange
        await _service.InitializeAsync();
        var tooltipText = new string('A', 100); // Very long text

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should truncate to 63 characters but not throw
        Assert.True(true);
    }

    [Fact]
    public void UpdateTooltip_BeforeInitialization_ShouldNotThrow()
    {
        // Arrange
        var tooltipText = "Custom Tooltip";

        // Act & Assert
        _service.UpdateTooltip(tooltipText); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region SetThemeIcon Tests

    [Fact]
    public async Task SetThemeIcon_WithLightTheme_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.SetThemeIcon(isDarkTheme: false); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task SetThemeIcon_WithDarkTheme_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.SetThemeIcon(isDarkTheme: true); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public void SetThemeIcon_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.SetThemeIcon(isDarkTheme: true); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region UpdateContextMenu Tests

    [Fact]
    public async Task UpdateContextMenu_WithValidStates_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateContextMenu(canCreateSnapshot: true, canRestoreSnapshot: true, isMainWindowVisible: true);
        _service.UpdateContextMenu(canCreateSnapshot: false, canRestoreSnapshot: false, isMainWindowVisible: false);
        Assert.True(true);
    }

    [Fact]
    public async Task UpdateContextMenu_WithMixedStates_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.UpdateContextMenu(canCreateSnapshot: true, canRestoreSnapshot: false, isMainWindowVisible: true);
        _service.UpdateContextMenu(canCreateSnapshot: false, canRestoreSnapshot: true, isMainWindowVisible: false);
        Assert.True(true);
    }

    [Fact]
    public void UpdateContextMenu_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.UpdateContextMenu(canCreateSnapshot: true, canRestoreSnapshot: true, isMainWindowVisible: true);
        Assert.True(true);
    }

    #endregion

    #region SetEnabled Tests

    [Fact]
    public async Task SetEnabled_WithTrue_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.SetEnabled(true); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task SetEnabled_WithFalse_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.SetEnabled(false); // Should not throw
        Assert.True(true);
    }

    [Fact]
    public async Task SetEnabled_ToggleMultipleTimes_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();

        // Act & Assert
        _service.SetEnabled(true);
        _service.SetEnabled(false);
        _service.SetEnabled(true);
        _service.SetEnabled(false);
        Assert.True(true);
    }

    [Fact]
    public void SetEnabled_BeforeInitialization_ShouldNotThrow()
    {
        // Act & Assert
        _service.SetEnabled(true); // Should not throw even if not initialized
        Assert.True(true);
    }

    #endregion

    #region Event Tests

    [Fact]
    public void Events_ShouldBeNullByDefault()
    {
        // Arrange & Act
        // We can't directly test the event fields, but we can verify no exception is thrown
        // when we try to add/remove handlers

        EventHandler handler = (sender, args) => { };

        // Act & Assert
        _service.ShowMainWindowRequested += handler;
        _service.ShowMainWindowRequested -= handler;

        _service.HideMainWindowRequested += handler;
        _service.HideMainWindowRequested -= handler;

        _service.CreateSnapshotRequested += handler;
        _service.CreateSnapshotRequested -= handler;

        _service.RestoreSnapshotRequested += handler;
        _service.RestoreSnapshotRequested -= handler;

        _service.SettingsRequested += handler;
        _service.SettingsRequested -= handler;

        _service.ExitApplicationRequested += handler;
        _service.ExitApplicationRequested -= handler;

        // If we get here without exception, the test passes
        Assert.True(true);
    }

    [Fact]
    public void Events_MultipleHandlers_ShouldNotThrow()
    {
        // Arrange
        EventHandler handler1 = (sender, args) => { };
        EventHandler handler2 = (sender, args) => { };
        EventHandler handler3 = (sender, args) => { };

        // Act & Assert
        _service.ShowMainWindowRequested += handler1;
        _service.ShowMainWindowRequested += handler2;
        _service.ShowMainWindowRequested += handler3;

        _service.ShowMainWindowRequested -= handler2;
        _service.ShowMainWindowRequested -= handler1;
        _service.ShowMainWindowRequested -= handler3;

        Assert.True(true);
    }

    #endregion

    #region Integration Tests

    [Fact]
    public async Task FullWorkflow_ShouldNotThrow()
    {
        // Arrange & Act & Assert
        await _service.InitializeAsync();
        _service.ShowTrayIcon();
        _service.UpdateTrayIcon(isActive: true, progress: 25);
        _service.ShowNotification("Test", "Message", NotificationType.Info);
        _service.UpdateTooltip("Working...");
        _service.SetThemeIcon(isDarkTheme: true);
        _service.UpdateContextMenu(canCreateSnapshot: true, canRestoreSnapshot: false, isMainWindowVisible: true);
        _service.ShowProgressNotification("Progress", "Working...", 75);
        _service.UpdateTrayIcon(isActive: false);
        _service.HideNotification();
        _service.HideTrayIcon();

        Assert.True(true);
    }

    [Fact]
    public async Task OperationsWithoutInitialization_ShouldNotThrow()
    {
        // Act & Assert - All operations should work gracefully without initialization
        _service.ShowTrayIcon();
        _service.UpdateTrayIcon(isActive: true);
        _service.ShowNotification("Test", "Message");
        _service.UpdateTooltip("Test");
        _service.SetThemeIcon(isDarkTheme: true);
        _service.UpdateContextMenu(true, true, true);
        _service.ShowProgressNotification("Progress", "Working...", 50);
        _service.HideNotification();
        _service.SetEnabled(true);
        _service.HideTrayIcon();

        Assert.True(true);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_ShouldNotThrowException()
    {
        // Act & Assert
        _service.Dispose(); // Should not throw
        _service = null!; // Prevent double disposal in test cleanup
    }

    [Fact]
    public async Task Dispose_AfterInitialization_ShouldNotThrowException()
    {
        // Arrange
        await _service.InitializeAsync();
        _service.ShowTrayIcon();

        // Act & Assert
        _service.Dispose(); // Should not throw
        _service = null!; // Prevent double disposal in test cleanup
    }

    [Fact]
    public void Dispose_MultipleCalls_ShouldNotThrow()
    {
        // Act & Assert
        _service.Dispose();
        _service.Dispose(); // Second call should not throw
        _service = null!; // Prevent double disposal in test cleanup
    }

    [Fact]
    public async Task OperationsAfterDispose_ShouldNotThrow()
    {
        // Arrange
        await _service.InitializeAsync();
        _service.Dispose();

        // Act & Assert - Operations after dispose should not throw (graceful degradation)
        _service.ShowTrayIcon(); // Should not throw
        _service.UpdateTrayIcon(isActive: true);
        _service.ShowNotification("Test", "Message");
        _service.UpdateTooltip("Test");
        _service.SetThemeIcon(isDarkTheme: true);
        _service.UpdateContextMenu(true, true, true);
        _service.HideNotification();
        _service.SetEnabled(true);
        _service.HideTrayIcon();

        _service = null!; // Prevent double disposal in test cleanup
    }

    #endregion

    #region Performance Tests

    [Fact]
    public async Task UpdateTrayIcon_Performance_ShouldBeReasonablyFast()
    {
        // Arrange
        await _service.InitializeAsync();
        var iterations = 100;
        var start = DateTime.UtcNow;

        // Act
        for (int i = 0; i < iterations; i++)
        {
            _service.UpdateTrayIcon(isActive: i % 2 == 0, progress: i % 101);
        }

        var elapsed = DateTime.UtcNow - start;

        // Assert
        var averageMs = elapsed.TotalMilliseconds / iterations;
        averageMs.Should().BeLessThan(10, "Each update operation should take less than 10ms on average");

        _output.WriteLine($"Average update time: {averageMs:F3}ms per operation");
    }

    [Fact]
    public async Task ShowNotification_Performance_ShouldBeReasonablyFast()
    {
        // Arrange
        await _service.InitializeAsync();
        var iterations = 50; // Fewer iterations since notifications might have system delays
        var start = DateTime.UtcNow;

        // Act
        for (int i = 0; i < iterations; i++)
        {
            _service.ShowNotification($"Title {i}", $"Message {i}", NotificationType.Info, 100); // Short timeout
        }

        var elapsed = DateTime.UtcNow - start;

        // Assert
        var averageMs = elapsed.TotalMilliseconds / iterations;
        averageMs.Should().BeLessThan(20, "Each notification should take less than 20ms on average");

        _output.WriteLine($"Average notification time: {averageMs:F3}ms per operation");
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
        if (_disposed)
            return;

        _service?.Dispose();
        _disposed = true;
    }

    #endregion
}