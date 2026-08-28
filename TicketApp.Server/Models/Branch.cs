namespace TicketApp.Server.Models
{
    public class Branch
    {
        public int BranchID { get; set; }
        public string BranchName { get; set; } = "";

        public ICollection<CustomerBranch> CustomerBranches { get; set; } = new List<CustomerBranch>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}