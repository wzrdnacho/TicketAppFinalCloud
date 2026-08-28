namespace TicketApp.Server.Dtos
{
    public class UpdateInventoryItemDto
    {
        public string ItemName { get; set; } = "";
        public string? Unit { get; set; }
        public double MinLevel { get; set; }
        public bool IsActive { get; set; }
    }
}