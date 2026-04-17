using System;
using System.Windows;
using System.Windows.Input;
using beauty_salon.Data;
using beauty_salon.Infrastructure;
using beauty_salon.Models;

namespace beauty_salon.ViewModels
{
    public class AuthViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private readonly Action<User> _onAuthorized;

        private string _username;
        private string _password;
        private bool _isRegisterMode;

        public AuthViewModel(Action<User> onAuthorized)
        {
            _databaseService = new DatabaseService();
            _onAuthorized = onAuthorized;

            SubmitCommand = new RelayCommand(_ => Submit(), _ => CanSubmit());
            ToggleModeCommand = new RelayCommand(_ => ToggleMode());
        }

        public string Username
        {
            get => _username;
            set
            {
                _username = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                _password = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool IsRegisterMode
        {
            get => _isRegisterMode;
            set
            {
                _isRegisterMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FormTitle));
                OnPropertyChanged(nameof(FormSubtitle));
                OnPropertyChanged(nameof(SubmitButtonText));
                OnPropertyChanged(nameof(ToggleButtonText));
            }
        }

        public string FormTitle => IsRegisterMode ? "Создать аккаунт" : "Вход в систему";
        public string FormSubtitle => IsRegisterMode
            ? "Заполните логин и пароль для регистрации"
            : "Введите логин и пароль, чтобы продолжить";
        public string SubmitButtonText => IsRegisterMode ? "Зарегистрироваться" : "Войти";
        public string ToggleButtonText => IsRegisterMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";

        public ICommand SubmitCommand { get; }
        public ICommand ToggleModeCommand { get; }

        private bool CanSubmit()
        {
            return !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
        }

        private void Submit()
        {
            if (IsRegisterMode)
            {
                Register();
                return;
            }

            Login();
        }

        private void Login()
        {
            try
            {
                var user = _databaseService.Authenticate(Username, Password);
                if (user == null)
                {
                    DialogService.Show("Неверный логин или пароль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _onAuthorized?.Invoke(user);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка входа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Register()
        {
            try
            {
                var user = _databaseService.RegisterAndLogin(Username, Password);
                DialogService.Show("Регистрация успешна. Выполнен автоматический вход.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                _onAuthorized?.Invoke(user);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка регистрации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ToggleMode()
        {
            IsRegisterMode = !IsRegisterMode;
            Password = string.Empty;
        }
    }
}

