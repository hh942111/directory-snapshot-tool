using System.Linq;
using System.Windows;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App
{
    /// <summary>
    /// 新建脚本对话框
    /// </summary>
    public partial class NewScriptDialog : Window
    {
        public string ScriptName { get; private set; } = "";

        public NewScriptDialog()
        {
            InitializeComponent();
            ScriptNameTextBox.Focus();
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            var name = ScriptNameTextBox.Text.Trim();

            // 验证名称
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("脚本名不能为空");
                return;
            }

            // 检查是否只包含英文字母、数字、下划线
            if (!IsValidScriptName(name))
            {
                ShowError("脚本名只能包含英文字母、数字和下划线");
                return;
            }

            // 检查是否已存在
            if (ScriptManager.Instance.ScriptExists(name))
            {
                ShowError("脚本名已存在，请使用其他名称");
                return;
            }

            // 检查数量限制
            var scripts = ScriptManager.Instance.GetAllScripts();
            if (scripts.Count >= ScriptManager.MaxScriptsCount)
            {
                ShowError($"已达到最大脚本数量限制（{ScriptManager.MaxScriptsCount}个）");
                return;
            }

            ScriptName = name;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private bool IsValidScriptName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return name.All(c => char.IsLetterOrDigit(c) || c == '_');
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }
    }
}
