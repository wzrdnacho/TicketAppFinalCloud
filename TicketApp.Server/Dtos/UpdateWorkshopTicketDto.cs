namespace TicketApp.Server.Dtos
{
    public class UpdateWorkshopTicketDto
    {
        public string? Status { get; set; }
        public string? FixDescription { get; set; }
        public string? Remarks { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
    }
}