namespace TicketApp.Server.Models
{
    public class AdminNotification
    {
        public int NotificationID { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Type { get; set; } = "";
        public int? TicketNumber { get; set; }
        public string Message { get; set; } = "";
        public string FromRole { get; set; } = "";
        public bool IsRead { get; set; }
    }
}