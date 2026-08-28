namespace TicketApp.Server.Models
{
    public class InventoryMovement
    {
        public int MovementID { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Type { get; set; } = "";
        public int ItemID { get; set; }
        public double Qty { get; set; }
        public int? RefTicketNumber { get; set; }
        public string? Note { get; set; }

        public InventoryItem? Item { get; set; }
    }
}