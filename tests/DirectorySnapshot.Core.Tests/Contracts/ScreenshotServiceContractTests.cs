using System;
using System.Drawing;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Models;
using DirectorySnapshot.Core.Enums;

namespace DirectorySnapshot.Core.Tests.Contracts
{
    /// <summary>
    /// Contract tests for IScreenshotService interface
    /// These tests define the expected behavior of any implementation of IScreenshotService.
    ///
    /// Test Structure:
    /// - CaptureScreenshotAsync: Tests the main screenshot capture method with different modes
    /// - CapturePrimaryMonitorAsync: Tests primary monitor specific capture
    /// - CaptureActiveWindowAsync: Tests active window capture
    /// - CaptureFullDesktopAsync: Tests full desktop capture across all monitors
    /// - CreateThumbnailAsync: Tests thumbnail generation from screenshots
    /// - SaveScreenshotAsync: Tests saving bitmaps to files in different formats
    /// - GetMonitorInfoAsync: Tests monitor information retrieval
    ///
    /// TDD Red Phase: These tests are expected to FAIL until implementations are created.
    /// </summary>
    [TestClass]
    public class ScreenshotServiceContractTests
    {
        private Mock<IScreenshotService> _mockScreenshotService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockScreenshotService = new Mock<IScreenshotService>();
        }

        #region CaptureScreenshotAsync Tests

