namespace TicketApp.Server.Models
{
    public class InventoryItem
    {
        public int ItemID { get; set; }
        public string ItemName { get; set; } = "";
        public string? Unit { get; set; }
        public double MinLevel { get; set; }
        public bool IsActive { get; set; } = true;

        public InventoryStock? Stock { get; set; }
        public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();
        public ICollection<TicketPartRequest> TicketPartRequests { get; set; } = new List<TicketPartRequest>();
    }
}