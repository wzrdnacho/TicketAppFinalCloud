namespace TicketApp.Server.Dtos
{
    public class TicketPartRequestDto
    {
        public int RequestID { get; set; }
        public int TicketNumber { get; set; }

        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = "";
        public int BranchID { get; set; }
        public string BranchName { get; set; } = "";

        public int? ItemID { get; set; }
        public string? ItemName { get; set; }
        public double RequestedQty { get; set; }
        public string RequestedText { get; set; } = "";
        public string Status { get; set; } = "";
        public string? InventoryNote { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int? UpdatedByUserID { get; set; }
        public int HistoryCount { get; set; }
    }
}