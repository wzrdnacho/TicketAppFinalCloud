namespace TicketApp.Server.Dtos
{
    public class InventoryItemDto
    {
        public int ItemID { get; set; }
        public string ItemName { get; set; } = "";
        public string? Unit { get; set; }
        public double MinLevel { get; set; }
        public double Qty { get; set; }
        public bool IsActive { get; set; }
    }
}