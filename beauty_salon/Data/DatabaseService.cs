
using System;
using System.Collections.Generic;
using System.Configuration;
using beauty_salon.Models;
using MySql.Data.MySqlClient;

namespace beauty_salon.Data
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["BeautySalonDb"]?.ConnectionString
                                ?? throw new InvalidOperationException("Connection string 'BeautySalonDb' not found in App.config.");

            EnsureSchemaExtensions();
            EnsureCoreRolesAndAdminMapping();
        }

        public User RegisterAndLogin(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Логин и пароль обязательны.");
            }

            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                using (var existsCmd = new MySqlCommand("SELECT COUNT(1) FROM users WHERE username = @username", connection))
                {
                    existsCmd.Parameters.AddWithValue("@username", username);
                    var exists = Convert.ToInt32(existsCmd.ExecuteScalar());
                    if (exists > 0)
                    {
                        throw new InvalidOperationException("Пользователь с таким логином уже существует.");
                    }
                }

                var roleId = EnsureRole(connection, "Client");

                int userId;
                using (var insertUserCmd = new MySqlCommand("INSERT INTO users(username, password) VALUES(@username, @password); SELECT LAST_INSERT_ID();", connection))
                {
                    insertUserCmd.Parameters.AddWithValue("@username", username);
                    insertUserCmd.Parameters.AddWithValue("@password", password);
                    userId = Convert.ToInt32(insertUserCmd.ExecuteScalar());
                }

                using (var insertUserRoleCmd = new MySqlCommand("INSERT INTO user_roles(user_id, role_id) VALUES(@userId, @roleId)", connection))
                {
                    insertUserRoleCmd.Parameters.AddWithValue("@userId", userId);
                    insertUserRoleCmd.Parameters.AddWithValue("@roleId", roleId);
                    insertUserRoleCmd.ExecuteNonQuery();
                }
            }

            return Authenticate(username, password);
        }

        public User Authenticate(string username, string password)
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                User user = null;
                using (var userCmd = new MySqlCommand("SELECT id, username, password FROM users WHERE username = @username AND password = @password", connection))
                {
                    userCmd.Parameters.AddWithValue("@username", username);
                    userCmd.Parameters.AddWithValue("@password", password);

                    using (var reader = userCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            user = new User
                            {
                                Id = reader.GetInt32("id"),
                                Username = reader.GetString("username"),
                                Password = reader.GetString("password")
                            };
                        }
                    }
                }

                if (user == null)
                {
                    return null;
                }

                user.Roles = GetUserRoles(connection, user.Id);
                return user;
            }
        }

        public List<ServiceItem> GetServices()
        {
            var services = new List<ServiceItem>();

            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand("SELECT id, name, description, price FROM services ORDER BY name", connection))
            {
                connection.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        services.Add(new ServiceItem
                        {
                            Id = reader.GetInt32("id"),
                            Name = reader.GetString("name"),
                            Description = reader.IsDBNull(reader.GetOrdinal("description")) ? string.Empty : reader.GetString("description"),
                            Price = reader.GetDecimal("price")
                        });
                    }
                }
            }

            return services;
        }

        public void AddService(ServiceItem service)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand("INSERT INTO services(name, description, price) VALUES(@name, @description, @price)", connection))
            {
                cmd.Parameters.AddWithValue("@name", service.Name);
                cmd.Parameters.AddWithValue("@description", service.Description ?? string.Empty);
                cmd.Parameters.AddWithValue("@price", service.Price);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void DeleteService(int serviceId)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand("DELETE FROM services WHERE id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", serviceId);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateService(ServiceItem service)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand("UPDATE services SET name = @name, description = @description, price = @price WHERE id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", service.Id);
                cmd.Parameters.AddWithValue("@name", service.Name);
                cmd.Parameters.AddWithValue("@description", service.Description ?? string.Empty);
                cmd.Parameters.AddWithValue("@price", service.Price);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void AddAppointment(int userId, int serviceId, DateTime appointmentDate)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"INSERT INTO appointments(user_id, service_id, appointment_date, status, payment_status, paid_amount)
                                               VALUES(@userId, @serviceId, @date, 'Новая', 'Не оплачено', 0)", connection))
            {
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@serviceId", serviceId);
                cmd.Parameters.AddWithValue("@date", appointmentDate);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void CancelAppointment(int appointmentId, int userId)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"UPDATE appointments
                                               SET status = 'Отменена'
                                               WHERE id = @appointmentId
                                                 AND user_id = @userId
                                                 AND appointment_date > NOW()
                                                 AND status <> 'Выполнена'", connection))
            {
                cmd.Parameters.AddWithValue("@appointmentId", appointmentId);
                cmd.Parameters.AddWithValue("@userId", userId);
                connection.Open();

                var affected = cmd.ExecuteNonQuery();
                if (affected == 0)
                {
                    throw new InvalidOperationException("Запись не найдена или недоступна для отмены.");
                }
            }
        }

        public void UpdateAppointmentStatus(int appointmentId, string status)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand("UPDATE appointments SET status = @status WHERE id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@id", appointmentId);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void PayForAppointmentByUser(int appointmentId, int userId, decimal amount)
        {
            PayForAppointment(appointmentId, amount, userId);
        }

        public void MarkAppointmentAsPaidByUser(int appointmentId, int userId)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"
                UPDATE appointments a
                INNER JOIN services s ON s.id = a.service_id
                SET a.paid_amount = s.price,
                    a.payment_status = 'Оплачено'
                WHERE a.id = @id
                  AND a.user_id = @userId
                  AND a.status <> 'Отменена'", connection))
            {
                cmd.Parameters.AddWithValue("@id", appointmentId);
                cmd.Parameters.AddWithValue("@userId", userId);
                connection.Open();

                var affected = cmd.ExecuteNonQuery();
                if (affected == 0)
                {
                    throw new InvalidOperationException("Запись не найдена или недоступна для оплаты.");
                }
            }
        }

        public void RegisterAppointmentPayment(int appointmentId, decimal amount)
        {
            PayForAppointment(appointmentId, amount, null);
        }
        public List<Appointment> GetUserAppointments(int userId, DateTime? fromDate = null, DateTime? toDate = null, bool onlyUpcoming = false)
        {
            var clauses = new List<string> { "a.user_id = @userId" };

            return GetAppointments(
                BuildWhereClause(clauses, fromDate, toDate, onlyUpcoming),
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@userId", userId);
                    AddDateParameters(cmd, fromDate, toDate);
                });
        }

        public List<Appointment> GetAllAppointments(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var whereClause = BuildWhereClause(new List<string>(), fromDate, toDate, false);
            return GetAppointments(whereClause, cmd => AddDateParameters(cmd, fromDate, toDate));
        }

        public List<Appointment> GetClientAppointmentsHistory(int userId)
        {
            return GetUserAppointments(userId, null, null, false);
        }

        public List<User> GetAllUsersWithRoles()
        {
            var users = new List<User>();

            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                using (var cmd = new MySqlCommand("SELECT id, username, password FROM users ORDER BY username", connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new User
                        {
                            Id = reader.GetInt32("id"),
                            Username = reader.GetString("username"),
                            Password = reader.GetString("password")
                        });
                    }
                }

                foreach (var user in users)
                {
                    user.Roles = GetUserRoles(connection, user.Id);
                }
            }

            return users;
        }

        public ClientCard GetClientCard(int userId)
        {
            var card = new ClientCard { UserId = userId };

            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                using (var userCmd = new MySqlCommand("SELECT username FROM users WHERE id = @userId", connection))
                {
                    userCmd.Parameters.AddWithValue("@userId", userId);
                    card.Username = Convert.ToString(userCmd.ExecuteScalar()) ?? "-";
                }

                using (var summaryCmd = new MySqlCommand(@"SELECT
                        COUNT(CASE WHEN a.status <> 'Отменена' THEN 1 END) AS total_appointments,
                        COUNT(CASE WHEN a.status = 'Выполнена' THEN 1 END) AS completed_appointments,
                        IFNULL(SUM(CASE WHEN a.status <> 'Отменена' THEN a.paid_amount ELSE 0 END), 0) AS total_spent,
                        IFNULL(SUM(CASE WHEN a.status <> 'Отменена' THEN GREATEST(s.price - a.paid_amount, 0) ELSE 0 END), 0) AS outstanding_amount
                    FROM appointments a
                    INNER JOIN services s ON s.id = a.service_id
                    WHERE a.user_id = @userId", connection))
                {
                    summaryCmd.Parameters.AddWithValue("@userId", userId);
                    using (var reader = summaryCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            card.TotalAppointments = Convert.ToInt32(reader["total_appointments"]);
                            card.CompletedAppointments = Convert.ToInt32(reader["completed_appointments"]);
                            card.TotalSpent = Convert.ToDecimal(reader["total_spent"]);
                            card.OutstandingAmount = Convert.ToDecimal(reader["outstanding_amount"]);
                        }
                    }
                }

                using (var lastVisitCmd = new MySqlCommand(@"SELECT MAX(appointment_date)
                                                            FROM appointments
                                                            WHERE user_id = @userId
                                                              AND status <> 'Отменена'
                                                              AND appointment_date < NOW()", connection))
                {
                    lastVisitCmd.Parameters.AddWithValue("@userId", userId);
                    var value = lastVisitCmd.ExecuteScalar();
                    card.LastVisitDate = value == DBNull.Value || value == null ? (DateTime?)null : Convert.ToDateTime(value);
                }

                using (var nextVisitCmd = new MySqlCommand(@"SELECT MIN(appointment_date)
                                                            FROM appointments
                                                            WHERE user_id = @userId
                                                              AND status NOT IN ('Отменена', 'Выполнена')
                                                              AND appointment_date >= NOW()", connection))
                {
                    nextVisitCmd.Parameters.AddWithValue("@userId", userId);
                    var value = nextVisitCmd.ExecuteScalar();
                    card.NextVisitDate = value == DBNull.Value || value == null ? (DateTime?)null : Convert.ToDateTime(value);
                }

                using (var noteCmd = new MySqlCommand("SELECT note FROM client_notes WHERE user_id = @userId", connection))
                {
                    noteCmd.Parameters.AddWithValue("@userId", userId);
                    var value = noteCmd.ExecuteScalar();
                    card.Note = value == null || value == DBNull.Value ? string.Empty : Convert.ToString(value);
                }
            }

            return card;
        }

        public void SaveClientNote(int userId, string note)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"INSERT INTO client_notes(user_id, note, updated_at)
                                               VALUES(@userId, @note, NOW())
                                               ON DUPLICATE KEY UPDATE
                                                   note = VALUES(note),
                                                   updated_at = NOW()", connection))
            {
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@note", note ?? string.Empty);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void AssignRoleToUser(int userId, string roleName)
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();
                var roleId = EnsureRole(connection, roleName);

                using (var cmd = new MySqlCommand(@"INSERT INTO user_roles(user_id, role_id)
                                                   SELECT @userId, @roleId
                                                   WHERE NOT EXISTS (
                                                       SELECT 1 FROM user_roles WHERE user_id = @userId AND role_id = @roleId
                                                   )", connection))
                {
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@roleId", roleId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void RemoveRoleFromUser(int userId, string roleName)
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                using (var roleCmd = new MySqlCommand("SELECT id FROM roles WHERE name = @name LIMIT 1", connection))
                {
                    roleCmd.Parameters.AddWithValue("@name", roleName);
                    var roleIdObj = roleCmd.ExecuteScalar();
                    if (roleIdObj == null)
                    {
                        return;
                    }

                    var roleId = Convert.ToInt32(roleIdObj);
                    using (var deleteCmd = new MySqlCommand("DELETE FROM user_roles WHERE user_id = @userId AND role_id = @roleId", connection))
                    {
                        deleteCmd.Parameters.AddWithValue("@userId", userId);
                        deleteCmd.Parameters.AddWithValue("@roleId", roleId);
                        deleteCmd.ExecuteNonQuery();
                    }
                }
            }
        }
        public RevenueSummary GetRevenueSummary(DateTime fromDate, DateTime toDate)
        {
            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"SELECT COUNT(*) AS appointments_count,
                                                      IFNULL(SUM(a.paid_amount), 0) AS total_revenue
                                               FROM appointments a
                                               WHERE a.status <> 'Отменена'
                                                 AND a.appointment_date >= @fromDate
                                                 AND a.appointment_date < @toDate", connection))
            {
                cmd.Parameters.AddWithValue("@fromDate", fromDate);
                cmd.Parameters.AddWithValue("@toDate", toDate);
                connection.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new RevenueSummary
                        {
                            AppointmentsCount = Convert.ToInt32(reader["appointments_count"]),
                            TotalRevenue = Convert.ToDecimal(reader["total_revenue"])
                        };
                    }
                }
            }

            return new RevenueSummary();
        }

        public List<ServiceRevenueReportItem> GetRevenueByService(DateTime fromDate, DateTime toDate)
        {
            var result = new List<ServiceRevenueReportItem>();

            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(@"SELECT s.name AS service_name,
                                                      COUNT(a.id) AS appointments_count,
                                                      IFNULL(SUM(a.paid_amount), 0) AS revenue
                                               FROM services s
                                               LEFT JOIN appointments a ON a.service_id = s.id
                                                    AND a.status <> 'Отменена'
                                                    AND a.appointment_date >= @fromDate
                                                    AND a.appointment_date < @toDate
                                               GROUP BY s.id, s.name
                                               ORDER BY revenue DESC, s.name", connection))
            {
                cmd.Parameters.AddWithValue("@fromDate", fromDate);
                cmd.Parameters.AddWithValue("@toDate", toDate);
                connection.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new ServiceRevenueReportItem
                        {
                            ServiceName = reader.GetString("service_name"),
                            AppointmentsCount = Convert.ToInt32(reader["appointments_count"]),
                            Revenue = Convert.ToDecimal(reader["revenue"])
                        });
                    }
                }
            }

            return result;
        }

        private void PayForAppointment(int appointmentId, decimal amount, int? userId)
        {
            if (amount <= 0)
            {
                throw new InvalidOperationException("Сумма оплаты должна быть больше 0.");
            }

            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                decimal servicePrice;
                decimal paidAmount;
                string status;

                var selectSql = @"SELECT s.price, a.paid_amount, a.status
                                  FROM appointments a
                                  INNER JOIN services s ON s.id = a.service_id
                                  WHERE a.id = @id";

                if (userId.HasValue)
                {
                    selectSql += " AND a.user_id = @userId";
                }

                using (var cmd = new MySqlCommand(selectSql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", appointmentId);
                    if (userId.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@userId", userId.Value);
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            throw new InvalidOperationException("Запись не найдена.");
                        }

                        servicePrice = reader.GetDecimal("price");
                        paidAmount = reader.GetDecimal("paid_amount");
                        status = reader.GetString("status");
                    }
                }

                if (string.Equals(status, "Отменена", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Нельзя оплатить отмененную запись.");
                }

                var newPaid = paidAmount + amount;
                if (newPaid > servicePrice)
                {
                    newPaid = servicePrice;
                }

                var paymentStatus = GetPaymentStatus(newPaid, servicePrice);

                using (var updateCmd = new MySqlCommand(@"UPDATE appointments
                                                         SET paid_amount = @paidAmount,
                                                             payment_status = @paymentStatus
                                                         WHERE id = @id", connection))
                {
                    updateCmd.Parameters.AddWithValue("@paidAmount", newPaid);
                    updateCmd.Parameters.AddWithValue("@paymentStatus", paymentStatus);
                    updateCmd.Parameters.AddWithValue("@id", appointmentId);
                    updateCmd.ExecuteNonQuery();
                }
            }
        }

        private static string GetPaymentStatus(decimal paidAmount, decimal servicePrice)
        {
            if (paidAmount <= 0)
            {
                return "Не оплачено";
            }

            if (paidAmount >= servicePrice)
            {
                return "Оплачено";
            }

            return "Частично оплачено";
        }

        private List<Appointment> GetAppointments(string whereClause, Action<MySqlCommand> parameterize)
        {
            var appointments = new List<Appointment>();

            var query = $@"SELECT a.id, a.user_id, a.service_id, a.appointment_date,
                                   a.status, a.payment_status, a.paid_amount,
                                   u.username, s.name AS service_name, s.price
                            FROM appointments a
                            INNER JOIN users u ON u.id = a.user_id
                            INNER JOIN services s ON s.id = a.service_id
                            {whereClause}
                            ORDER BY a.appointment_date";

            using (var connection = new MySqlConnection(_connectionString))
            using (var cmd = new MySqlCommand(query, connection))
            {
                parameterize?.Invoke(cmd);
                connection.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        appointments.Add(new Appointment
                        {
                            Id = reader.GetInt32("id"),
                            UserId = reader.GetInt32("user_id"),
                            ServiceId = reader.GetInt32("service_id"),
                            AppointmentDate = reader.GetDateTime("appointment_date"),
                            Status = reader.GetString("status"),
                            PaymentStatus = reader.GetString("payment_status"),
                            PaidAmount = reader.GetDecimal("paid_amount"),
                            Username = reader.GetString("username"),
                            ServiceName = reader.GetString("service_name"),
                            ServicePrice = reader.GetDecimal("price")
                        });
                    }
                }
            }

            return appointments;
        }
        private List<string> GetUserRoles(MySqlConnection connection, int userId)
        {
            var roles = new List<string>();
            using (var roleCmd = new MySqlCommand(@"SELECT r.name FROM roles r
                                                   INNER JOIN user_roles ur ON ur.role_id = r.id
                                                   WHERE ur.user_id = @userId", connection))
            {
                roleCmd.Parameters.AddWithValue("@userId", userId);
                using (var roleReader = roleCmd.ExecuteReader())
                {
                    while (roleReader.Read())
                    {
                        roles.Add(roleReader.GetString("name"));
                    }
                }
            }

            return roles;
        }

        private static string BuildWhereClause(List<string> clauses, DateTime? fromDate, DateTime? toDate, bool onlyUpcoming)
        {
            if (fromDate.HasValue)
            {
                clauses.Add("a.appointment_date >= @fromDate");
            }

            if (toDate.HasValue)
            {
                clauses.Add("a.appointment_date < @toDate");
            }

            if (onlyUpcoming)
            {
                clauses.Add("a.appointment_date >= NOW()");
                clauses.Add("a.status <> 'Отменена'");
            }

            return clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        }

        private static void AddDateParameters(MySqlCommand cmd, DateTime? fromDate, DateTime? toDate)
        {
            if (fromDate.HasValue)
            {
                cmd.Parameters.AddWithValue("@fromDate", fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                cmd.Parameters.AddWithValue("@toDate", toDate.Value.Date.AddDays(1));
            }
        }

        private int EnsureRole(MySqlConnection connection, string roleName)
        {
            using (var getRoleCmd = new MySqlCommand("SELECT id FROM roles WHERE name = @name LIMIT 1", connection))
            {
                getRoleCmd.Parameters.AddWithValue("@name", roleName);
                var existingId = getRoleCmd.ExecuteScalar();
                if (existingId != null)
                {
                    return Convert.ToInt32(existingId);
                }
            }

            using (var createRoleCmd = new MySqlCommand("INSERT INTO roles(name) VALUES(@name); SELECT LAST_INSERT_ID();", connection))
            {
                createRoleCmd.Parameters.AddWithValue("@name", roleName);
                return Convert.ToInt32(createRoleCmd.ExecuteScalar());
            }
        }

        private void EnsureSchemaExtensions()
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                EnsureColumnExists(connection, "appointments", "status", "VARCHAR(32) NOT NULL DEFAULT 'Новая'");
                EnsureColumnExists(connection, "appointments", "payment_status", "VARCHAR(32) NOT NULL DEFAULT 'Не оплачено'");
                EnsureColumnExists(connection, "appointments", "paid_amount", "DECIMAL(10,2) NOT NULL DEFAULT 0");

                using (var createNotesTable = new MySqlCommand(@"CREATE TABLE IF NOT EXISTS client_notes (
                                                                    user_id INT PRIMARY KEY,
                                                                    note TEXT,
                                                                    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                                                                    CONSTRAINT fk_client_notes_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
                                                                )", connection))
                {
                    createNotesTable.ExecuteNonQuery();
                }
            }
        }

        private void EnsureColumnExists(MySqlConnection connection, string tableName, string columnName, string definitionSql)
        {
            using (var existsCmd = new MySqlCommand(@"SELECT COUNT(1)
                                                     FROM INFORMATION_SCHEMA.COLUMNS
                                                     WHERE TABLE_SCHEMA = DATABASE()
                                                       AND TABLE_NAME = @table
                                                       AND COLUMN_NAME = @column", connection))
            {
                existsCmd.Parameters.AddWithValue("@table", tableName);
                existsCmd.Parameters.AddWithValue("@column", columnName);

                var exists = Convert.ToInt32(existsCmd.ExecuteScalar()) > 0;
                if (exists)
                {
                    return;
                }
            }

            var alterSql = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {definitionSql}";
            using (var alterCmd = new MySqlCommand(alterSql, connection))
            {
                alterCmd.ExecuteNonQuery();
            }
        }

        private void EnsureCoreRolesAndAdminMapping()
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                connection.Open();

                var adminRoleId = EnsureRole(connection, "Administrator");
                EnsureRole(connection, "Client");
                EnsureRole(connection, "Manager");

                using (var adminUserCmd = new MySqlCommand("SELECT id FROM users WHERE username = 'admin' LIMIT 1", connection))
                {
                    var adminIdObj = adminUserCmd.ExecuteScalar();
                    if (adminIdObj == null)
                    {
                        return;
                    }

                    var adminUserId = Convert.ToInt32(adminIdObj);
                    using (var mapCmd = new MySqlCommand(@"INSERT INTO user_roles(user_id, role_id)
                                                          SELECT @userId, @roleId
                                                          WHERE NOT EXISTS (
                                                              SELECT 1 FROM user_roles WHERE user_id = @userId AND role_id = @roleId
                                                          )", connection))
                    {
                        mapCmd.Parameters.AddWithValue("@userId", adminUserId);
                        mapCmd.Parameters.AddWithValue("@roleId", adminRoleId);
                        mapCmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
