using System.Windows;
using System.Windows.Input;
using PCOptimizer.App.ViewModels;  // ✅ ADD THIS

namespace PCOptimizer.App
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)  // ✅ ADDED PARAMETER
        {
            InitializeComponent();
            DataContext = viewModel;  // ✅ SET DATACONTEXT
        }

        // Drag window
        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        // Minimize
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Maximize/Restore
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        // Close
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
