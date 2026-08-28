namespace TicketApp.Server.Dtos
{
    public class UpdateFlagsDto
    {
        public bool? SendToWorkshop { get; set; }
        public bool? SendToMaintenance { get; set; }
        public bool? NeedsReview { get; set; }
    }
}