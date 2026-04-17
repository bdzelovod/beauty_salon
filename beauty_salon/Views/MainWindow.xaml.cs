using System.Windows;
using System.Windows.Data;
using beauty_salon.Models;
using beauty_salon.ViewModels;

namespace beauty_salon.Views
{
    public partial class MainWindow : Window
    {
        private readonly User _currentUser;

        public MainWindow(User currentUser)
        {
            InitializeComponent();

            _currentUser = currentUser;
            DataContext = new MainViewModel(currentUser, OpenServicesWindow, OpenMyAppointmentsWindow);
        }

        private void OpenServicesWindow()
        {
            var window = new ServicesWindow(_currentUser)
            {
                Owner = this
            };
            window.ShowDialog();
        }

        private void OpenMyAppointmentsWindow()
        {
            var window = new MyAppointmentsWindow(_currentUser)
            {
                Owner = this
            };
            window.ShowDialog();
        }
    }

    public sealed class BooleanToVisibilityConverter : IValueConverter
    {
        public static readonly BooleanToVisibilityConverter Instance = new BooleanToVisibilityConverter();

        public object Convert(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return value is bool b && b ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return value is bool b && b ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
