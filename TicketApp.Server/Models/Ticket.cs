namespace TicketApp.Server.Models
{
    public class Ticket
    {
        public int TicketNumber { get; set; }

        public DateTime CallDate { get; set; }

        public int CustomerID { get; set; }
        public Customer? Customer { get; set; }

        public int BranchID { get; set; }
        public Branch? Branch { get; set; }

        public string? Status { get; set; }
        public string? Issuer { get; set; }
        public string? Equipment { get; set; }
        public string? SpareParts { get; set; }
        public string? Issue { get; set; }
        public string? FixDescription { get; set; }
        public string? Remarks { get; set; }

        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        public bool SendToWorkshop { get; set; }
        public bool SendToMaintenance { get; set; } 
        public bool NeedsReview { get; set; } 
        public string? TechApprovalStatus { get; set; }
        public int? TechApprovalBy { get; set; }
        public DateTime? TechApprovalAt { get; set; }
        public string? TechApprovalNote { get; set; }

        public string? FinApprovalStatus { get; set; }
        public int? FinApprovalBy { get; set; }
        public DateTime? FinApprovalAt { get; set; }
        public string? FinApprovalNote { get; set; }

        public string? ApprovalState { get; set; }

        public long? JobOrderID { get; set; }
        public ICollection<TicketTechnician> TicketTechnicians { get; set; } = new List<TicketTechnician>();

        
    }
}