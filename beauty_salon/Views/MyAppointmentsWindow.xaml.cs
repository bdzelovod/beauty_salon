using System.Windows;
using beauty_salon.Models;
using beauty_salon.ViewModels;

namespace beauty_salon.Views
{
    public partial class MyAppointmentsWindow : Window
    {
        public MyAppointmentsWindow(User currentUser)
        {
            InitializeComponent();
            DataContext = new MyAppointmentsViewModel(currentUser);
        }
    }
}
