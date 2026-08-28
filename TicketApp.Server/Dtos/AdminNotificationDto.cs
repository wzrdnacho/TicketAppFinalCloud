namespace TicketApp.Server.Dtos
{
    public class AdminNotificationDto
    {
        public int NotificationID { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Type { get; set; } = "";
        public int? TicketNumber { get; set; }
        public string Message { get; set; } = "";
        public string FromRole { get; set; } = "";
        public bool IsRead { get; set; }
    }
}