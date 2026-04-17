using System.Windows;
using beauty_salon.Models;
using beauty_salon.ViewModels;

namespace beauty_salon.Views
{
    public partial class ServicesWindow : Window
    {
        public ServicesWindow(User currentUser)
        {
            InitializeComponent();
            DataContext = new ServicesViewModel(currentUser);
        }
    }
}
