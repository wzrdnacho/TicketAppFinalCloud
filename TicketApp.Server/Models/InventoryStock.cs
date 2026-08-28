namespace TicketApp.Server.Models
{
    public class InventoryStock
    {
        public int ItemID { get; set; }
        public double Qty { get; set; }

        public InventoryItem? Item { get; set; }
    }
}