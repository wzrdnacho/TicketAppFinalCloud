namespace TicketApp.Server.Dtos
{
    public class CreateInventoryItemDto
    {
        public string ItemName { get; set; } = "";
        public string? Unit { get; set; }
        public double MinLevel { get; set; }
    }
}