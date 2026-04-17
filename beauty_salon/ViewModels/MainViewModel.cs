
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
    public class MainViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private readonly Action _openServices;
        private readonly Action _openMyAppointments;

        private string _newServiceName;
        private string _newServiceDescription;
        private decimal _newServicePrice;
        private ServiceItem _selectedService;

        private Appointment _selectedAppointment;
        private string _selectedStatus;
        private decimal _adminPaymentAmount;

        private User _selectedUser;
        private DateTime _reportFromDate;
        private DateTime _reportToDate;
        private int _totalAppointments;
        private decimal _totalRevenue;

        private ClientCard _selectedClientCard;
        private string _clientNote;

        public MainViewModel(User currentUser, Action openServices, Action openMyAppointments)
        {
            CurrentUser = currentUser;
            _openServices = openServices;
            _openMyAppointments = openMyAppointments;
            _databaseService = new DatabaseService();

            Services = new ObservableCollection<ServiceItem>();
            AllAppointments = new ObservableCollection<Appointment>();
            Users = new ObservableCollection<User>();
            RevenueByService = new ObservableCollection<ServiceRevenueReportItem>();
            SelectedClientHistory = new ObservableCollection<Appointment>();

            AppointmentStatuses = new ObservableCollection<string>
            {
                "Новая",
                "Подтверждена",
                "Выполнена",
                "Отменена"
            };

            ReportFromDate = DateTime.Today.AddDays(-30);
            ReportToDate = DateTime.Today;

            OpenServicesCommand = new RelayCommand(_ => _openServices?.Invoke());
            OpenMyAppointmentsCommand = new RelayCommand(_ => _openMyAppointments?.Invoke());
            AddServiceCommand = new RelayCommand(_ => AddService(), _ => CanManageServices && !string.IsNullOrWhiteSpace(NewServiceName) && NewServicePrice > 0);
            DeleteServiceCommand = new RelayCommand(_ => DeleteService(), _ => CanManageServices && SelectedService != null);
            RefreshAdminDataCommand = new RelayCommand(_ => LoadAdminData(), _ => IsManagementUser);
            GrantAdminRoleCommand = new RelayCommand(_ => GrantAdminRole(), _ => IsAdmin && SelectedUser != null && !SelectedUser.IsAdmin);
            RevokeAdminRoleCommand = new RelayCommand(_ => RevokeAdminRole(), _ => IsAdmin && SelectedUser != null && SelectedUser.IsAdmin && !IsCurrentUserSelected);
            GrantManagerRoleCommand = new RelayCommand(_ => GrantManagerRole(), _ => IsAdmin && SelectedUser != null && !HasRole(SelectedUser, "Manager"));
            RevokeManagerRoleCommand = new RelayCommand(_ => RevokeManagerRole(), _ => IsAdmin && SelectedUser != null && HasRole(SelectedUser, "Manager"));
            EnsureClientRoleCommand = new RelayCommand(_ => EnsureClientRole(), _ => IsAdmin && SelectedUser != null);
            BuildReportCommand = new RelayCommand(_ => BuildReport(), _ => CanViewReports);

            UpdateAppointmentStatusCommand = new RelayCommand(_ => UpdateAppointmentStatus(), _ => CanManageAppointments && SelectedAppointment != null && !string.IsNullOrWhiteSpace(SelectedStatus));
            RegisterPaymentCommand = new RelayCommand(_ => RegisterPayment(), _ => false);
            SaveClientNoteCommand = new RelayCommand(_ => SaveClientNote(), _ => IsAdmin && SelectedUser != null);

            if (IsManagementUser)
            {
                LoadAdminData();
                BuildReport();
            }
        }

        public User CurrentUser { get; }
        public bool IsAdmin => CurrentUser.IsAdmin;
        public bool IsManager => CurrentUser.IsManager;
        public bool IsManagementUser => IsAdmin || IsManager;
        public bool CanManageServices => IsManagementUser;
        public bool CanManageUsersAndRoles => IsAdmin;
        public bool CanManageAppointments => IsManagementUser;
        public bool CanViewReports => IsManagementUser;
        public string WelcomeText => $"Здравствуйте, {CurrentUser.Username}";
        public bool IsCurrentUserSelected => SelectedUser != null && SelectedUser.Id == CurrentUser.Id;

        public ObservableCollection<ServiceItem> Services { get; }
        public ObservableCollection<Appointment> AllAppointments { get; }
        public ObservableCollection<User> Users { get; }
        public ObservableCollection<ServiceRevenueReportItem> RevenueByService { get; }
        public ObservableCollection<string> AppointmentStatuses { get; }
        public ObservableCollection<Appointment> SelectedClientHistory { get; }

        public string NewServiceName
        {
            get => _newServiceName;
            set { _newServiceName = value; OnPropertyChanged(); }
        }

        public string NewServiceDescription
        {
            get => _newServiceDescription;
            set { _newServiceDescription = value; OnPropertyChanged(); }
        }

        public decimal NewServicePrice
        {
            get => _newServicePrice;
            set { _newServicePrice = value; OnPropertyChanged(); }
        }

        public ServiceItem SelectedService
        {
            get => _selectedService;
            set { _selectedService = value; OnPropertyChanged(); }
        }

        public Appointment SelectedAppointment
        {
            get => _selectedAppointment;
            set
            {
                _selectedAppointment = value;
                OnPropertyChanged();

                if (_selectedAppointment != null)
                {
                    SelectedStatus = _selectedAppointment.Status;
                    AdminPaymentAmount = _selectedAppointment.RemainingAmount;
                }

                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                _selectedStatus = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public decimal AdminPaymentAmount
        {
            get => _adminPaymentAmount;
            set
            {
                _adminPaymentAmount = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public User SelectedUser
        {
            get => _selectedUser;
            set
            {
                _selectedUser = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsCurrentUserSelected));
                OnPropertyChanged(nameof(SelectedUserRolesText));

                LoadClientCard();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string SelectedUserRolesText => SelectedUser == null
            ? "Роли не выбраны"
            : string.Join(", ", SelectedUser.Roles);

        public DateTime ReportFromDate
        {
            get => _reportFromDate;
            set { _reportFromDate = value; OnPropertyChanged(); }
        }

        public DateTime ReportToDate
        {
            get => _reportToDate;
            set { _reportToDate = value; OnPropertyChanged(); }
        }

        public int TotalAppointments
        {
            get => _totalAppointments;
            set { _totalAppointments = value; OnPropertyChanged(); }
        }

        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set { _totalRevenue = value; OnPropertyChanged(); }
        }

        public ClientCard SelectedClientCard
        {
            get => _selectedClientCard;
            set { _selectedClientCard = value; OnPropertyChanged(); }
        }

        public string ClientNote
        {
            get => _clientNote;
            set { _clientNote = value; OnPropertyChanged(); }
        }

        public ICommand OpenServicesCommand { get; }
        public ICommand OpenMyAppointmentsCommand { get; }
        public ICommand AddServiceCommand { get; }
        public ICommand DeleteServiceCommand { get; }
        public ICommand RefreshAdminDataCommand { get; }
        public ICommand GrantAdminRoleCommand { get; }
        public ICommand RevokeAdminRoleCommand { get; }
        public ICommand GrantManagerRoleCommand { get; }
        public ICommand RevokeManagerRoleCommand { get; }
        public ICommand EnsureClientRoleCommand { get; }
        public ICommand BuildReportCommand { get; }
        public ICommand UpdateAppointmentStatusCommand { get; }
        public ICommand RegisterPaymentCommand { get; }
        public ICommand SaveClientNoteCommand { get; }
        private void LoadAdminData()
        {
            Services.Clear();
            foreach (var service in _databaseService.GetServices())
            {
                Services.Add(service);
            }

            AllAppointments.Clear();
            foreach (var appointment in _databaseService.GetAllAppointments())
            {
                AllAppointments.Add(appointment);
            }

            if (IsAdmin)
            {
                Users.Clear();
                foreach (var user in _databaseService.GetAllUsersWithRoles())
                {
                    Users.Add(user);
                }

                if (SelectedUser != null)
                {
                    SelectedUser = Users.FirstOrDefault(u => u.Id == SelectedUser.Id);
                }

                if (SelectedUser == null)
                {
                    SelectedUser = Users.FirstOrDefault();
                }
            }
        }

        private void AddService()
        {
            try
            {
                _databaseService.AddService(new ServiceItem
                {
                    Name = NewServiceName,
                    Description = NewServiceDescription,
                    Price = NewServicePrice
                });

                NewServiceName = string.Empty;
                NewServiceDescription = string.Empty;
                NewServicePrice = 0;

                LoadAdminData();
                DialogService.Show("Услуга добавлена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка добавления услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteService()
        {
            try
            {
                var hasLinkedAppointments = AllAppointments.Any(a => a.ServiceId == SelectedService.Id && a.Status != "Отменена");
                if (hasLinkedAppointments)
                {
                    DialogService.Show("Нельзя удалить услугу, по которой уже есть активные записи.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _databaseService.DeleteService(SelectedService.Id);
                LoadAdminData();
                DialogService.Show("Услуга удалена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка удаления услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateAppointmentStatus()
        {
            try
            {
                _databaseService.UpdateAppointmentStatus(SelectedAppointment.Id, SelectedStatus);
                LoadAdminData();
                DialogService.Show("Статус записи обновлен.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка обновления статуса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RegisterPayment()
        {
            try
            {
                _databaseService.RegisterAppointmentPayment(SelectedAppointment.Id, AdminPaymentAmount);
                LoadAdminData();
                BuildReport();
                DialogService.Show("Оплата зарегистрирована.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка регистрации оплаты: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GrantAdminRole()
        {
            try
            {
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Administrator");
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Client");
                LoadAdminData();
                DialogService.Show("Роль администратора назначена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка назначения роли: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RevokeAdminRole()
        {
            try
            {
                if (IsCurrentUserSelected)
                {
                    DialogService.Show("Нельзя снять роль администратора у текущего пользователя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _databaseService.RemoveRoleFromUser(SelectedUser.Id, "Administrator");
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Client");
                LoadAdminData();
                DialogService.Show("Роль администратора снята.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка снятия роли: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EnsureClientRole()
        {
            try
            {
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Client");
                LoadAdminData();
                DialogService.Show("Роль клиента подтверждена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка назначения роли клиента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GrantManagerRole()
        {
            try
            {
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Manager");
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Client");
                LoadAdminData();
                DialogService.Show("Роль менеджера назначена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка назначения роли менеджера: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RevokeManagerRole()
        {
            try
            {
                _databaseService.RemoveRoleFromUser(SelectedUser.Id, "Manager");
                _databaseService.AssignRoleToUser(SelectedUser.Id, "Client");
                LoadAdminData();
                DialogService.Show("Роль менеджера снята.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка снятия роли менеджера: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BuildReport()
        {
            try
            {
                var from = ReportFromDate.Date;
                var to = ReportToDate.Date;

                if (to < from)
                {
                    DialogService.Show("Дата окончания отчета не может быть раньше даты начала.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var summary = _databaseService.GetRevenueSummary(from, to.AddDays(1));
                TotalAppointments = summary.AppointmentsCount;
                TotalRevenue = summary.TotalRevenue;

                RevenueByService.Clear();
                foreach (var row in _databaseService.GetRevenueByService(from, to.AddDays(1)))
                {
                    RevenueByService.Add(row);
                }
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка построения отчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadClientCard()
        {
            if (SelectedUser == null)
            {
                SelectedClientCard = null;
                ClientNote = string.Empty;
                SelectedClientHistory.Clear();
                return;
            }

            try
            {
                SelectedClientCard = _databaseService.GetClientCard(SelectedUser.Id);
                ClientNote = SelectedClientCard.Note ?? string.Empty;

                SelectedClientHistory.Clear();
                foreach (var appointment in _databaseService.GetClientAppointmentsHistory(SelectedUser.Id))
                {
                    SelectedClientHistory.Add(appointment);
                }
            }
            catch
            {
                SelectedClientCard = null;
                ClientNote = string.Empty;
                SelectedClientHistory.Clear();
            }
        }

        private void SaveClientNote()
        {
            try
            {
                _databaseService.SaveClientNote(SelectedUser.Id, ClientNote);
                LoadClientCard();
                DialogService.Show("Заметка сохранена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DialogService.Show($"Ошибка сохранения заметки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool HasRole(User user, string roleName)
        {
            return user != null && user.Roles.Any(r => string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase));
        }
    }
}

