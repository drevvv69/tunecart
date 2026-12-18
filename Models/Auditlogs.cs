using System;
using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string UserEmail { get; set; } = string.Empty;

        [Required]
        public string UserRole { get; set; } = string.Empty;

        [Required]
        public string Module { get; set; } = string.Empty; // e.g., "Accounts", "Inventory", "Sales", "Reservations", "Studio"

        [Required]
        public string Action { get; set; } = string.Empty; // e.g., "LOGIN", "CREATE", "UPDATE", "DELETE", "ROLE_CHANGE"

        [Required]
        public string Description { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}