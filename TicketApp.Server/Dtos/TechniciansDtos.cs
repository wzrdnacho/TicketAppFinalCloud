namespace TicketApp.Server.Dtos
{
    public class TechnicianDto
    {
        public long TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class CreateTechnicianDto
    {
        public string TechnicianName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}