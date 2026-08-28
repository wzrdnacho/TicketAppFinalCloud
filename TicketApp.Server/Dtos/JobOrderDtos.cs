using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TicketApp.Server.Dtos
{
    public class JobOrderCandidateDto
    {
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string SpareParts { get; set; } = string.Empty;
    }

    public class SaveJobOrderDto
    {
        public long? JobOrderID { get; set; }
        public long BranchID { get; set; }
        public long CustomerID { get; set; }
        public string Notes { get; set; } = string.Empty;
        public List<long> TicketNumbers { get; set; } = new List<long>();
    }

    // Used when fetching an order to Edit
    public class JobOrderDto
    {
        public long JobOrderID { get; set; }
        public long BranchID { get; set; }
        public long CustomerID { get; set; }
        public string Notes { get; set; } = string.Empty;
        public List<long> TicketNumbers { get; set; } = new List<long>();
    }

    // Used for the Grid in JobOrderListForm
    public class JobOrderListDto
    {
        public long JobOrderID { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Tickets { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
    }

    public class JobOrderPrintLineDto
    {
        [JsonPropertyName("customer")]
        public string Customer { get; set; } = string.Empty;

        [JsonPropertyName("equipment")]
        public string Equipment { get; set; } = string.Empty;

        [JsonPropertyName("issue")]
        public string Issue { get; set; } = string.Empty;

        [JsonPropertyName("spareParts")]
        public string SpareParts { get; set; } = string.Empty;
    }
}