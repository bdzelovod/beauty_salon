using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using beauty_salon.Data;
using beauty_salon.Infrastructure;
using beauty_salon.Models;

namespace beauty_salon.ViewModels
{
    public class MyAppointmentsViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;

        private Appointment _selectedAppointment;
        private DateTime _filterFromDate;
        private DateTime _filterToDate;
        private bool _onlyUpcoming;

        public MyAppointmentsViewModel(User currentUser)
        {
            _databaseService = new DatabaseService();
            _currentUser = currentUser;

            MyAppointments = new ObservableCollection<Appointment>();

            FilterFromDate = DateTime.Today.AddMonths(-1);
            FilterToDate = DateTime.Today.AddMonths(1);
            OnlyUpcoming = true;

            RefreshCommand = new RelayCommand(_ => LoadAppointments());
            CancelSelectedAppointmentCommand = new RelayCommand(_ => CancelSelectedAppointment(), _ => CanCancelSelectedAppointment());
            PayOnlineCommand = new RelayCommand(_ => PayOnline(), _ => CanPayOnline());

            LoadAppointments();
        }

        public ObservableCollection<Appointment> MyAppointments { get; }

        public Appointment SelectedAppointment
        {
            get => _selectedAppointment;
            set
            {
                _selectedAppointment = value;
                OnPropertyChanged();

                CommandManager.InvalidateRequerySuggested();
            }
        }

        public DateTime FilterFromDate
        {
            get => _filterFromDate;
            set { _filterFromDate = value; OnPropertyChanged(); }
        }

        public DateTime FilterToDate
        {
            get => _filterToDate;
            set { _filterToDate = value; OnPropertyChanged(); }
        }

        public bool OnlyUpcoming
        {
            get => _onlyUpcoming;
            set { _onlyUpcoming = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }
        public ICommand CancelSelectedAppointmentCommand { get; }
        public ICommand PayOnlineCommand { get; }

        private void LoadAppointments()
        {
            if (FilterToDate.Date < FilterFromDate.Date)
            {
                DialogService.Show("Дата окончания не может быть раньше даты начала.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MyAppointments.Clear();
            foreach (var appointment in _databaseService.GetUserAppointments(_currentUser.Id, FilterFromDate.Date, FilterToDate.Date, OnlyUpcoming))
            {
                MyAppointments.Add(appointment);
            }
        }

        private bool CanCancelSelectedAppointment()
        {
            return SelectedAppointment != null
                   && SelectedAppointment.AppointmentDate > DateTime.Now
                   && SelectedAppointment.Status != "Отменена"
                   && SelectedAppointment.Status != "Выполнена";
        }

        private bool CanPayOnline()
        {
            return SelectedAppointment != null
                   && SelectedAppointment.Status != "Отменена"
                   && SelectedAppointment.RemainingAmount > 0;
        }

        private void CancelSelectedAppointment()
        {
            try
            {
                if (!CanCancelSelectedAppointment())
                {
                    DialogService.Show("Можно отменять только будущие активные записи.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _databaseService.CancelAppointment(SelectedAppointment.Id, _currentUser.Id);
                LoadAppointments();
                DialogService.Show("Запись отменена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка отмены записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PayOnline()
        {
            try
            {
                if (!CanPayOnline())
                {
                    DialogService.Show("Оплата недоступна для выбранной записи.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _databaseService.MarkAppointmentAsPaidByUser(SelectedAppointment.Id, _currentUser.Id);
                LoadAppointments();
                DialogService.Show("Оплата успешно проведена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка оплаты: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

