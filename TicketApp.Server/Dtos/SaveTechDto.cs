namespace TicketApp.Server.Dtos
{
    public class SaveTechDto
    {
        public long TechnicianID { get; set; }
        public int TechOrder { get; set; }
        public string Role { get; set; } = string.Empty;
    }
}