using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DirectorySnapshot.UI.ViewModels;

namespace DirectorySnapshot.UI.Views
{
    /// <summary>
    /// SnapshotManagementDialog.xaml 的交互逻辑
    /// </summary>
    public partial class SnapshotManagementDialog : Window
    {
        private SnapshotManagementViewModel ViewModel => DataContext as SnapshotManagementViewModel;

        public SnapshotManagementDialog()
        {
            InitializeComponent();

            // Setup window properties
            SetupWindow();

            // Setup event handlers
            SetupEventHandlers();

            // Setup additional keyboard shortcuts
            SetupKeyboardShortcuts();
        }

        private void SetupWindow()
        {
            // Enable window transparency and effects
            AllowsTransparency = false;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;

            // Set window icon if available
            try
            {
                // Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/snapshot-icon.ico"));
            }
            catch
            {
                // Icon not found, continue without it
            }
        }

        private void SetupEventHandlers()
        {
            // Handle window closing
            Closing += SnapshotManagementDialog_Closing;

            // Handle ListView selection changes for compare mode
            SnapshotsListView.SelectionChanged += SnapshotsListView_SelectionChanged;

            // Handle double-click to open snapshot details
            SnapshotsListView.MouseDoubleClick += SnapshotsListView_MouseDoubleClick;

            // Handle right-click context menu
            SnapshotsListView.ContextMenuOpening += SnapshotsListView_ContextMenuOpening;

            // Handle drag and drop for importing snapshots
            AllowDrop = true;
            Drop += SnapshotManagementDialog_Drop;
            DragEnter += SnapshotManagementDialog_DragEnter;
        }

        private void SetupKeyboardShortcuts()
        {
            // Additional keyboard shortcuts that aren't handled by InputBindings
            KeyDown += SnapshotManagementDialog_KeyDown;
        }

        #region Event Handlers

        private void SnapshotManagementDialog_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Save window state
            try
            {
                Properties.Settings.Default.SnapshotDialogWidth = Width;
                Properties.Settings.Default.SnapshotDialogHeight = Height;
                Properties.Settings.Default.SnapshotDialogWindowState = WindowState;
                Properties.Settings.Default.Save();
            }
            catch
            {
                // Settings not available, continue
            }
        }

