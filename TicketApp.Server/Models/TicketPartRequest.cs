using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace TicketApp.Server.Models
{
    public class TicketPartRequest
    {
        [Key]
        public int RequestID { get; set; }
        public int TicketNumber { get; set; }

        [ForeignKey("TicketNumber")]
        public Ticket? Ticket { get; set; }
        public int? ItemID { get; set; }
        public double RequestedQty { get; set; }
        public string RequestedText { get; set; } = "";
        public string Status { get; set; } = string.Empty;
        public string? InventoryNote { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public int? UpdatedByUserID { get; set; }

        public string? RequestComment { get; set; }

        public InventoryItem? Item { get; set; }
    }
}