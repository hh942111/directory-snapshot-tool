using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DirectorySnapshot.UI.ViewModels;

namespace DirectorySnapshot.UI.Views
{
    /// <summary>
    /// Interaction logic for SettingsDialog.xaml
    /// </summary>
    public partial class SettingsDialog : Window
    {
        public SettingsViewModel ViewModel => (SettingsViewModel)DataContext;

        public SettingsDialog()
        {
            InitializeComponent();

            // Set up event handlers
            Loaded += SettingsDialog_Loaded;
            Closing += SettingsDialog_Closing;
        }

        public SettingsDialog(SettingsViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }

        private void SettingsDialog_Loaded(object sender, RoutedEventArgs e)
        {
            // Focus on search box when dialog loads
            SearchBox.Focus();

            // Subscribe to property changes for validation
            if (ViewModel != null)
            {
                ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            }
        }

        private void SettingsDialog_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // Check for unsaved changes
            if (ViewModel?.HasUnsavedChanges == true)
            {
                var result = MessageBox.Show(
                    "You have unsaved changes. Do you want to save them before closing?",
                    "Unsaved Changes",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                switch (result)
                {
                    case MessageBoxResult.Yes:
                        ViewModel.ApplyCommand.Execute(null);
                        break;
                    case MessageBoxResult.Cancel:
                        e.Cancel = true;
                        return;
                    case MessageBoxResult.No:
                        break;
                }
            }

            // Unsubscribe from events
            if (ViewModel != null)
            {
                ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            // Validate settings in real-time
            if (ViewModel == null) return;

            switch (e.PropertyName)
            {
                case nameof(SettingsViewModel.MaxRetainCount):
                    ValidateMaxRetainCount();
                    break;
                case nameof(SettingsViewModel.StorageLimit):
                    ValidateStorageLimit();
                    break;
                case nameof(SettingsViewModel.ImageQuality):
                    ValidateImageQuality();
                    break;
                case nameof(SettingsViewModel.ThumbnailSize):
                    ValidateThumbnailSize();
                    break;
                case nameof(SettingsViewModel.DefaultSavePath):
                    ValidateDefaultSavePath();
                    break;
            }
        }

        private void ValidateMaxRetainCount()
        {
            if (ViewModel.MaxRetainCount < 1 || ViewModel.MaxRetainCount > 1000)
            {
                ShowValidationError("Max Retain Count must be between 1 and 1000.");
            }
        }

        private void ValidateStorageLimit()
        {
            if (ViewModel.StorageLimit < 100 || ViewModel.StorageLimit > 10240)
            {
                ShowValidationError("Storage Limit must be between 100 MB and 10240 MB.");
            }
        }

        private void ValidateImageQuality()
        {
            if (ViewModel.ImageQuality < 10 || ViewModel.ImageQuality > 100)
            {
                ShowValidationError("Image Quality must be between 10% and 100%.");
            }
        }

        private void ValidateThumbnailSize()
        {
            if (ViewModel.ThumbnailSize < 64 || ViewModel.ThumbnailSize > 512)
            {
                ShowValidationError("Thumbnail Size must be between 64 and 512 pixels.");
            }
        }

        private void ValidateDefaultSavePath()
        {
            if (!System.IO.Directory.Exists(ViewModel.DefaultSavePath))
            {
                ShowValidationWarning("The specified default save path does not exist.");
            }
        }

        private void ShowValidationError(string message)
        {
            // In a real application, you might want to show this in a less intrusive way
            // For now, we'll just use a subtle validation approach
            Console.WriteLine($"Validation Error: {message}");
        }

        private void ShowValidationWarning(string message)
        {
            Console.WriteLine($"Validation Warning: {message}");
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Apply settings if there are changes, then close
            if (ViewModel?.HasUnsavedChanges == true)
            {
                ViewModel.ApplyCommand.Execute(null);
            }

            DialogResult = true;
            Close();
        }

        // Override to handle ESC key
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            // Handle keyboard shortcuts
            KeyDown += (s, args) =>
            {
                if (args.Key == System.Windows.Input.Key.Escape)
                {
                    ViewModel?.CancelCommand.Execute(null);
                    Close();
                }
                else if (args.Key == System.Windows.Input.Key.F &&
                         (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
                {
                    SearchBox.Focus();
                    SearchBox.SelectAll();
                    args.Handled = true;
                }
            };
        }
    }

    #region Value Converters

    /// <summary>
    /// Converter to show/hide elements based on string content
    /// </summary>
    public class StringToVisibilityConverter : IValueConverter
    {
        public static StringToVisibilityConverter Instance { get; } = new();
        public static StringToVisibilityConverter InverseInstance { get; } = new() { IsInverted = true };

        public bool IsInverted { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var str = value as string;
            var hasContent = !string.IsNullOrEmpty(str);

            if (IsInverted)
                hasContent = !hasContent;

            return hasContent ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter to show/hide elements based on boolean values
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public static BooleanToVisibilityConverter Instance { get; } = new();
        public static BooleanToVisibilityConverter InverseInstance { get; } = new() { IsInverted = true };

        public bool IsInverted { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var boolValue = value is bool b && b;

            if (IsInverted)
                boolValue = !boolValue;

            return boolValue ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var visibility = (Visibility)value;
            var isVisible = visibility == Visibility.Visible;

            if (IsInverted)
                isVisible = !isVisible;

            return isVisible;
        }
    }

    #endregion
}