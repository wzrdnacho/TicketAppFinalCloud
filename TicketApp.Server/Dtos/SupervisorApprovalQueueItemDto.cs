namespace TicketApp.Server.Dtos
{
    public class SupervisorApprovalQueueItemDto
    {
        public int TicketNumber { get; set; }
        public string CustomerName { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string? Equipment { get; set; }
        public string? Issue { get; set; }
        public string? SpareParts { get; set; }

        public string TechApprovalStatus { get; set; } = "Pending";
        public string FinApprovalStatus { get; set; } = "Pending";
        public string ApprovalState { get; set; } = "Pending";

        // ADDED: So the notes travel to the UI
        public string? TechApprovalNote { get; set; }
        public string? FinApprovalNote { get; set; }
    }
}