        private void SnapshotsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ViewModel == null) return;

            // Handle compare mode selection
            if (ViewModel.IsCompareMode)
            {
                var selectedSnapshots = SnapshotsListView.SelectedItems.Cast<SnapshotItemViewModel>().ToList();

                if (selectedSnapshots.Count >= 1)
                {
                    ViewModel.SelectedSnapshot = selectedSnapshots[0];
                }

                if (selectedSnapshots.Count >= 2)
                {
                    ViewModel.SecondSelectedSnapshot = selectedSnapshots[1];
                }
                else
                {
                    ViewModel.SecondSelectedSnapshot = null;
                }

                // Limit selection to 2 items in compare mode
                if (selectedSnapshots.Count > 2)
                {
                    SnapshotsListView.SelectedItems.Clear();
                    SnapshotsListView.SelectedItems.Add(selectedSnapshots[0]);
                    SnapshotsListView.SelectedItems.Add(selectedSnapshots[1]);
                }
            }
            else
            {
                // Normal mode - single selection
                ViewModel.SecondSelectedSnapshot = null;
            }

            // Update selected snapshots collection for batch operations
            ViewModel.SelectedSnapshots.Clear();
            foreach (var item in SnapshotsListView.SelectedItems.Cast<SnapshotItemViewModel>())
            {
                ViewModel.SelectedSnapshots.Add(item);
                item.IsSelected = true;
            }

            // Update unselected items
            foreach (var item in ViewModel.Snapshots.Except(ViewModel.SelectedSnapshots))
            {
                item.IsSelected = false;
            }
        }

        private void SnapshotsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ViewModel?.SelectedSnapshot != null)
            {
                // Double-click to restore snapshot (with confirmation)
                if (ViewModel.RestoreSnapshotCommand.CanExecute(null))
                {
                    ViewModel.RestoreSnapshotCommand.Execute(null);
                }
            }
        }

        private void SnapshotsListView_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            // Create dynamic context menu
            var contextMenu = CreateContextMenu();
            SnapshotsListView.ContextMenu = contextMenu;
        }

        private ContextMenu CreateContextMenu()
        {
            var contextMenu = new ContextMenu();

            if (ViewModel?.SelectedSnapshot != null)
            {
                // Restore
                var restoreItem = new MenuItem
                {
                    Header = "恢复快照",
                    Command = ViewModel.RestoreSnapshotCommand,
                    Icon = CreateMenuIcon("🔄")
                };
                contextMenu.Items.Add(restoreItem);

                contextMenu.Items.Add(new Separator());

                // Rename
                var renameItem = new MenuItem
                {
                    Header = "重命名",
                    Command = ViewModel.RenameSnapshotCommand,
                    Icon = CreateMenuIcon("✏️"),
                    InputGestureText = "F2"
                };
                contextMenu.Items.Add(renameItem);

                // Duplicate
                var duplicateItem = new MenuItem
                {
                    Header = "复制",
                    Command = ViewModel.DuplicateSnapshotCommand,
                    Icon = CreateMenuIcon("📋")
                };
                contextMenu.Items.Add(duplicateItem);

                contextMenu.Items.Add(new Separator());

                // Export
                var exportItem = new MenuItem
                {
                    Header = "导出",
                    Command = ViewModel.ExportSnapshotCommand,
                    Icon = CreateMenuIcon("📤"),
                    InputGestureText = "Ctrl+E"
                };
                contextMenu.Items.Add(exportItem);

                // Open location
                var openLocationItem = new MenuItem
                {
                    Header = "打开文件位置",
                    Command = ViewModel.OpenSnapshotLocationCommand,
                    Icon = CreateMenuIcon("📁")
                };
                contextMenu.Items.Add(openLocationItem);

                contextMenu.Items.Add(new Separator());

                // Delete
                var deleteItem = new MenuItem
                {
                    Header = "删除",
                    Command = ViewModel.DeleteSnapshotCommand,
                    Icon = CreateMenuIcon("🗑️"),
                    InputGestureText = "Delete"
                };
                contextMenu.Items.Add(deleteItem);

                // Compare (if compare mode is enabled and another snapshot is selected)
                if (ViewModel.IsCompareMode && ViewModel.CanCompareSnapshots)
                {
                    contextMenu.Items.Add(new Separator());
                    var compareItem = new MenuItem
                    {
                        Header = "比较快照",
                        Command = ViewModel.CompareSnapshotsCommand,
                        Icon = CreateMenuIcon("⚖️"),
                        InputGestureText = "Ctrl+C"
                    };
                    contextMenu.Items.Add(compareItem);
                }
            }

            // Batch operations (if multiple items selected)
            if (ViewModel?.SelectedSnapshots.Count > 1)
            {
                if (contextMenu.Items.Count > 0)
                    contextMenu.Items.Add(new Separator());

                var batchExportItem = new MenuItem
                {
                    Header = $"批量导出 ({ViewModel.SelectedSnapshots.Count} 个)",
                    Command = ViewModel.ExportSelectedSnapshotsCommand,
                    Icon = CreateMenuIcon("📦")
                };
                contextMenu.Items.Add(batchExportItem);

                var batchDeleteItem = new MenuItem
                {
                    Header = $"批量删除 ({ViewModel.SelectedSnapshots.Count} 个)",
                    Command = ViewModel.DeleteSelectedSnapshotsCommand,
                    Icon = CreateMenuIcon("🗑️")
                };
                contextMenu.Items.Add(batchDeleteItem);
            }

            // General operations
            if (contextMenu.Items.Count > 0)
                contextMenu.Items.Add(new Separator());

            var refreshItem = new MenuItem
            {
                Header = "刷新",
                Command = ViewModel?.RefreshSnapshotsCommand,
                Icon = CreateMenuIcon("🔄"),
                InputGestureText = "F5"
            };
            contextMenu.Items.Add(refreshItem);

            var selectAllItem = new MenuItem
            {
                Header = "全选",
                Command = ViewModel?.SelectAllCommand,
                Icon = CreateMenuIcon("☑️"),
                InputGestureText = "Ctrl+A"
            };
            contextMenu.Items.Add(selectAllItem);

            return contextMenu;
        }

        private TextBlock CreateMenuIcon(string emoji)
        {
            return new TextBlock
            {
                Text = emoji,
                FontSize = 12
            };
        }

        private void SnapshotManagementDialog_KeyDown(object sender, KeyEventArgs e)
        {
            // Handle additional keyboard shortcuts
            switch (e.Key)
            {
                case Key.Escape:
                    if (ViewModel?.IsCompareMode == true)
                    {
                        ViewModel.IsCompareMode = false;
                        e.Handled = true;
                    }
                    else
                    {
                        Close();
                    }
                    break;

                case Key.Enter:
                    if (ViewModel?.SelectedSnapshot != null && ViewModel.CanRestoreSnapshot)
                    {
                        ViewModel.RestoreSnapshotCommand.Execute(null);
                        e.Handled = true;
                    }
                    break;

                case Key.Space:
                    if (ViewModel?.SelectedSnapshot != null)
                    {
                        // Toggle selection for batch operations
                        ViewModel.SelectedSnapshot.IsSelected = !ViewModel.SelectedSnapshot.IsSelected;
                        e.Handled = true;
                    }
                    break;

                case Key.N:
                    if (e.KeyboardDevice.Modifiers == ModifierKeys.Control)
                    {
                        NewSnapshot_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                    }
                    break;
            }
        }

        private void SnapshotManagementDialog_DragEnter(object sender, DragEventArgs e)
        {
            // Check if the dragged data contains files
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                // Check if any files have snapshot extensions
                bool hasSnapshotFiles = files.Any(file =>
                    file.EndsWith(".snap", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".snapshot", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

                if (hasSnapshotFiles)
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void SnapshotManagementDialog_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                // Filter snapshot files
                var snapshotFiles = files.Where(file =>
                    file.EndsWith(".snap", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".snapshot", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)).ToList();

                if (snapshotFiles.Any())
                {
                    // TODO: Implement import logic for dropped files
                    MessageBox.Show($"准备导入 {snapshotFiles.Count} 个快照文件。\n\n文件:\n{string.Join("\n", snapshotFiles.Take(5))}" +
                                  (snapshotFiles.Count > 5 ? $"\n...以及其他 {snapshotFiles.Count - 5} 个文件" : ""),
                                  "导入快照", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Execute import command
                    ViewModel?.ImportSnapshotsCommand.Execute(null);
                }
            }
        }

        private void NewSnapshot_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement new snapshot creation
            MessageBox.Show("新建快照功能将在后续版本中实现。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// 恢复窗口状态
        /// </summary>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            try
            {
                // Restore window size and state
                if (Properties.Settings.Default.SnapshotDialogWidth > 0)
                {
                    Width = Properties.Settings.Default.SnapshotDialogWidth;
                }

                if (Properties.Settings.Default.SnapshotDialogHeight > 0)
                {
                    Height = Properties.Settings.Default.SnapshotDialogHeight;
                }

                if (Properties.Settings.Default.SnapshotDialogWindowState != WindowState.Minimized)
                {
                    WindowState = Properties.Settings.Default.SnapshotDialogWindowState;
                }
            }
            catch
            {
                // Settings not available, use defaults
            }
        }

        /// <summary>
        /// 设置焦点到搜索框
        /// </summary>
        public void FocusSearchBox()
        {
            // Find the search TextBox and focus it
            var searchBox = FindName("SearchTextBox") as TextBox;
            searchBox?.Focus();
        }

        /// <summary>
        /// 获取选中的快照
        /// </summary>
        /// <returns>选中的快照列表</returns>
        public List<SnapshotItemViewModel> GetSelectedSnapshots()
        {
            return SnapshotsListView.SelectedItems.Cast<SnapshotItemViewModel>().ToList();
        }

        /// <summary>
        /// 设置选中的快照
        /// </summary>
        /// <param name="snapshots">要选中的快照列表</param>
        public void SetSelectedSnapshots(IEnumerable<SnapshotItemViewModel> snapshots)
        {
            SnapshotsListView.SelectedItems.Clear();
            foreach (var snapshot in snapshots)
            {
                SnapshotsListView.SelectedItems.Add(snapshot);
            }
        }

        /// <summary>
        /// 刷新快照列表
        /// </summary>
        public void RefreshSnapshots()
        {
            ViewModel?.RefreshSnapshotsCommand.Execute(null);
        }

        #endregion
    }

    #region Custom Settings Class (if not available)
    // This is a placeholder for settings. In a real application, you would use
    // proper application settings or a configuration system.
    public static class Properties
    {
        public static class Settings
        {
            private static readonly SettingsImplementation _default = new SettingsImplementation();
            public static SettingsImplementation Default => _default;
        }
    }

    public class SettingsImplementation
    {
        public double SnapshotDialogWidth { get; set; } = 1200;
        public double SnapshotDialogHeight { get; set; } = 800;
        public WindowState SnapshotDialogWindowState { get; set; } = WindowState.Normal;

        public void Save()
        {
            // TODO: Implement actual settings persistence
        }
    }
    #endregion
}