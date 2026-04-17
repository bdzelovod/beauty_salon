using System;

namespace beauty_salon.Models
{
    public class ClientCard
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal OutstandingAmount { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public DateTime? NextVisitDate { get; set; }
        public string Note { get; set; }
    }
}
