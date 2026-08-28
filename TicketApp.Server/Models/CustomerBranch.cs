namespace TicketApp.Server.Models
{
    public class CustomerBranch
    {
        public int CustomerBranchID { get; set; }

        public int CustomerID { get; set; }
        public Customer? Customer { get; set; }

        public int BranchID { get; set; }
        public Branch? Branch { get; set; }
    }
}