namespace TicketApp.Server.Models
{
    public class Customer
    {
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = "";

        public ICollection<CustomerBranch> CustomerBranches { get; set; } = new List<CustomerBranch>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}