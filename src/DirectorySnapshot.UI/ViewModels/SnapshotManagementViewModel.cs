using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace DirectorySnapshot.UI.ViewModels
{
    public class SnapshotManagementViewModel : INotifyPropertyChanged
    {
        #region Fields
        private SnapshotItemViewModel _selectedSnapshot;
        private SnapshotItemViewModel _secondSelectedSnapshot;
        private string _searchText;
        private DateTime? _filterDateFrom;
        private DateTime? _filterDateTo;
        private long? _filterSizeMin;
        private long? _filterSizeMax;
        private string _filterTags;
        private bool _isLoading;
        private bool _isCompareMode;
        private string _totalSnapshotsText;
        private string _totalSizeText;
        private ICollectionView _snapshotsView;
        #endregion

        #region Properties
        public ObservableCollection<SnapshotItemViewModel> Snapshots { get; }
        public ObservableCollection<SnapshotItemViewModel> SelectedSnapshots { get; }

        public ICollectionView SnapshotsView
        {
            get => _snapshotsView;
            private set
            {
                _snapshotsView = value;
                OnPropertyChanged();
            }
        }

        public SnapshotItemViewModel SelectedSnapshot
        {
            get => _selectedSnapshot;
            set
            {
                if (_selectedSnapshot != value)
                {
                    _selectedSnapshot = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsSnapshotSelected));
                    OnPropertyChanged(nameof(CanRestoreSnapshot));
                    OnPropertyChanged(nameof(CanDeleteSnapshot));
                    OnPropertyChanged(nameof(CanExportSnapshot));
                    OnPropertyChanged(nameof(CanRenameSnapshot));
                }
            }
        }

        public SnapshotItemViewModel SecondSelectedSnapshot
        {
            get => _secondSelectedSnapshot;
            set
            {
                _secondSelectedSnapshot = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanCompareSnapshots));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public DateTime? FilterDateFrom
        {
            get => _filterDateFrom;
            set
            {
                _filterDateFrom = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public DateTime? FilterDateTo
        {
            get => _filterDateTo;
            set
            {
                _filterDateTo = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public long? FilterSizeMin
        {
            get => _filterSizeMin;
            set
            {
                _filterSizeMin = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public long? FilterSizeMax
        {
            get => _filterSizeMax;
            set
            {
                _filterSizeMax = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string FilterTags
        {
            get => _filterTags;
            set
            {
                _filterTags = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public bool IsCompareMode
        {
            get => _isCompareMode;
            set
            {
                _isCompareMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanCompareSnapshots));
            }
        }

        public string TotalSnapshotsText
        {
            get => _totalSnapshotsText;
            set
            {
                _totalSnapshotsText = value;
                OnPropertyChanged();
            }
        }

        public string TotalSizeText
        {
            get => _totalSizeText;
            set
            {
                _totalSizeText = value;
                OnPropertyChanged();
            }
        }

        // Computed Properties
        public bool IsSnapshotSelected => SelectedSnapshot != null;
        public bool CanRestoreSnapshot => SelectedSnapshot != null && !IsLoading;
        public bool CanDeleteSnapshot => SelectedSnapshot != null && !IsLoading;
        public bool CanExportSnapshot => SelectedSnapshot != null && !IsLoading;
        public bool CanRenameSnapshot => SelectedSnapshot != null && !IsLoading;
        public bool CanCompareSnapshots => IsCompareMode && SelectedSnapshot != null && SecondSelectedSnapshot != null;
        public bool HasSelectedSnapshots => SelectedSnapshots.Count > 0;
        #endregion

        #region Commands
        public ICommand RestoreSnapshotCommand { get; }
        public ICommand DeleteSnapshotCommand { get; }
        public ICommand DeleteSelectedSnapshotsCommand { get; }
        public ICommand ExportSnapshotCommand { get; }
        public ICommand ExportSelectedSnapshotsCommand { get; }
        public ICommand RenameSnapshotCommand { get; }
        public ICommand CompareSnapshotsCommand { get; }
        public ICommand ToggleCompareModeCommand { get; }
        public ICommand ImportSnapshotsCommand { get; }
        public ICommand RefreshSnapshotsCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand SelectAllCommand { get; }
        public ICommand UnselectAllCommand { get; }
        public ICommand OpenSnapshotLocationCommand { get; }
        public ICommand DuplicateSnapshotCommand { get; }
        #endregion

        #region Constructor
        public SnapshotManagementViewModel()
        {
            Snapshots = new ObservableCollection<SnapshotItemViewModel>();
            SelectedSnapshots = new ObservableCollection<SnapshotItemViewModel>();

            // Initialize commands
            RestoreSnapshotCommand = new RelayCommand(async () => await RestoreSnapshot(), () => CanRestoreSnapshot);
            DeleteSnapshotCommand = new RelayCommand(async () => await DeleteSnapshot(), () => CanDeleteSnapshot);
            DeleteSelectedSnapshotsCommand = new RelayCommand(async () => await DeleteSelectedSnapshots(), () => HasSelectedSnapshots);
            ExportSnapshotCommand = new RelayCommand(async () => await ExportSnapshot(), () => CanExportSnapshot);
            ExportSelectedSnapshotsCommand = new RelayCommand(async () => await ExportSelectedSnapshots(), () => HasSelectedSnapshots);
            RenameSnapshotCommand = new RelayCommand(async () => await RenameSnapshot(), () => CanRenameSnapshot);
            CompareSnapshotsCommand = new RelayCommand(async () => await CompareSnapshots(), () => CanCompareSnapshots);
            ToggleCompareModeCommand = new RelayCommand(() => IsCompareMode = !IsCompareMode);
            ImportSnapshotsCommand = new RelayCommand(async () => await ImportSnapshots());
            RefreshSnapshotsCommand = new RelayCommand(async () => await LoadSnapshots());
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            SelectAllCommand = new RelayCommand(SelectAll);
            UnselectAllCommand = new RelayCommand(UnselectAll);
            OpenSnapshotLocationCommand = new RelayCommand(OpenSnapshotLocation, () => CanExportSnapshot);
            DuplicateSnapshotCommand = new RelayCommand(async () => await DuplicateSnapshot(), () => CanExportSnapshot);

            // Setup collection view
            SnapshotsView = CollectionViewSource.GetDefaultView(Snapshots);
            SnapshotsView.Filter = FilterSnapshots;

            // Initialize data
            _ = LoadSnapshots();
        }
        #endregion

        #region Methods
        private async Task LoadSnapshots()
        {
            IsLoading = true;
            try
            {
                // TODO: Replace with actual snapshot loading logic
                var snapshots = await GetSnapshotsFromStorage();

                Snapshots.Clear();
                foreach (var snapshot in snapshots)
                {
                    Snapshots.Add(snapshot);
                }

                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task<List<SnapshotItemViewModel>> GetSnapshotsFromStorage()
        {
            // TODO: Implement actual snapshot loading from storage
            await Task.Delay(500); // Simulate async operation

            var random = new Random();
            var snapshots = new List<SnapshotItemViewModel>();

            for (int i = 1; i <= 10; i++)
            {
                snapshots.Add(new SnapshotItemViewModel
                {
                    Id = Guid.NewGuid(),
                    Title = $"快照 {i}",
                    Description = $"这是快照 {i} 的描述",
                    CreatedDate = DateTime.Now.AddDays(-random.Next(0, 365)),
                    Size = random.Next(1024 * 1024, 1024 * 1024 * 100), // 1MB to 100MB
                    FilePath = $@"C:\Snapshots\snapshot_{i}.snap",
                    ThumbnailPath = null,
                    Tags = $"标签{i % 3 + 1},测试",
                    FileCount = random.Next(10, 1000),
                    DirectoryCount = random.Next(5, 100)
                });
            }

            return snapshots;
        }

        private bool FilterSnapshots(object item)
        {
            if (!(item is SnapshotItemViewModel snapshot))
                return false;

            // Search text filter
            if (!string.IsNullOrEmpty(SearchText))
            {
                var searchLower = SearchText.ToLower();
                if (!snapshot.Title.ToLower().Contains(searchLower) &&
                    !snapshot.Description.ToLower().Contains(searchLower) &&
                    !snapshot.Tags.ToLower().Contains(searchLower))
                {
                    return false;
                }
            }

            // Date range filter
            if (FilterDateFrom.HasValue && snapshot.CreatedDate < FilterDateFrom.Value)
                return false;

            if (FilterDateTo.HasValue && snapshot.CreatedDate > FilterDateTo.Value.AddDays(1))
                return false;

            // Size range filter
            if (FilterSizeMin.HasValue && snapshot.Size < FilterSizeMin.Value)
                return false;

            if (FilterSizeMax.HasValue && snapshot.Size > FilterSizeMax.Value)
                return false;

            // Tags filter
            if (!string.IsNullOrEmpty(FilterTags))
            {
                var filterTags = FilterTags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim().ToLower());
                var snapshotTags = snapshot.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim().ToLower());

                if (!filterTags.Any(ft => snapshotTags.Contains(ft)))
                    return false;
            }

            return true;
        }

        private void ApplyFilters()
        {
            SnapshotsView?.Refresh();
            UpdateStatistics();
        }

        private void UpdateStatistics()
        {
            var visibleSnapshots = SnapshotsView?.Cast<SnapshotItemViewModel>().ToList() ?? new List<SnapshotItemViewModel>();
            var totalCount = visibleSnapshots.Count;
            var totalSize = visibleSnapshots.Sum(s => s.Size);

            TotalSnapshotsText = $"共 {totalCount} 个快照";
            TotalSizeText = $"总大小: {FormatFileSize(totalSize)}";
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        private async Task RestoreSnapshot()
        {
            if (SelectedSnapshot == null) return;

            var result = MessageBox.Show(
                $"确定要恢复快照 '{SelectedSnapshot.Title}' 吗？\n\n这将覆盖当前目录的内容。",
                "确认恢复",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    IsLoading = true;
                    // TODO: Implement actual restore logic
                    await Task.Delay(2000); // Simulate restore operation
                    MessageBox.Show("快照恢复成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"恢复快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private async Task DeleteSnapshot()
        {
            if (SelectedSnapshot == null) return;

            var result = MessageBox.Show(
                $"确定要删除快照 '{SelectedSnapshot.Title}' 吗？\n\n此操作无法撤销。",
                "确认删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    IsLoading = true;
                    // TODO: Implement actual delete logic
                    await Task.Delay(1000); // Simulate delete operation
                    Snapshots.Remove(SelectedSnapshot);
                    SelectedSnapshot = null;
                    UpdateStatistics();
                    MessageBox.Show("快照删除成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"删除快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private async Task DeleteSelectedSnapshots()
        {
            if (SelectedSnapshots.Count == 0) return;

            var result = MessageBox.Show(
                $"确定要删除选中的 {SelectedSnapshots.Count} 个快照吗？\n\n此操作无法撤销。",
                "确认批量删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    IsLoading = true;
                    var snapshotsToDelete = SelectedSnapshots.ToList();

                    foreach (var snapshot in snapshotsToDelete)
                    {
                        // TODO: Implement actual delete logic
                        await Task.Delay(500); // Simulate delete operation
                        Snapshots.Remove(snapshot);
                    }

                    SelectedSnapshots.Clear();
                    SelectedSnapshot = null;
                    UpdateStatistics();
                    MessageBox.Show($"成功删除 {snapshotsToDelete.Count} 个快照！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"批量删除快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private async Task ExportSnapshot()
        {
            if (SelectedSnapshot == null) return;

            try
            {
                IsLoading = true;
                // TODO: Implement actual export logic with file dialog
                await Task.Delay(2000); // Simulate export operation
                MessageBox.Show("快照导出成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ExportSelectedSnapshots()
        {
            if (SelectedSnapshots.Count == 0) return;

            try
            {
                IsLoading = true;
                // TODO: Implement actual batch export logic
                await Task.Delay(3000); // Simulate batch export operation
                MessageBox.Show($"成功导出 {SelectedSnapshots.Count} 个快照！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量导出快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RenameSnapshot()
        {
            if (SelectedSnapshot == null) return;

            // TODO: Implement rename dialog
            var newName = Microsoft.VisualBasic.Interaction.InputBox(
                "请输入新的快照名称:", "重命名快照", SelectedSnapshot.Title);

            if (!string.IsNullOrEmpty(newName) && newName != SelectedSnapshot.Title)
            {
                try
                {
                    IsLoading = true;
                    // TODO: Implement actual rename logic
                    await Task.Delay(500);
                    SelectedSnapshot.Title = newName;
                    MessageBox.Show("快照重命名成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"重命名快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private async Task CompareSnapshots()
        {
            if (SelectedSnapshot == null || SecondSelectedSnapshot == null) return;

            try
            {
                IsLoading = true;
                // TODO: Implement actual comparison logic and show comparison window
                await Task.Delay(2000);
                MessageBox.Show($"正在比较快照:\n'{SelectedSnapshot.Title}'\n与\n'{SecondSelectedSnapshot.Title}'",
                    "快照比较", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"比较快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ImportSnapshots()
        {
            try
            {
                IsLoading = true;
                // TODO: Implement actual import logic with file dialog
                await Task.Delay(2000);
                await LoadSnapshots(); // Refresh the list
                MessageBox.Show("快照导入成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DuplicateSnapshot()
        {
            if (SelectedSnapshot == null) return;

            try
            {
                IsLoading = true;
                // TODO: Implement actual duplication logic
                await Task.Delay(1500);

                var duplicatedSnapshot = new SnapshotItemViewModel
                {
                    Id = Guid.NewGuid(),
                    Title = $"{SelectedSnapshot.Title} - 副本",
                    Description = SelectedSnapshot.Description,
                    CreatedDate = DateTime.Now,
                    Size = SelectedSnapshot.Size,
                    FilePath = SelectedSnapshot.FilePath + ".copy",
                    ThumbnailPath = SelectedSnapshot.ThumbnailPath,
                    Tags = SelectedSnapshot.Tags,
                    FileCount = SelectedSnapshot.FileCount,
                    DirectoryCount = SelectedSnapshot.DirectoryCount
                };

                Snapshots.Add(duplicatedSnapshot);
                UpdateStatistics();
                MessageBox.Show("快照复制成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"复制快照时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OpenSnapshotLocation()
        {
            if (SelectedSnapshot == null) return;

            try
            {
                var directory = Path.GetDirectoryName(SelectedSnapshot.FilePath);
                if (Directory.Exists(directory))
                {
                    System.Diagnostics.Process.Start("explorer.exe", directory);
                }
                else
                {
                    MessageBox.Show("快照文件目录不存在。", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开快照位置时发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearFilters()
        {
            SearchText = string.Empty;
            FilterDateFrom = null;
            FilterDateTo = null;
            FilterSizeMin = null;
            FilterSizeMax = null;
            FilterTags = string.Empty;
        }

        private void SelectAll()
        {
            SelectedSnapshots.Clear();
            foreach (var snapshot in SnapshotsView.Cast<SnapshotItemViewModel>())
            {
                SelectedSnapshots.Add(snapshot);
                snapshot.IsSelected = true;
            }
        }

        private void UnselectAll()
        {
            foreach (var snapshot in SelectedSnapshots)
            {
                snapshot.IsSelected = false;
            }
            SelectedSnapshots.Clear();
        }
        #endregion

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion
    }

    #region Helper Classes
    public class SnapshotItemViewModel : INotifyPropertyChanged
    {
        private bool _isSelected;

        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime CreatedDate { get; set; }
        public long Size { get; set; }
        public string FilePath { get; set; }
        public string ThumbnailPath { get; set; }
        public string Tags { get; set; }
        public int FileCount { get; set; }
        public int DirectoryCount { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public string FormattedSize => FormatFileSize(Size);
        public string FormattedDate => CreatedDate.ToString("yyyy-MM-dd HH:mm");

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    #endregion
}