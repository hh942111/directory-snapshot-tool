using System.Windows;

namespace DirectorySnapshot.UI.Views
{
    /// <summary>
    /// Interaction logic for HotkeyRecordDialog.xaml
    /// </summary>
    public partial class HotkeyRecordDialog : Window
    {
        public HotkeyRecordDialog()
        {
            InitializeComponent();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            // Clear the recorded hotkey
            // TODO: Implement clear functionality when HotkeyRecordViewModel is available
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}