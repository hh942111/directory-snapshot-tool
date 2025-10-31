using System;
using System.Threading.Tasks;
using System.Drawing;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for screenshot capture functionality
    /// </summary>
    public interface IScreenshotService
    {
        /// <summary>
        /// Captures a screenshot based on current configuration
        /// </summary>
        /// <param name="mode">Screenshot capture mode</param>
        /// <returns>Screenshot capture result</returns>
        Task<ScreenshotResult> CaptureScreenshotAsync(ScreenshotMode mode = ScreenshotMode.PrimaryMonitor);

        /// <summary>
        /// Captures screenshot of the primary monitor
        /// </summary>
        /// <returns>Screenshot capture result</returns>
        Task<ScreenshotResult> CapturePrimaryMonitorAsync();

        /// <summary>
        /// Captures screenshot of the active window
        /// </summary>
        /// <returns>Screenshot capture result</returns>
        Task<ScreenshotResult> CaptureActiveWindowAsync();

        /// <summary>
        /// Captures screenshot of all monitors (full desktop)
        /// </summary>
        /// <returns>Screenshot capture result</returns>
        Task<ScreenshotResult> CaptureFullDesktopAsync();

        /// <summary>
        /// Creates a thumbnail from a screenshot
        /// </summary>
        /// <param name="screenshotPath">Path to original screenshot</param>
        /// <param name="thumbnailPath">Path to save thumbnail</param>
        /// <param name="maxWidth">Maximum thumbnail width (default 256px)</param>
        /// <returns>True if thumbnail created successfully</returns>
        Task<bool> CreateThumbnailAsync(string screenshotPath, string thumbnailPath, int maxWidth = 256);

        /// <summary>
        /// Saves a screenshot to the specified path
        /// </summary>
        /// <param name="bitmap">Screenshot bitmap</param>
        /// <param name="filePath">Target file path</param>
        /// <param name="format">Image format (PNG, JPEG)</param>
        /// <returns>True if saved successfully</returns>
        Task<bool> SaveScreenshotAsync(Bitmap bitmap, string filePath, ImageFormat format = ImageFormat.Png);

        /// <summary>
        /// Gets information about available monitors
        /// </summary>
        /// <returns>Monitor information</returns>
        Task<MonitorInfo[]> GetMonitorInfoAsync();
    }

    public class ScreenshotResult
    {
        public bool Success { get; set; }
        public Bitmap Screenshot { get; set; }
        public string FilePath { get; set; }
        public Rectangle CaptureArea { get; set; }
        public string ErrorMessage { get; set; }
        public Exception Exception { get; set; }
    }

    public class MonitorInfo
    {
        public int MonitorIndex { get; set; }
        public Rectangle Bounds { get; set; }
        public Rectangle WorkingArea { get; set; }
        public bool IsPrimary { get; set; }
        public string DeviceName { get; set; }
    }

    public enum ScreenshotMode
    {
        PrimaryMonitor,
        ActiveWindow,
        FullDesktop
    }

    public enum ImageFormat
    {
        Png,
        Jpeg,
        Bmp
    }
}