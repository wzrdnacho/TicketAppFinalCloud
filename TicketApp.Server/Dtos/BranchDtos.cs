namespace TicketApp.Server.Dtos
{
    // This is for the Grid in BranchForm
    public class BranchLinkDto
    {
        public long BranchID { get; set; }
        public long CustomerID { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
    }

    // This is for the POST request in BranchForm
    public class CreateBranchDto
    {
        public long CustomerId { get; set; }
        public string BranchName { get; set; } = string.Empty;
    }
}