using System.Windows;
using beauty_salon.Views;

namespace beauty_salon
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var authWindow = new AuthWindow();
            authWindow.Show();
        }
    }
}
