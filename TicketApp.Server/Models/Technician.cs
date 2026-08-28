using System.ComponentModel.DataAnnotations;

namespace TicketApp.Server.Models
{
    public class Technician
    {
        [Key]
        public long TechnicianID { get; set; }

        [Required]
        public string TechnicianName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}