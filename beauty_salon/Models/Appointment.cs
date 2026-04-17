using System;

namespace beauty_salon.Models
{
    public class Appointment
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ServiceId { get; set; }
        public DateTime AppointmentDate { get; set; }

        public string Username { get; set; }
        public string ServiceName { get; set; }
        public decimal ServicePrice { get; set; }

        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public decimal PaidAmount { get; set; }

        public decimal RemainingAmount => ServicePrice > PaidAmount ? ServicePrice - PaidAmount : 0;
        public string StateText => string.IsNullOrWhiteSpace(Status) ? (AppointmentDate < DateTime.Now ? "Завершена" : "Запланирована") : Status;
    }
}
