using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DirectorySnapshot.App.Helpers;
using DirectorySnapshot.App.Models;

namespace DirectorySnapshot.App
{
    public partial class NotificationWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private DispatcherTimer? _autoCloseTimer;
        private readonly NotificationPosition _position;
        private readonly int _displayDurationSeconds;
        private readonly string _soundPath;
        private IntPtr _previousForegroundWindow;

        public NotificationWindow(string title, string message, NotificationPosition position, int displayDurationSeconds, string soundPath)
        {
            InitializeComponent();

            _position = position;
            _displayDurationSeconds = displayDurationSeconds;
            _soundPath = soundPath;

            TitleText.Text = title;
            MessageText.Text = message;

            // 保存当前前台窗口
            _previousForegroundWindow = GetForegroundWindow();

            // 关键设置：窗口显示但不激活（不抢焦点）
            ShowActivated = false;

            // 设置窗口位置
            SetWindowPosition();

            // 窗口加载后开始动画
            Loaded += NotificationWindow_Loaded;
        }

        private void NotificationWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 播放滑入动画
            PlaySlideInAnimation();

            // 设置自动关闭定时器
            SetupAutoCloseTimer();

            // 立即将焦点还给原先的窗口
            RestorePreviousFocus();
        }

        private void RestorePreviousFocus()
        {
            if (_previousForegroundWindow != IntPtr.Zero)
            {
                // 延迟一小段时间再恢复焦点，确保通知窗口已完全显示
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    SetForegroundWindow(_previousForegroundWindow);
                }), DispatcherPriority.Background);
            }
        }

        /// <summary>
        /// 设置窗口位置
        /// </summary>
        private void SetWindowPosition()
        {
            var workArea = SystemParameters.WorkArea;
            const double margin = 20; // 距离屏幕边缘的边距

            switch (_position)
            {
                case NotificationPosition.BottomRight:
                    Left = workArea.Right - Width - margin;
                    Top = workArea.Bottom - Height - margin;
                    break;

                case NotificationPosition.TopLeft:
                    Left = workArea.Left + margin;
                    Top = workArea.Top + margin;
                    break;

                case NotificationPosition.TopCenter:
                    Left = (workArea.Width - Width) / 2 + workArea.Left;
                    Top = workArea.Top + margin;
                    break;
            }
        }

        /// <summary>
        /// 播放滑入动画
        /// </summary>
        private void PlaySlideInAnimation()
        {
            var duration = TimeSpan.FromMilliseconds(300);
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

            // 根据位置确定滑动方向
            double fromValue = 0;
            string propertyName = "";

            switch (_position)
            {
                case NotificationPosition.BottomRight:
                    // 从右侧滑入
                    propertyName = "Left";
                    fromValue = Left + Width;
                    break;

                case NotificationPosition.TopLeft:
                    // 从左侧滑入
                    propertyName = "Left";
                    fromValue = Left - Width;
                    break;

                case NotificationPosition.TopCenter:
                    // 从顶部滑入
                    propertyName = "Top";
                    fromValue = Top - Height;
                    break;
            }

            var slideAnimation = new DoubleAnimation
            {
                From = fromValue,
                To = propertyName == "Left" ? Left : Top,
                Duration = duration,
                EasingFunction = easing
            };

            // 同时播放淡入动画
            var fadeInAnimation = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = duration
            };

            BeginAnimation(propertyName == "Left" ? LeftProperty : TopProperty, slideAnimation);
            BeginAnimation(OpacityProperty, fadeInAnimation);
        }

        /// <summary>
        /// 播放滑出动画并关闭窗口
        /// </summary>
        private void PlaySlideOutAndClose()
        {
            var duration = TimeSpan.FromMilliseconds(200);
            var easing = new CubicEase { EasingMode = EasingMode.EaseIn };

            // 根据位置确定滑出方向
            double toValue = 0;
            string propertyName = "";

            switch (_position)
            {
                case NotificationPosition.BottomRight:
                    // 向右滑出
                    propertyName = "Left";
                    toValue = Left + Width;
                    break;

                case NotificationPosition.TopLeft:
                    // 向左滑出
                    propertyName = "Left";
                    toValue = Left - Width;
                    break;

                case NotificationPosition.TopCenter:
                    // 向上滑出
                    propertyName = "Top";
                    toValue = Top - Height;
                    break;
            }

            var slideAnimation = new DoubleAnimation
            {
                From = propertyName == "Left" ? Left : Top,
                To = toValue,
                Duration = duration,
                EasingFunction = easing
            };

            // 同时播放淡出动画
            var fadeOutAnimation = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = duration
            };

            slideAnimation.Completed += (s, e) => Close();

            BeginAnimation(propertyName == "Left" ? LeftProperty : TopProperty, slideAnimation);
            BeginAnimation(OpacityProperty, fadeOutAnimation);
        }

        /// <summary>
        /// 设置自动关闭定时器
        /// </summary>
        private void SetupAutoCloseTimer()
        {
            _autoCloseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(_displayDurationSeconds)
            };
            _autoCloseTimer.Tick += (s, e) =>
            {
                _autoCloseTimer?.Stop();
                PlaySlideOutAndClose();
            };
            _autoCloseTimer.Start();
        }

        /// <summary>
        /// 播放通知声音
        /// </summary>
        public void PlayNotificationSound()
        {
            AudioHelper.PlayNotificationSound(_soundPath);
        }

        /// <summary>
        /// 显示通知窗口（使用配置中的设置）
        /// </summary>
        public static void ShowNotification(string title, string message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                // 从配置读取设置
                var config = AppConfig.Load();
                var position = (NotificationPosition)config.NotificationPosition;

                // 不再播放语音，由调用方控制
                var notification = new NotificationWindow(title, message, position, 3, "");
                notification.Show();
            });
        }

        /// <summary>
        /// 显示通知窗口（手动指定参数，用于测试或特殊场景）
        /// </summary>
        public static void ShowNotification(string title, string message, NotificationPosition position, int displayDurationSeconds, bool playSound)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                // 不再播放语音，由调用方控制
                var notification = new NotificationWindow(title, message, position, displayDurationSeconds, "");
                notification.Show();
            });
        }
    }
}
