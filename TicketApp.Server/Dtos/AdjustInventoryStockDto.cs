namespace TicketApp.Server.Dtos
{
    public class AdjustInventoryStockDto
    {
        public string Type { get; set; } = "";
        public double Qty { get; set; }
        public int? RefTicketNumber { get; set; }
        public string? Note { get; set; }
    }
}