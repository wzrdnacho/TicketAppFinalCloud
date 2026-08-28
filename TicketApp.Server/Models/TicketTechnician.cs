namespace TicketApp.Server.Models
{
    public class TicketTechnician
    {
        public int TicketNumber { get; set; }
        public Ticket? Ticket { get; set; }

        public long TechnicianID { get; set; }
        public Technician? Technician { get; set; }

        public int TechOrder { get; set; }
        public string Role { get; set; } = "تصليح"; // Default role
    }
}