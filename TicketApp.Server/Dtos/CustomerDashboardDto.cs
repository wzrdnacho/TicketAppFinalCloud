using System.Collections.Generic;

namespace TicketApp.Server.Dtos
{
    public class CustomerDashboardDto
    {
        public long CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public Dictionary<string, int> StatusCounts { get; set; } = new Dictionary<string, int>();
    }
}