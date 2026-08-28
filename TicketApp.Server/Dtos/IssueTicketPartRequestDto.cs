namespace TicketApp.Server.Dtos
{
    public class IssueTicketPartRequestDto
    {
        public double QtyToIssue { get; set; }
        public string? Note { get; set; }
    }
}