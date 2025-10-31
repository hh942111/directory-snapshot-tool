using System;
using System.IO;
using System.Media;
using System.Windows.Media;
using System.Windows.Threading;

namespace DirectorySnapshot.App.Helpers
{
    public static class AudioHelper
    {
        /// <summary>
        /// 播放通知声音，支持wav、mp3和m4a格式，最长播放3秒
        /// </summary>
        /// <param name="soundPath">音频文件路径，空字符串表示使用系统默认声音</param>
        public static void PlayNotificationSound(string soundPath)
        {
            try
            {
                // 空路径使用系统默认声音
                if (string.IsNullOrWhiteSpace(soundPath))
                {
                    SystemSounds.Asterisk.Play();
                    return;
                }

                // 检查文件是否存在
                if (!File.Exists(soundPath))
                {
                    SystemSounds.Asterisk.Play();
                    return;
                }

                var extension = Path.GetExtension(soundPath).ToLower();

                if (extension == ".wav")
                {
                    // WAV文件使用SoundPlayer
                    using (var player = new SoundPlayer(soundPath))
                    {
                        player.Play();
                    }
                }
                else if (extension == ".mp3" || extension == ".m4a")
                {
                    // MP3和M4A文件使用MediaPlayer
                    var mediaPlayer = new MediaPlayer();
                    mediaPlayer.Open(new Uri(soundPath, UriKind.Absolute));
                    mediaPlayer.Play();

                    // 创建定时器，3秒后停止播放
                    var timer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromSeconds(3)
                    };
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        mediaPlayer.Stop();
                        mediaPlayer.Close();
                    };
                    timer.Start();
                }
                else
                {
                    // 不支持的格式，使用系统默认声音
                    SystemSounds.Asterisk.Play();
                }
            }
            catch
            {
                // 播放失败时使用系统默认声音
                try
                {
                    SystemSounds.Asterisk.Play();
                }
                catch
                {
                    // 静默处理
                }
            }
        }
    }
}