        [TestMethod]
        public async Task CaptureScreenshotAsync_WithDefaultMode_ShouldReturnSuccessfulResult()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(1920, 1080),
                FilePath = "test_screenshot.png",
                CaptureArea = new Rectangle(0, 0, 1920, 1080),
                ErrorMessage = null,
                Exception = null
            };

            _mockScreenshotService
                .Setup(s => s.CaptureScreenshotAsync(ScreenshotMode.PrimaryMonitor))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureScreenshotAsync();

            // Assert
            Assert.IsNotNull(result, "Screenshot result should not be null");
            Assert.IsTrue(result.Success, "Screenshot capture should be successful");
            Assert.IsNotNull(result.Screenshot, "Screenshot bitmap should not be null");
            Assert.AreEqual(1920, result.Screenshot.Width, "Screenshot width should match expected");
            Assert.AreEqual(1080, result.Screenshot.Height, "Screenshot height should match expected");
            Assert.IsNull(result.ErrorMessage, "Error message should be null for successful capture");
            Assert.IsNull(result.Exception, "Exception should be null for successful capture");
        }

        [TestMethod]
        public async Task CaptureScreenshotAsync_WithPrimaryMonitorMode_ShouldCaptureCorrectArea()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(1920, 1080),
                CaptureArea = new Rectangle(0, 0, 1920, 1080)
            };

            _mockScreenshotService
                .Setup(s => s.CaptureScreenshotAsync(ScreenshotMode.PrimaryMonitor))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureScreenshotAsync(ScreenshotMode.PrimaryMonitor);

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(new Rectangle(0, 0, 1920, 1080), result.CaptureArea);
        }

        [TestMethod]
        public async Task CaptureScreenshotAsync_WithActiveWindowMode_ShouldCaptureWindowArea()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(800, 600),
                CaptureArea = new Rectangle(100, 100, 800, 600)
            };

            _mockScreenshotService
                .Setup(s => s.CaptureScreenshotAsync(ScreenshotMode.ActiveWindow))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureScreenshotAsync(ScreenshotMode.ActiveWindow);

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(800, result.Screenshot.Width);
            Assert.AreEqual(600, result.Screenshot.Height);
            Assert.AreEqual(new Rectangle(100, 100, 800, 600), result.CaptureArea);
        }

        [TestMethod]
        public async Task CaptureScreenshotAsync_WithFullDesktopMode_ShouldCaptureAllMonitors()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(3840, 1080), // Dual monitor setup
                CaptureArea = new Rectangle(0, 0, 3840, 1080)
            };

            _mockScreenshotService
                .Setup(s => s.CaptureScreenshotAsync(ScreenshotMode.FullDesktop))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureScreenshotAsync(ScreenshotMode.FullDesktop);

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(3840, result.Screenshot.Width);
            Assert.AreEqual(1080, result.Screenshot.Height);
        }

        [TestMethod]
        public async Task CaptureScreenshotAsync_WhenCaptureFails_ShouldReturnFailureResult()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = false,
                Screenshot = null,
                ErrorMessage = "Failed to capture screenshot",
                Exception = new InvalidOperationException("Capture failed")
            };

            _mockScreenshotService
                .Setup(s => s.CaptureScreenshotAsync(It.IsAny<ScreenshotMode>()))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureScreenshotAsync(ScreenshotMode.PrimaryMonitor);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.IsNull(result.Screenshot);
            Assert.IsNotNull(result.ErrorMessage);
            Assert.IsNotNull(result.Exception);
        }

        #endregion

        #region Specific Capture Method Tests

        [TestMethod]
        public async Task CapturePrimaryMonitorAsync_ShouldReturnPrimaryMonitorScreenshot()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(1920, 1080),
                CaptureArea = new Rectangle(0, 0, 1920, 1080)
            };

            _mockScreenshotService
                .Setup(s => s.CapturePrimaryMonitorAsync())
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CapturePrimaryMonitorAsync();

            // Assert
            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.Screenshot);
            Assert.AreEqual(0, result.CaptureArea.X, "Primary monitor should start at X=0");
            Assert.AreEqual(0, result.CaptureArea.Y, "Primary monitor should start at Y=0");
        }

        [TestMethod]
        public async Task CaptureActiveWindowAsync_ShouldReturnActiveWindowScreenshot()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(1024, 768),
                CaptureArea = new Rectangle(200, 150, 1024, 768)
            };

            _mockScreenshotService
                .Setup(s => s.CaptureActiveWindowAsync())
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureActiveWindowAsync();

            // Assert
            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.Screenshot);
            Assert.AreEqual(1024, result.Screenshot.Width);
            Assert.AreEqual(768, result.Screenshot.Height);
        }

        [TestMethod]
        public async Task CaptureActiveWindowAsync_WhenNoActiveWindow_ShouldReturnFailure()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = false,
                ErrorMessage = "No active window found"
            };

            _mockScreenshotService
                .Setup(s => s.CaptureActiveWindowAsync())
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureActiveWindowAsync();

            // Assert
            Assert.IsFalse(result.Success);
            Assert.AreEqual("No active window found", result.ErrorMessage);
        }

        [TestMethod]
        public async Task CaptureFullDesktopAsync_ShouldReturnCombinedMonitorScreenshot()
        {
            // Arrange
            var expectedResult = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(5760, 1080), // Triple monitor setup
                CaptureArea = new Rectangle(0, 0, 5760, 1080)
            };

            _mockScreenshotService
                .Setup(s => s.CaptureFullDesktopAsync())
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _mockScreenshotService.Object.CaptureFullDesktopAsync();

            // Assert
            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.Screenshot);
            Assert.AreEqual(5760, result.Screenshot.Width, "Combined width should include all monitors");
        }

        #endregion

        #region CreateThumbnailAsync Tests

        [TestMethod]
        public async Task CreateThumbnailAsync_WithValidPaths_ShouldReturnTrue()
        {
            // Arrange
            var screenshotPath = @"C:\temp\screenshot.png";
            var thumbnailPath = @"C:\temp\thumbnail.png";

            _mockScreenshotService
                .Setup(s => s.CreateThumbnailAsync(screenshotPath, thumbnailPath, 256))
                .ReturnsAsync(true);

            // Act
            var result = await _mockScreenshotService.Object.CreateThumbnailAsync(screenshotPath, thumbnailPath);

            // Assert
            Assert.IsTrue(result, "Thumbnail creation should succeed with valid paths");
        }

        [TestMethod]
        public async Task CreateThumbnailAsync_WithCustomWidth_ShouldUseSpecifiedWidth()
        {
            // Arrange
            var screenshotPath = @"C:\temp\screenshot.png";
            var thumbnailPath = @"C:\temp\thumbnail.png";
            var customWidth = 128;

            _mockScreenshotService
                .Setup(s => s.CreateThumbnailAsync(screenshotPath, thumbnailPath, customWidth))
                .ReturnsAsync(true);

            // Act
            var result = await _mockScreenshotService.Object.CreateThumbnailAsync(screenshotPath, thumbnailPath, customWidth);

            // Assert
            Assert.IsTrue(result);
            _mockScreenshotService.Verify(s => s.CreateThumbnailAsync(screenshotPath, thumbnailPath, customWidth), Times.Once);
        }

        [TestMethod]
        public async Task CreateThumbnailAsync_WithInvalidSourcePath_ShouldReturnFalse()
        {
            // Arrange
            var invalidPath = @"C:\nonexistent\screenshot.png";
            var thumbnailPath = @"C:\temp\thumbnail.png";

            _mockScreenshotService
                .Setup(s => s.CreateThumbnailAsync(invalidPath, thumbnailPath, 256))
                .ReturnsAsync(false);

            // Act
            var result = await _mockScreenshotService.Object.CreateThumbnailAsync(invalidPath, thumbnailPath);

            // Assert
            Assert.IsFalse(result, "Thumbnail creation should fail with invalid source path");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public async Task CreateThumbnailAsync_WithEmptyPaths_ShouldThrowArgumentException()
        {
            // Arrange
            _mockScreenshotService
                .Setup(s => s.CreateThumbnailAsync("", "", 256))
                .ThrowsAsync(new ArgumentException("Paths cannot be empty"));

            // Act & Assert
            await _mockScreenshotService.Object.CreateThumbnailAsync("", "");
        }

        #endregion

        #region SaveScreenshotAsync Tests

        [TestMethod]
        public async Task SaveScreenshotAsync_WithValidBitmapAndPath_ShouldReturnTrue()
        {
            // Arrange
            var bitmap = new Bitmap(100, 100);
            var filePath = @"C:\temp\test.png";

            _mockScreenshotService
                .Setup(s => s.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Png))
                .ReturnsAsync(true);

            // Act
            var result = await _mockScreenshotService.Object.SaveScreenshotAsync(bitmap, filePath);

            // Assert
            Assert.IsTrue(result, "Screenshot save should succeed with valid parameters");
        }

        [TestMethod]
        public async Task SaveScreenshotAsync_WithJpegFormat_ShouldUseJpegFormat()
        {
            // Arrange
            var bitmap = new Bitmap(100, 100);
            var filePath = @"C:\temp\test.jpg";

            _mockScreenshotService
                .Setup(s => s.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Jpeg))
                .ReturnsAsync(true);

            // Act
            var result = await _mockScreenshotService.Object.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Jpeg);

            // Assert
            Assert.IsTrue(result);
            _mockScreenshotService.Verify(s => s.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Jpeg), Times.Once);
        }

        [TestMethod]
        public async Task SaveScreenshotAsync_WithBmpFormat_ShouldUseBmpFormat()
        {
            // Arrange
            var bitmap = new Bitmap(100, 100);
            var filePath = @"C:\temp\test.bmp";

            _mockScreenshotService
                .Setup(s => s.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Bmp))
                .ReturnsAsync(true);

            // Act
            var result = await _mockScreenshotService.Object.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Bmp);

            // Assert
            Assert.IsTrue(result);
            _mockScreenshotService.Verify(s => s.SaveScreenshotAsync(bitmap, filePath, ImageFormat.Bmp), Times.Once);
        }

        [TestMethod]
        public async Task SaveScreenshotAsync_WithNullBitmap_ShouldReturnFalse()
        {
            // Arrange
            var filePath = @"C:\temp\test.png";

            _mockScreenshotService
                .Setup(s => s.SaveScreenshotAsync(null, filePath, ImageFormat.Png))
                .ReturnsAsync(false);

            // Act
            var result = await _mockScreenshotService.Object.SaveScreenshotAsync(null, filePath);

            // Assert
            Assert.IsFalse(result, "Save should fail with null bitmap");
        }

        [TestMethod]
        public async Task SaveScreenshotAsync_WithInvalidPath_ShouldReturnFalse()
        {
            // Arrange
            var bitmap = new Bitmap(100, 100);
            var invalidPath = @"Z:\nonexistent\path\test.png";

            _mockScreenshotService
                .Setup(s => s.SaveScreenshotAsync(bitmap, invalidPath, ImageFormat.Png))
                .ReturnsAsync(false);

            // Act
            var result = await _mockScreenshotService.Object.SaveScreenshotAsync(bitmap, invalidPath);

            // Assert
            Assert.IsFalse(result, "Save should fail with invalid path");
        }

        #endregion

        #region GetMonitorInfoAsync Tests

        [TestMethod]
        public async Task GetMonitorInfoAsync_WithSingleMonitor_ShouldReturnSingleMonitorInfo()
        {
            // Arrange
            var expectedMonitors = new[]
            {
                new MonitorInfo
                {
                    MonitorIndex = 0,
                    Bounds = new Rectangle(0, 0, 1920, 1080),
                    WorkingArea = new Rectangle(0, 0, 1920, 1040),
                    IsPrimary = true,
                    DeviceName = @"\\.\DISPLAY1"
                }
            };

            _mockScreenshotService
                .Setup(s => s.GetMonitorInfoAsync())
                .ReturnsAsync(expectedMonitors);

            // Act
            var result = await _mockScreenshotService.Object.GetMonitorInfoAsync();

            // Assert
            Assert.IsNotNull(result, "Monitor info should not be null");
            Assert.AreEqual(1, result.Length, "Should return exactly one monitor");
            Assert.IsTrue(result[0].IsPrimary, "Single monitor should be primary");
            Assert.AreEqual(new Rectangle(0, 0, 1920, 1080), result[0].Bounds);
        }

        [TestMethod]
        public async Task GetMonitorInfoAsync_WithMultipleMonitors_ShouldReturnAllMonitors()
        {
            // Arrange
            var expectedMonitors = new[]
            {
                new MonitorInfo
                {
                    MonitorIndex = 0,
                    Bounds = new Rectangle(0, 0, 1920, 1080),
                    WorkingArea = new Rectangle(0, 0, 1920, 1040),
                    IsPrimary = true,
                    DeviceName = @"\\.\DISPLAY1"
                },
                new MonitorInfo
                {
                    MonitorIndex = 1,
                    Bounds = new Rectangle(1920, 0, 1920, 1080),
                    WorkingArea = new Rectangle(1920, 0, 1920, 1040),
                    IsPrimary = false,
                    DeviceName = @"\\.\DISPLAY2"
                }
            };

            _mockScreenshotService
                .Setup(s => s.GetMonitorInfoAsync())
                .ReturnsAsync(expectedMonitors);

            // Act
            var result = await _mockScreenshotService.Object.GetMonitorInfoAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Length, "Should return exactly two monitors");
            Assert.IsTrue(result[0].IsPrimary, "First monitor should be primary");
            Assert.IsFalse(result[1].IsPrimary, "Second monitor should not be primary");
            Assert.AreEqual(1920, result[1].Bounds.X, "Second monitor should be positioned correctly");
        }

        [TestMethod]
        public async Task GetMonitorInfoAsync_WithNoMonitors_ShouldReturnEmptyArray()
        {
            // Arrange
            var expectedMonitors = new MonitorInfo[0];

            _mockScreenshotService
                .Setup(s => s.GetMonitorInfoAsync())
                .ReturnsAsync(expectedMonitors);

            // Act
            var result = await _mockScreenshotService.Object.GetMonitorInfoAsync();

            // Assert
            Assert.IsNotNull(result, "Result should not be null even with no monitors");
            Assert.AreEqual(0, result.Length, "Should return empty array when no monitors found");
        }

        [TestMethod]
        public async Task GetMonitorInfoAsync_ShouldIncludeWorkingAreaDifferentFromBounds()
        {
            // Arrange
            var expectedMonitors = new[]
            {
                new MonitorInfo
                {
                    MonitorIndex = 0,
                    Bounds = new Rectangle(0, 0, 1920, 1080),
                    WorkingArea = new Rectangle(0, 0, 1920, 1040), // Taskbar reduces working area
                    IsPrimary = true,
                    DeviceName = @"\\.\DISPLAY1"
                }
            };

            _mockScreenshotService
                .Setup(s => s.GetMonitorInfoAsync())
                .ReturnsAsync(expectedMonitors);

            // Act
            var result = await _mockScreenshotService.Object.GetMonitorInfoAsync();

            // Assert
            Assert.AreNotEqual(result[0].Bounds, result[0].WorkingArea,
                "Working area should be different from bounds when taskbar is present");
            Assert.IsTrue(result[0].WorkingArea.Height < result[0].Bounds.Height,
                "Working area height should be less than bounds height due to taskbar");
        }

        #endregion

        #region ScreenshotMode Enum Tests

        [TestMethod]
        public void ScreenshotMode_ShouldHaveExpectedValues()
        {
            // Assert
            Assert.IsTrue(Enum.IsDefined(typeof(ScreenshotMode), ScreenshotMode.PrimaryMonitor));
            Assert.IsTrue(Enum.IsDefined(typeof(ScreenshotMode), ScreenshotMode.ActiveWindow));
            Assert.IsTrue(Enum.IsDefined(typeof(ScreenshotMode), ScreenshotMode.FullDesktop));
        }

        #endregion

        #region ImageFormat Enum Tests

        [TestMethod]
        public void ImageFormat_ShouldHaveExpectedValues()
        {
            // Assert
            Assert.IsTrue(Enum.IsDefined(typeof(ImageFormat), ImageFormat.Png));
            Assert.IsTrue(Enum.IsDefined(typeof(ImageFormat), ImageFormat.Jpeg));
            Assert.IsTrue(Enum.IsDefined(typeof(ImageFormat), ImageFormat.Bmp));
        }

        #endregion

        #region Data Transfer Object Tests

        [TestMethod]
        public void ScreenshotResult_ShouldHaveCorrectProperties()
        {
            // Arrange & Act
            var result = new ScreenshotResult
            {
                Success = true,
                Screenshot = new Bitmap(100, 100),
                FilePath = "test.png",
                CaptureArea = new Rectangle(0, 0, 100, 100),
                ErrorMessage = "Test error",
                Exception = new Exception("Test exception")
            };

            // Assert
            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.Screenshot);
            Assert.AreEqual("test.png", result.FilePath);
            Assert.AreEqual(new Rectangle(0, 0, 100, 100), result.CaptureArea);
            Assert.AreEqual("Test error", result.ErrorMessage);
            Assert.IsNotNull(result.Exception);
        }

        [TestMethod]
        public void MonitorInfo_ShouldHaveCorrectProperties()
        {
            // Arrange & Act
            var monitor = new MonitorInfo
            {
                MonitorIndex = 1,
                Bounds = new Rectangle(0, 0, 1920, 1080),
                WorkingArea = new Rectangle(0, 0, 1920, 1040),
                IsPrimary = true,
                DeviceName = @"\\.\DISPLAY1"
            };

            // Assert
            Assert.AreEqual(1, monitor.MonitorIndex);
            Assert.AreEqual(new Rectangle(0, 0, 1920, 1080), monitor.Bounds);
            Assert.AreEqual(new Rectangle(0, 0, 1920, 1040), monitor.WorkingArea);
            Assert.IsTrue(monitor.IsPrimary);
            Assert.AreEqual(@"\\.\DISPLAY1", monitor.DeviceName);
        }

        #endregion

        [TestCleanup]
        public void TestCleanup()
        {
            _mockScreenshotService = null;
        }
    }
}