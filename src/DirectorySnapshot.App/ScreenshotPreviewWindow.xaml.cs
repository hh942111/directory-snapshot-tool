using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace DirectorySnapshot.App;

public partial class ScreenshotPreviewWindow : Window
{
    public ScreenshotPreviewWindow(string snapshotName, string snapshotTitle, string snapshotInfo, string screenshotPath)
    {
        InitializeComponent();
        LoadScreenshot(snapshotTitle, snapshotInfo, screenshotPath);
    }

    private void LoadScreenshot(string title, string info, string screenshotPath)
    {
        // 设置标题和信息
        SnapshotTitleText.Text = title;
        SnapshotInfoText.Text = info;

        // 加载截图
        try
        {
            if (File.Exists(screenshotPath))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(screenshotPath);
                bitmap.EndInit();
                ScreenshotImage.Source = bitmap;
            }
            else
            {
                // 如果截图不存在，显示占位符
                SnapshotInfoText.Text += " (截图文件不存在)";
            }
        }
        catch (Exception ex)
        {
            SnapshotInfoText.Text += $" (截图加载失败: {ex.Message})";
        }
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}