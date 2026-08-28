namespace TicketApp.Server.Models
{
    public class PurchasePlanDto
    {
        public int ItemID { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public double Stock { get; set; }
        public double Requested { get; set; }
        public string Tickets { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public double Shortage { get; set; }
        public double ExtraAvailable { get; set; }
        public string Recommendation { get; set; } = string.Empty;
    }
}