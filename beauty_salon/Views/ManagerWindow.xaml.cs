using System.Windows;
using beauty_salon.Models;
using beauty_salon.ViewModels;

namespace beauty_salon.Views
{
    public partial class ManagerWindow : Window
    {
        private readonly User _currentUser;

        public ManagerWindow(User currentUser)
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
}
