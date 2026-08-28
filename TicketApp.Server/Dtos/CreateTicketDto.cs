using System.Collections.Generic;

namespace TicketApp.Server.Dtos
{
    public class CreateTicketDto
    {
        public DateTime CallDate { get; set; }
        public int CustomerID { get; set; }
        public int BranchID { get; set; }
        public string? Status { get; set; }
        public string? Issuer { get; set; }
        public string? Equipment { get; set; }
        public string? Issue { get; set; }
        public string? FixDescription { get; set; }
        public string? Remarks { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool SendToWorkshop { get; set; }
        public bool SendToMaintenance { get; set; }
        public bool NeedsReview { get; set; }
        public List<TicketSparePartDto> SpareParts { get; set; } = new();
        public string SparePartsText { get; set; } = string.Empty;
    }
}