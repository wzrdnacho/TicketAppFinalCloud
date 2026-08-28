namespace TicketApp.Server.Dtos
{
    public class CreateTicketPartRequestDto
    {
        public int TicketNumber { get; set; }
        public int? ItemID { get; set; }
        public double RequestedQty { get; set; }
        public string? RequestedText { get; set; }
        public string? InventoryNote { get; set; }
    }
}