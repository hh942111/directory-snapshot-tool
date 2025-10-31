using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using DirectorySnapshot.Desktop.ViewModels;

namespace DirectorySnapshot.Desktop.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly ILogger<MainWindow> _logger;

    public MainWindow(MainWindowViewModel viewModel, ILogger<MainWindow> logger)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeComponent();
        DataContext = _viewModel;

        // Set window properties
        Title = _viewModel.Title;

        // Handle window state changes
        StateChanged += MainWindow_StateChanged;
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;

        _logger.LogInformation("MainWindow initialized");
    }

    #region Window Events

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Restore window settings
        try
        {
            // TODO: Restore window position and size from settings
            _logger.LogInformation("MainWindow loaded");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading window settings");
        }
    }

    private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            // TODO: Save window settings
            _logger.LogInformation("MainWindow closing");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving window settings");
        }
    }

    private void MainWindow_StateChanged(object sender, EventArgs e)
    {
        // Handle window state changes for custom title bar
        if (WindowState == WindowState.Maximized)
        {
            // Adjust margins for maximized state
            Margin = new Thickness(7);
        }
        else
        {
            Margin = new Thickness(0);
        }
    }

    #endregion

    #region Custom Title Bar Events

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            // Double-click to maximize/restore
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        else
        {
            // Single-click to drag
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    #endregion

    #region Drag and Drop Support

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);

        try
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);

                foreach (var file in files)
                {
                    if (Directory.Exists(file))
                    {
                        // Add directory to the list
                        var directoryInfo = new DirectoryInfo(file);
                        if (!_viewModel.Directories.Any(d => d.FullName.Equals(file, StringComparison.OrdinalIgnoreCase)))
                        {
                            _viewModel.Directories.Add(directoryInfo);
                            _viewModel.StatusText = $"Added directory: {file}";
                            _logger.LogInformation("Directory added via drag and drop: {DirectoryPath}", file);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling drop operation");
            _viewModel.StatusText = $"Error adding directory: {ex.Message}";
        }
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);

        // Check if the dragged data contains directories
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);

            if (files.Any(Directory.Exists))
            {
                e.Effects = DragDropEffects.Copy;
                _viewModel.StatusText = "Drop directory to add to monitoring list";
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

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);

        // Reset status text when drag leaves
        if (_viewModel.StatusText.StartsWith("Drop directory"))
        {
            _viewModel.StatusText = "Ready";
        }
    }

    #endregion

    #region Keyboard Shortcuts

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        try
        {
            // Handle additional keyboard shortcuts
            switch (e.Key)
            {
                case Key.F5:
                    // Refresh
                    if (_viewModel.RefreshCommand.CanExecute(null))
                    {
                        _viewModel.RefreshCommand.Execute(null);
                    }
                    e.Handled = true;
                    break;

                case Key.Escape:
                    // Clear selection or close dialogs
                    if (_viewModel.SelectedSnapshot != null)
                    {
                        _viewModel.SelectedSnapshot = null;
                        e.Handled = true;
                    }
                    break;

                case Key.Enter:
                    // Create snapshot when directory is selected
                    if (_viewModel.SelectedDirectory != null &&
                        _viewModel.CreateSnapshotCommand.CanExecute(null))
                    {
                        _viewModel.CreateSnapshotCommand.Execute(null);
                        e.Handled = true;
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling keyboard shortcut");
        }
    }

    #endregion

    #region Accessibility Support

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        // Set accessibility properties
        AutomationProperties.SetName(this, "Directory Snapshot Manager");
        AutomationProperties.SetHelpText(this, "Main window for managing directory snapshots");
    }

    #endregion

    #region Context Menu Support

    private void DirectoryListBox_ContextMenuOpening(object sender, System.Windows.Controls.ContextMenuEventArgs e)
    {
        // Enable/disable context menu items based on selection
        var listBox = sender as System.Windows.Controls.ListBox;
        if (listBox?.SelectedItem == null)
        {
            e.Handled = true; // Cancel context menu if no selection
        }
    }

    private void SnapshotDataGrid_ContextMenuOpening(object sender, System.Windows.Controls.ContextMenuEventArgs e)
    {
        // Enable/disable context menu items based on selection
        var dataGrid = sender as System.Windows.Controls.DataGrid;
        if (dataGrid?.SelectedItem == null)
        {
            e.Handled = true; // Cancel context menu if no selection
        }
    }

    #endregion

    #region Window State Management

    private void SaveWindowState()
    {
        try
        {
            // TODO: Implement window state persistence
            // This could save to user settings or registry
            var settings = new
            {
                Left = Left,
                Top = Top,
                Width = Width,
                Height = Height,
                WindowState = WindowState
            };

            _logger.LogDebug("Window state saved: {@WindowState}", settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving window state");
        }
    }

    private void RestoreWindowState()
    {
        try
        {
            // TODO: Implement window state restoration
            // This could load from user settings or registry

            _logger.LogDebug("Window state restored");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring window state");
        }
    }

    #endregion

    #region Theme Support

    public void ApplyTheme(string themeName)
    {
        try
        {
            // TODO: Implement theme switching
            _logger.LogInformation("Applying theme: {ThemeName}", themeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying theme: {ThemeName}", themeName);
        }
    }

    #endregion
}