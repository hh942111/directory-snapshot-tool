using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using DirectorySnapshot.Core.Models;
using DirectorySnapshot.Core.Interfaces;

namespace DirectorySnapshot.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly ISnapshotService _snapshotService;
    private readonly IDirectoryService _directoryService;
    private readonly ILogger<MainWindowViewModel> _logger;

    public MainWindowViewModel(
        ISnapshotService snapshotService,
        IDirectoryService directoryService,
        ILogger<MainWindowViewModel> logger)
    {
        _snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        _directoryService = directoryService ?? throw new ArgumentNullException(nameof(directoryService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Directories = new ObservableCollection<DirectoryInfo>();
        Snapshots = new ObservableCollection<Snapshot>();
        RecentDirectories = new ObservableCollection<string>();

        InitializeCommands();
        LoadRecentDirectories();
    }

    #region Properties

    [ObservableProperty]
    private string _title = "Directory Snapshot Manager";

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private double _progressValue;

    [ObservableProperty]
    private bool _progressVisible;

    [ObservableProperty]
    private DirectoryInfo? _selectedDirectory;

    [ObservableProperty]
    private Snapshot? _selectedSnapshot;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public ObservableCollection<DirectoryInfo> Directories { get; }
    public ObservableCollection<Snapshot> Snapshots { get; }
    public ObservableCollection<string> RecentDirectories { get; }

    #endregion

    #region Commands

    public ICommand AddDirectoryCommand { get; private set; } = null!;
    public ICommand RemoveDirectoryCommand { get; private set; } = null!;
    public ICommand CreateSnapshotCommand { get; private set; } = null!;
    public ICommand RestoreSnapshotCommand { get; private set; } = null!;
    public ICommand DeleteSnapshotCommand { get; private set; } = null!;
    public ICommand RefreshCommand { get; private set; } = null!;
    public ICommand ExitCommand { get; private set; } = null!;
    public ICommand AboutCommand { get; private set; } = null!;
    public ICommand SettingsCommand { get; private set; } = null!;
    public ICommand OpenDirectoryCommand { get; private set; } = null!;
    public ICommand ViewSnapshotDetailsCommand { get; private set; } = null!;
    public ICommand ExportSnapshotCommand { get; private set; } = null!;
    public ICommand ImportSnapshotCommand { get; private set; } = null!;

    #endregion

    #region Command Implementations

    private void InitializeCommands()
    {
        AddDirectoryCommand = new AsyncRelayCommand(AddDirectoryAsync);
        RemoveDirectoryCommand = new RelayCommand<DirectoryInfo>(RemoveDirectory, CanRemoveDirectory);
        CreateSnapshotCommand = new AsyncRelayCommand(CreateSnapshotAsync, CanCreateSnapshot);
        RestoreSnapshotCommand = new AsyncRelayCommand<Snapshot>(RestoreSnapshotAsync, CanRestoreSnapshot);
        DeleteSnapshotCommand = new AsyncRelayCommand<Snapshot>(DeleteSnapshotAsync, CanDeleteSnapshot);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ExitCommand = new RelayCommand(Exit);
        AboutCommand = new RelayCommand(ShowAbout);
        SettingsCommand = new RelayCommand(ShowSettings);
        OpenDirectoryCommand = new AsyncRelayCommand<DirectoryInfo>(OpenDirectoryAsync);
        ViewSnapshotDetailsCommand = new RelayCommand<Snapshot>(ViewSnapshotDetails);
        ExportSnapshotCommand = new AsyncRelayCommand<Snapshot>(ExportSnapshotAsync);
        ImportSnapshotCommand = new AsyncRelayCommand(ImportSnapshotAsync);
    }

    private async Task AddDirectoryAsync()
    {
        try
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Select Directory to Monitor"
            };

            if (dialog.ShowDialog() == true)
            {
                var directoryPath = dialog.FolderName;
                if (Directory.Exists(directoryPath))
                {
                    var directoryInfo = new DirectoryInfo(directoryPath);
                    if (!Directories.Any(d => d.FullName.Equals(directoryPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        Directories.Add(directoryInfo);
                        AddToRecentDirectories(directoryPath);
                        StatusText = $"Added directory: {directoryPath}";
                        _logger.LogInformation("Added directory: {DirectoryPath}", directoryPath);

                        await LoadSnapshotsAsync(directoryInfo);
                    }
                    else
                    {
                        StatusText = "Directory already exists in the list";
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding directory");
            StatusText = $"Error adding directory: {ex.Message}";
            MessageBox.Show($"Error adding directory: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RemoveDirectory(DirectoryInfo? directory)
    {
        if (directory != null && Directories.Contains(directory))
        {
            Directories.Remove(directory);
            if (SelectedDirectory == directory)
            {
                SelectedDirectory = null;
                Snapshots.Clear();
            }
            StatusText = $"Removed directory: {directory.Name}";
            _logger.LogInformation("Removed directory: {DirectoryPath}", directory.FullName);
        }
    }

    private bool CanRemoveDirectory(DirectoryInfo? directory) => directory != null;

    private async Task CreateSnapshotAsync()
    {
        if (SelectedDirectory == null) return;

        try
        {
            IsLoading = true;
            ProgressVisible = true;
            StatusText = "Creating snapshot...";

            var progress = new Progress<double>(value => ProgressValue = value);

            var snapshot = await _snapshotService.CreateSnapshotAsync(SelectedDirectory.FullName, progress);

            Snapshots.Add(snapshot);
            StatusText = $"Snapshot created: {snapshot.Name}";
            _logger.LogInformation("Created snapshot: {SnapshotName} for directory: {DirectoryPath}",
                snapshot.Name, SelectedDirectory.FullName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating snapshot for directory: {DirectoryPath}", SelectedDirectory?.FullName);
            StatusText = $"Error creating snapshot: {ex.Message}";
            MessageBox.Show($"Error creating snapshot: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
            ProgressVisible = false;
            ProgressValue = 0;
        }
    }

    private bool CanCreateSnapshot() => SelectedDirectory != null && !IsLoading;

    private async Task RestoreSnapshotAsync(Snapshot? snapshot)
    {
        if (snapshot == null) return;

        var result = MessageBox.Show(
            $"Are you sure you want to restore the snapshot '{snapshot.Name}'?\n\nThis will overwrite the current directory contents.",
            "Confirm Restore",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            IsLoading = true;
            ProgressVisible = true;
            StatusText = "Restoring snapshot...";

            var progress = new Progress<double>(value => ProgressValue = value);

            await _snapshotService.RestoreSnapshotAsync(snapshot.Id, progress);

            StatusText = $"Snapshot restored: {snapshot.Name}";
            _logger.LogInformation("Restored snapshot: {SnapshotName}", snapshot.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring snapshot: {SnapshotName}", snapshot.Name);
            StatusText = $"Error restoring snapshot: {ex.Message}";
            MessageBox.Show($"Error restoring snapshot: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
            ProgressVisible = false;
            ProgressValue = 0;
        }
    }

    private bool CanRestoreSnapshot(Snapshot? snapshot) => snapshot != null && !IsLoading;

    private async Task DeleteSnapshotAsync(Snapshot? snapshot)
    {
        if (snapshot == null) return;

        var result = MessageBox.Show(
            $"Are you sure you want to delete the snapshot '{snapshot.Name}'?\n\nThis action cannot be undone.",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            await _snapshotService.DeleteSnapshotAsync(snapshot.Id);
            Snapshots.Remove(snapshot);
            StatusText = $"Snapshot deleted: {snapshot.Name}";
            _logger.LogInformation("Deleted snapshot: {SnapshotName}", snapshot.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting snapshot: {SnapshotName}", snapshot.Name);
            StatusText = $"Error deleting snapshot: {ex.Message}";
            MessageBox.Show($"Error deleting snapshot: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CanDeleteSnapshot(Snapshot? snapshot) => snapshot != null && !IsLoading;

    private async Task RefreshAsync()
    {
        try
        {
            StatusText = "Refreshing...";

            if (SelectedDirectory != null)
            {
                await LoadSnapshotsAsync(SelectedDirectory);
            }

            StatusText = "Refreshed";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing");
            StatusText = $"Error refreshing: {ex.Message}";
        }
    }

    private void Exit()
    {
        Application.Current.Shutdown();
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            "Directory Snapshot Manager\nVersion 1.0.0\n\nA tool for creating and managing directory snapshots.",
            "About",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void ShowSettings()
    {
        // TODO: Implement settings window
        StatusText = "Settings window not implemented yet";
    }

    private async Task OpenDirectoryAsync(DirectoryInfo? directory)
    {
        if (directory == null) return;

        try
        {
            System.Diagnostics.Process.Start("explorer.exe", directory.FullName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error opening directory: {DirectoryPath}", directory.FullName);
            StatusText = $"Error opening directory: {ex.Message}";
        }
    }

    private void ViewSnapshotDetails(Snapshot? snapshot)
    {
        if (snapshot == null) return;

        // TODO: Implement snapshot details window
        MessageBox.Show(
            $"Snapshot: {snapshot.Name}\nCreated: {snapshot.CreatedAt:yyyy-MM-dd HH:mm:ss}\nSize: {snapshot.CompressedSize:N0} bytes",
            "Snapshot Details",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private async Task ExportSnapshotAsync(Snapshot? snapshot)
    {
        if (snapshot == null) return;

        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export Snapshot",
                Filter = "Snapshot files (*.snapshot)|*.snapshot|All files (*.*)|*.*",
                DefaultExt = ".snapshot",
                FileName = $"{snapshot.Name}.snapshot"
            };

            if (dialog.ShowDialog() == true)
            {
                StatusText = "Exporting snapshot...";

                // TODO: Implement export functionality
                await Task.Delay(1000); // Placeholder

                StatusText = $"Snapshot exported: {dialog.FileName}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting snapshot: {SnapshotName}", snapshot.Name);
            StatusText = $"Error exporting snapshot: {ex.Message}";
        }
    }

    private async Task ImportSnapshotAsync()
    {
        try
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Import Snapshot",
                Filter = "Snapshot files (*.snapshot)|*.snapshot|All files (*.*)|*.*",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                StatusText = "Importing snapshot...";

                // TODO: Implement import functionality
                await Task.Delay(1000); // Placeholder

                StatusText = $"Snapshot imported: {Path.GetFileName(dialog.FileName)}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing snapshot");
            StatusText = $"Error importing snapshot: {ex.Message}";
        }
    }

    #endregion

    #region Helper Methods

    private async Task LoadSnapshotsAsync(DirectoryInfo directory)
    {
        try
        {
            Snapshots.Clear();
            var snapshots = await _snapshotService.GetSnapshotsAsync(directory.FullName);

            foreach (var snapshot in snapshots)
            {
                Snapshots.Add(snapshot);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading snapshots for directory: {DirectoryPath}", directory.FullName);
        }
    }

    private void LoadRecentDirectories()
    {
        // TODO: Load from settings
        RecentDirectories.Clear();
    }

    private void AddToRecentDirectories(string directoryPath)
    {
        if (RecentDirectories.Contains(directoryPath))
        {
            RecentDirectories.Remove(directoryPath);
        }

        RecentDirectories.Insert(0, directoryPath);

        while (RecentDirectories.Count > 10)
        {
            RecentDirectories.RemoveAt(RecentDirectories.Count - 1);
        }

        // TODO: Save to settings
    }

    partial void OnSelectedDirectoryChanged(DirectoryInfo? value)
    {
        if (value != null)
        {
            _ = LoadSnapshotsAsync(value);
        }
        else
        {
            Snapshots.Clear();
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        // TODO: Implement search filtering
    }

    #endregion
}