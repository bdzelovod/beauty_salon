using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using beauty_salon.Models;
using beauty_salon.ViewModels;

namespace beauty_salon.Views
{
    public partial class AuthWindow : Window
    {
        private readonly AuthViewModel _viewModel;

        public AuthWindow()
        {
            InitializeComponent();
            _viewModel = new AuthViewModel(OnAuthorized);
            _viewModel.PropertyChanged += ViewModelOnPropertyChanged;
            DataContext = _viewModel;
        }

        private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Password = PasswordBox.Password;
        }

        private void OnAuthorized(User user)
        {
            if (user.IsManager && !user.IsAdmin)
            {
                var managerWindow = new ManagerWindow(user);
                managerWindow.Show();
                Close();
                return;
            }

            var mainWindow = new MainWindow(user);
            mainWindow.Show();
            Close();
        }

        private void ViewModelOnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AuthViewModel.IsRegisterMode))
            {
                AnimateModeSwitch();
            }
        }

        private void AnimateModeSwitch()
        {
            var fade = new DoubleAnimation
            {
                From = 0.0,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            var slide = new DoubleAnimation
            {
                From = 16.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            FormPanel.BeginAnimation(UIElement.OpacityProperty, fade);

            if (FormPanel.RenderTransform is TranslateTransform translate)
            {
                translate.BeginAnimation(TranslateTransform.XProperty, slide);
            }
        }
    }
}
