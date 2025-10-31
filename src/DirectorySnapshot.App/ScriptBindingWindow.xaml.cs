using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using DirectorySnapshot.App.Models;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App
{
    /// <summary>
    /// 流程扩展点绑定窗口
    /// </summary>
    public partial class ScriptBindingWindow : Window
    {
        private readonly ObservableCollection<BindingItem> _bindingItems = new ObservableCollection<BindingItem>();

        public ScriptBindingWindow()
        {
            InitializeComponent();
            LoadBindings();
        }

        private void LoadBindings()
        {
            var extensionPointManager = ExtensionPointManager.Instance;
            var scriptManager = ScriptManager.Instance;

            // 获取所有扩展点
            var extensionPoints = extensionPointManager.GetAllExtensionPoints();

            // 获取所有脚本名
            var scripts = scriptManager.GetAllScripts();
            var scriptNames = scripts.Select(s => s.Name).ToList();

            // 准备可用脚本列表（包括"未绑定"选项）
            var availableScripts = new List<string> { "(未绑定)" };
            availableScripts.AddRange(scriptNames);

            // 创建绑定项
            foreach (var ep in extensionPoints)
            {
                var boundScript = extensionPointManager.GetBoundScript(ep.Id);
                var selectedScript = string.IsNullOrWhiteSpace(boundScript) ? "(未绑定)" : boundScript;

                var item = new BindingItem
                {
                    ExtensionPoint = ep,
                    AvailableScripts = availableScripts,
                    SelectedScript = selectedScript,
                    ExecutionMode = ep.ExecutionMode,
                    ErrorHandling = ep.ErrorHandling
                };

                _bindingItems.Add(item);
            }

            BindingsItemsControl.ItemsSource = _bindingItems;
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            var extensionPointManager = ExtensionPointManager.Instance;

            // 收集新的绑定关系
            var newBindings = new Dictionary<string, string?>();
            foreach (var item in _bindingItems)
            {
                var scriptName = item.SelectedScript == "(未绑定)" ? null : item.SelectedScript;
                newBindings[item.ExtensionPoint.Id] = scriptName;
            }

            // 批量更新绑定
            extensionPointManager.UpdateBindings(newBindings);

            // 更新扩展点属性
            foreach (var item in _bindingItems)
            {
                extensionPointManager.UpdateExtensionPointProperties(
                    item.ExtensionPoint.Id,
                    item.ExecutionMode,
                    item.ErrorHandling);
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    /// <summary>
    /// 绑定项视图模型
    /// </summary>
    public class BindingItem : INotifyPropertyChanged
    {
        private string _selectedScript = "(未绑定)";
        private ExtensionPointExecutionMode _executionMode = ExtensionPointExecutionMode.Synchronous;
        private ExtensionPointErrorHandling _errorHandling = ExtensionPointErrorHandling.StopOnError;

        public ExtensionPoint ExtensionPoint { get; set; } = null!;
        public List<string> AvailableScripts { get; set; } = new List<string>();
        public List<string> ExecutionModes { get; set; } = new List<string> { "同步执行", "异步执行" };
        public List<string> ErrorHandlingOptions { get; set; } = new List<string> { "出错停止", "出错继续" };

        public string SelectedScript
        {
            get => _selectedScript;
            set
            {
                if (_selectedScript != value)
                {
                    _selectedScript = value;
                    OnPropertyChanged(nameof(SelectedScript));
                }
            }
        }

        public string SelectedExecutionMode
        {
            get => _executionMode == ExtensionPointExecutionMode.Synchronous ? "同步执行" : "异步执行";
            set
            {
                var newMode = value == "同步执行" ? ExtensionPointExecutionMode.Synchronous : ExtensionPointExecutionMode.Asynchronous;
                if (_executionMode != newMode)
                {
                    _executionMode = newMode;
                    OnPropertyChanged(nameof(SelectedExecutionMode));
                }
            }
        }

        public string SelectedErrorHandling
        {
            get => _errorHandling == ExtensionPointErrorHandling.StopOnError ? "出错停止" : "出错继续";
            set
            {
                var newHandling = value == "出错停止" ? ExtensionPointErrorHandling.StopOnError : ExtensionPointErrorHandling.ContinueOnError;
                if (_errorHandling != newHandling)
                {
                    _errorHandling = newHandling;
                    OnPropertyChanged(nameof(SelectedErrorHandling));
                }
            }
        }

        public ExtensionPointExecutionMode ExecutionMode
        {
            get => _executionMode;
            set
            {
                if (_executionMode != value)
                {
                    _executionMode = value;
                    OnPropertyChanged(nameof(ExecutionMode));
                    OnPropertyChanged(nameof(SelectedExecutionMode));
                }
            }
        }

        public ExtensionPointErrorHandling ErrorHandling
        {
            get => _errorHandling;
            set
            {
                if (_errorHandling != value)
                {
                    _errorHandling = value;
                    OnPropertyChanged(nameof(ErrorHandling));
                    OnPropertyChanged(nameof(SelectedErrorHandling));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
