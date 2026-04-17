using System.Collections.Generic;
using System.Linq;

namespace beauty_salon.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public List<string> Roles { get; set; } = new List<string>();

        public bool IsAdmin
        {
            get
            {
                return Roles.Any(r =>
                    string.Equals(r, "Administrator", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Admin", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Администратор", System.StringComparison.OrdinalIgnoreCase));
            }
        }

        public bool IsManager
        {
            get
            {
                return Roles.Any(r =>
                    string.Equals(r, "Manager", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Менеджер", System.StringComparison.OrdinalIgnoreCase));
            }
        }

        public string RolesText => string.Join(", ", Roles);
    }
}
