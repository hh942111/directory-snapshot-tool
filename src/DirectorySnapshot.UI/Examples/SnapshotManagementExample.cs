using System;
using System.Windows;
using DirectorySnapshot.UI.Views;

namespace DirectorySnapshot.UI.Examples
{
    /// <summary>
    /// 快照管理对话框的使用示例
    /// </summary>
    public static class SnapshotManagementExample
    {
        /// <summary>
        /// 显示快照管理对话框
        /// </summary>
        /// <param name="owner">父窗口</param>
        /// <returns>对话框结果</returns>
        public static bool? ShowSnapshotManagementDialog(Window owner = null)
        {
            try
            {
                var dialog = new SnapshotManagementDialog();

                if (owner != null)
                {
                    dialog.Owner = owner;
                    dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                else
                {
                    dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }

                // 可选: 设置初始搜索文本
                // dialog.FocusSearchBox();

                return dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开快照管理对话框: {ex.Message}",
                              "错误",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
                return false;
            }
        }

        /// <summary>
        /// 在主窗口中显示快照管理对话框的示例
        /// </summary>
        public static void Example_ShowFromMainWindow()
        {
            // 在主窗口的菜单点击事件中调用
            var result = ShowSnapshotManagementDialog(Application.Current.MainWindow);

            if (result == true)
            {
                // 用户完成了快照操作
                MessageBox.Show("快照操作完成", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        /// <summary>
        /// 独立显示快照管理对话框的示例
        /// </summary>
        public static void Example_ShowStandalone()
        {
            // 作为独立应用程序使用
            var app = new Application();
            var dialog = new SnapshotManagementDialog();

            app.Run(dialog);
        }

        /// <summary>
        /// 预设搜索条件显示快照管理对话框的示例
        /// </summary>
        /// <param name="searchText">预设的搜索文本</param>
        /// <param name="filterTags">预设的标签筛选</param>
        public static bool? ShowWithPresetFilters(string searchText = null, string filterTags = null)
        {
            try
            {
                var dialog = new SnapshotManagementDialog();

                // 设置预设筛选条件
                if (dialog.DataContext is ViewModels.SnapshotManagementViewModel viewModel)
                {
                    if (!string.IsNullOrEmpty(searchText))
                        viewModel.SearchText = searchText;

                    if (!string.IsNullOrEmpty(filterTags))
                        viewModel.FilterTags = filterTags;
                }

                return dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开快照管理对话框: {ex.Message}",
                              "错误",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
                return false;
            }
        }
    }
}