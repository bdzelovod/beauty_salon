using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using beauty_salon.Data;
using beauty_salon.Infrastructure;
using beauty_salon.Models;

namespace beauty_salon.ViewModels
{
    public class ServicesViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;

        private ServiceItem _selectedService;
        private DateTime _selectedDate;
        private string _selectedTime;

        private string _serviceName;
        private string _serviceDescription;
        private decimal _servicePrice;

        public ServicesViewModel(User currentUser)
        {
            _databaseService = new DatabaseService();
            _currentUser = currentUser;

            Services = new ObservableCollection<ServiceItem>();
            TimeSlots = new ObservableCollection<string>
            {
                "10:00", "11:00", "12:00", "13:00", "14:00", "15:00", "16:00", "17:00", "18:00"
            };

            SelectedDate = DateTime.Today;
            SelectedTime = TimeSlots.FirstOrDefault();

            BookAppointmentCommand = new RelayCommand(_ => BookAppointment(), _ => CanBookAppointments);
            RefreshCommand = new RelayCommand(_ => LoadServices());

            AddServiceCommand = new RelayCommand(_ => AddService(), _ => CanManageServices && CanSaveService());
            UpdateServiceCommand = new RelayCommand(_ => UpdateService(), _ => CanManageServices && SelectedService != null && CanSaveService());
            DeleteServiceCommand = new RelayCommand(_ => DeleteService(), _ => CanManageServices && SelectedService != null);
            ClearServiceFormCommand = new RelayCommand(_ => ClearServiceForm(), _ => CanManageServices);

            LoadServices();
        }

        public ObservableCollection<ServiceItem> Services { get; }
        public ObservableCollection<string> TimeSlots { get; }

        public bool CanManageServices => _currentUser.IsAdmin || _currentUser.IsManager;
        public bool CanBookAppointments => !_currentUser.IsAdmin && !_currentUser.IsManager;

        public ServiceItem SelectedService
        {
            get => _selectedService;
            set
            {
                _selectedService = value;
                OnPropertyChanged();

                if (_selectedService != null)
                {
                    ServiceName = _selectedService.Name;
                    ServiceDescription = _selectedService.Description;
                    ServicePrice = _selectedService.Price;
                }

                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string ServiceName
        {
            get => _serviceName;
            set
            {
                _serviceName = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string ServiceDescription
        {
            get => _serviceDescription;
            set
            {
                _serviceDescription = value;
                OnPropertyChanged();
            }
        }

        public decimal ServicePrice
        {
            get => _servicePrice;
            set
            {
                _servicePrice = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                _selectedDate = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string SelectedTime
        {
            get => _selectedTime;
            set
            {
                _selectedTime = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public ICommand BookAppointmentCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand AddServiceCommand { get; }
        public ICommand UpdateServiceCommand { get; }
        public ICommand DeleteServiceCommand { get; }
        public ICommand ClearServiceFormCommand { get; }

        private void LoadServices()
        {
            Services.Clear();
            foreach (var service in _databaseService.GetServices())
            {
                Services.Add(service);
            }

            if (CanBookAppointments && SelectedService == null && Services.Count > 0)
            {
                SelectedService = Services[0];
            }

            CommandManager.InvalidateRequerySuggested();
        }

        private bool CanSaveService()
        {
            return !string.IsNullOrWhiteSpace(ServiceName) && ServicePrice > 0;
        }

        private void AddService()
        {
            try
            {
                _databaseService.AddService(new ServiceItem
                {
                    Name = ServiceName,
                    Description = ServiceDescription,
                    Price = ServicePrice
                });

                LoadServices();
                ClearServiceForm();
                DialogService.Show("Услуга добавлена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка добавления услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateService()
        {
            try
            {
                _databaseService.UpdateService(new ServiceItem
                {
                    Id = SelectedService.Id,
                    Name = ServiceName,
                    Description = ServiceDescription,
                    Price = ServicePrice
                });

                LoadServices();
                DialogService.Show("Услуга обновлена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка редактирования услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteService()
        {
            try
            {
                _databaseService.DeleteService(SelectedService.Id);
                LoadServices();
                ClearServiceForm();
                DialogService.Show("Услуга удалена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка удаления услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearServiceForm()
        {
            SelectedService = null;
            ServiceName = string.Empty;
            ServiceDescription = string.Empty;
            ServicePrice = 0;
        }

        private void BookAppointment()
        {
            try
            {
                if (SelectedService == null)
                {
                    DialogService.Show("Сначала выберите услугу из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (!TimeSpan.TryParse(SelectedTime, out var time))
                {
                    DialogService.Show("Выберите корректное время.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var dateTime = SelectedDate.Date.Add(time);

                if (dateTime < DateTime.Now)
                {
                    DialogService.Show("Нельзя записаться на прошедшее время.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _databaseService.AddAppointment(_currentUser.Id, SelectedService.Id, dateTime);
                DialogService.Show("Вы успешно записаны на услугу.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

