using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DirectorySnapshot.App.Models;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App
{
    /// <summary>
    /// 脚本编辑器窗口
    /// </summary>
    public partial class ScriptEditorWindow : Window
    {
        private readonly ObservableCollection<ScriptInfo> _scripts = new ObservableCollection<ScriptInfo>();
        private ScriptInfo? _currentScript = null;
        private bool _isTextChanging = false;
        private readonly DispatcherTimer _autoSaveTimer;

        public ScriptEditorWindow()
        {
            InitializeComponent();

            // 初始化自动保存定时器（1秒后保存）
            _autoSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _autoSaveTimer.Tick += AutoSaveTimer_Tick;

            LoadScripts();
            LogMessage("脚本编辑器已就绪");
        }

        #region 脚本列表管理

        /// <summary>
        /// 加载所有脚本
        /// </summary>
        private void LoadScripts()
        {
            _scripts.Clear();
            var scripts = ScriptManager.Instance.GetAllScripts();
            foreach (var script in scripts)
            {
                _scripts.Add(script);
            }

            ScriptListBox.ItemsSource = _scripts;

            // 如果有脚本，自动选择第一个
            if (_scripts.Count > 0)
            {
                ScriptListBox.SelectedIndex = 0;
            }
            else
            {
                CurrentScriptNameText.Text = "(未选择)";
                ScriptTextBox.Text = "";
                ScriptTextBox.IsEnabled = false;
            }
        }

        /// <summary>
        /// 刷新脚本列表
        /// </summary>
        private void RefreshScriptList()
        {
            var selectedScript = _currentScript;
            LoadScripts();

            // 重新选择之前选中的脚本
            if (selectedScript != null)
            {
                var script = _scripts.FirstOrDefault(s => s.Name == selectedScript.Name);
                if (script != null)
                {
                    ScriptListBox.SelectedItem = script;
                }
            }
        }

        /// <summary>
        /// 脚本列表选择变化
        /// </summary>
        private void ScriptListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ScriptListBox.SelectedItem is ScriptInfo selectedScript)
            {
                LoadScriptToEditor(selectedScript);
            }
        }

        /// <summary>
        /// 加载脚本到编辑器
        /// </summary>
        private void LoadScriptToEditor(ScriptInfo script)
        {
            // 保存当前脚本（如果有的话）
            if (_currentScript != null)
            {
                SaveCurrentScript();
            }

            _currentScript = script;
            _isTextChanging = true;
            ScriptTextBox.Text = script.Content;
            _isTextChanging = false;

            CurrentScriptNameText.Text = script.Name;
            UnsavedIndicator.Visibility = Visibility.Collapsed;
            ScriptTextBox.IsEnabled = true;

            LogMessage($"已加载脚本: {script.Name}");
        }

        #endregion

        #region 按钮事件处理

        /// <summary>
        /// 新建脚本
        /// </summary>
        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            // 检查数量限制
            if (_scripts.Count >= ScriptManager.MaxScriptsCount)
            {
                System.Windows.MessageBox.Show($"已达到最大脚本数量限制（{ScriptManager.MaxScriptsCount}个）", "无法新建",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 弹出对话框输入脚本名
            var dialog = new NewScriptDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                var scriptName = dialog.ScriptName;

                // 创建脚本
                if (ScriptManager.Instance.CreateScript(scriptName, GetDefaultScriptContent()))
                {
                    LogMessage($"创建脚本成功: {scriptName}");
                    RefreshScriptList();

                    // 选择新创建的脚本
                    var newScript = _scripts.FirstOrDefault(s => s.Name == scriptName);
                    if (newScript != null)
                    {
                        ScriptListBox.SelectedItem = newScript;
                    }
                }
                else
                {
                    System.Windows.MessageBox.Show("创建脚本失败，请检查日志", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 导入脚本（从txt文件）
        /// </summary>
        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentScript == null)
            {
                System.Windows.MessageBox.Show("请先选择一个脚本", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 确认是否覆盖
            var result = System.Windows.MessageBox.Show(
                $"导入将会覆盖当前脚本 \"{_currentScript.Name}\" 的内容，是否继续？",
                "确认导入", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            // 选择文件
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                Title = "导入脚本"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var content = File.ReadAllText(openFileDialog.FileName);
                    _isTextChanging = true;
                    ScriptTextBox.Text = content;
                    _isTextChanging = false;

                    SaveCurrentScript();
                    LogMessage($"导入脚本成功: {openFileDialog.FileName}");
                    System.Windows.MessageBox.Show("导入成功", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    LogMessage($"导入脚本失败: {ex.Message}");
                    System.Windows.MessageBox.Show($"导入失败: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 导出脚本（到txt文件）
        /// </summary>
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentScript == null)
            {
                System.Windows.MessageBox.Show("请先选择一个脚本", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 先保存当前编辑
            SaveCurrentScript();

            // 选择保存位置
            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                Title = "导出脚本",
                FileName = $"{_currentScript.Name}.txt"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(saveFileDialog.FileName, _currentScript.Content);
                    LogMessage($"导出脚本成功: {saveFileDialog.FileName}");
                    System.Windows.MessageBox.Show("导出成功", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    LogMessage($"导出脚本失败: {ex.Message}");
                    System.Windows.MessageBox.Show($"导出失败: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 验证脚本
        /// </summary>
        private void ValidateButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentScript == null)
            {
                System.Windows.MessageBox.Show("请先选择一个脚本", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveCurrentScript();
            var script = ScriptTextBox.Text;

            LogMessage("========== 开始验证脚本 ==========");

            var engine = new ScriptEngine();
            var result = engine.ValidateScript(script);

            if (result.IsValid)
            {
                LogMessage("✓ 脚本验证通过");
                System.Windows.MessageBox.Show("脚本验证通过！", "验证结果",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                LogMessage("✗ 脚本验证失败:");
                foreach (var error in result.Errors)
                {
                    LogMessage($"  - {error}");
                }
                System.Windows.MessageBox.Show($"脚本验证失败:\n\n{string.Join("\n", result.Errors)}",
                    "验证结果", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 测试运行脚本
        /// </summary>
        private async void TestRunButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentScript == null)
            {
                System.Windows.MessageBox.Show("请先选择一个脚本", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveCurrentScript();
            var script = ScriptTextBox.Text;

            // 先验证
            LogMessage("========== 验证脚本 ==========");
            var engine = new ScriptEngine();
            var validationResult = engine.ValidateScript(script);

            if (!validationResult.IsValid)
            {
                LogMessage("✗ 脚本验证失败:");
                foreach (var error in validationResult.Errors)
                {
                    LogMessage($"  - {error}");
                }
                System.Windows.MessageBox.Show($"脚本验证失败，无法运行:\n\n{string.Join("\n", validationResult.Errors)}",
                    "验证失败", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            LogMessage("✓ 脚本验证通过");

            // 确认执行
            var result = System.Windows.MessageBox.Show(
                "即将执行脚本，请切换到目标窗口。\n\n3秒后开始执行...",
                "测试运行", MessageBoxButton.OKCancel, MessageBoxImage.Warning);

            if (result != MessageBoxResult.OK)
                return;

            // 倒计时
            for (int i = 3; i > 0; i--)
            {
                StatusText.Text = $"倒计时: {i} 秒...";
                await Task.Delay(1000);
            }

            // 执行脚本
            LogMessage("========== 开始执行脚本 ==========");
            StatusText.Text = "执行中...";
            ProgressText.Visibility = Visibility.Visible;

            var executionResult = await engine.ExecuteAsync(script, (current, total, command) =>
            {
                Dispatcher.Invoke(() =>
                {
                    ProgressText.Text = $"执行进度: {current}/{total}";
                    LogMessage($"[{current}/{total}] {command}");
                });
            });

            ProgressText.Visibility = Visibility.Collapsed;

            if (executionResult.Success)
            {
                StatusText.Text = "执行成功";
                LogMessage("========== 脚本执行成功 ==========");
                System.Windows.MessageBox.Show("脚本执行成功！", "测试完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                StatusText.Text = "执行失败";
                LogMessage($"========== 脚本执行失败 ==========");
                LogMessage($"错误: {executionResult.ErrorMessage}");
                System.Windows.MessageBox.Show($"脚本执行失败:\n\n{executionResult.ErrorMessage}",
                    "执行失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            StatusText.Text = "就绪";
        }

        /// <summary>
        /// 流程绑定
        /// </summary>
        private void BindingButton_Click(object sender, RoutedEventArgs e)
        {
            // 先保存当前脚本
            if (_currentScript != null)
            {
                SaveCurrentScript();
            }

            var bindingWindow = new ScriptBindingWindow { Owner = this };
            if (bindingWindow.ShowDialog() == true)
            {
                LogMessage("流程绑定已更新");
                RefreshScriptList(); // 刷新列表以更新绑定状态
            }
        }

        #endregion

        #region 编辑器功能

        /// <summary>
        /// 脚本文本变化（启动自动保存定时器）
        /// </summary>
        private void ScriptTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isTextChanging || _currentScript == null)
                return;

            // 显示未保存指示器
            UnsavedIndicator.Visibility = Visibility.Visible;

            // 重启自动保存定时器
            _autoSaveTimer.Stop();
            _autoSaveTimer.Start();
        }

        /// <summary>
        /// 自动保存定时器触发
        /// </summary>
        private void AutoSaveTimer_Tick(object? sender, EventArgs e)
        {
            _autoSaveTimer.Stop();
            SaveCurrentScript();
        }

        /// <summary>
        /// 保存当前脚本
        /// </summary>
        private void SaveCurrentScript()
        {
            if (_currentScript == null)
                return;

            var newContent = ScriptTextBox.Text;
            if (_currentScript.Content != newContent)
            {
                // 验证脚本内容
                var engine = new ScriptEngine();
                var validationResult = engine.ValidateScript(newContent);

                // 更新验证状态
                _currentScript.IsValid = validationResult.IsValid;
                _currentScript.ValidationErrors = validationResult.Errors.ToList();

                if (ScriptManager.Instance.UpdateScriptContent(_currentScript.Name, newContent))
                {
                    _currentScript.Content = newContent;
                    UnsavedIndicator.Visibility = Visibility.Collapsed;

                    if (validationResult.IsValid)
                    {
                        LogMessage($"已自动保存: {_currentScript.Name}");
                    }
                    else
                    {
                        LogMessage($"⚠ 已自动保存: {_currentScript.Name} (验证失败)");
                        foreach (var error in validationResult.Errors)
                        {
                            LogMessage($"  - {error}");
                        }
                    }

                    // 强制刷新列表以更新视觉状态
                    RefreshScriptListVisuals();
                }
            }
        }

        /// <summary>
        /// 刷新脚本列表视觉状态（用于更新验证错误显示）
        /// </summary>
        private void RefreshScriptListVisuals()
        {
            // 强制ListBox刷新项目视觉状态
            ScriptListBox.Items.Refresh();
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 记录日志消息
        /// </summary>
        private void LogMessage(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            LogTextBlock.Text += $"[{timestamp}] {message}\n";
        }

        /// <summary>
        /// 获取默认脚本内容
        /// </summary>
        private string GetDefaultScriptContent()
        {
            return @"# 新建脚本
# 在此处编写您的自动化脚本

# 示例：按下ESC键
# PRESS ESC
# WAIT 500

# 示例：点击屏幕中心
# CLICK 0.5 0.5
# WAIT 200
";
        }

        /// <summary>
        /// 窗口关闭前保存当前脚本
        /// </summary>
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_currentScript != null)
            {
                SaveCurrentScript();
            }
            base.OnClosing(e);
        }

        #endregion
    }
}
