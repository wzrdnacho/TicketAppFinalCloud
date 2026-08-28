using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos; // Added this to recognize the new DTO

namespace TicketApp.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("customers")]
        public async Task<IActionResult> GetCustomerDashboard()
        {
            // 1. Fetch only the necessary columns from the DB safely
            var rawData = await _context.Tickets
                .Include(t => t.Customer)
                .Select(t => new
                {
                    CustomerId = t.CustomerID,
                    CustomerName = t.Customer != null ? t.Customer.CustomerName : "غير معروف",
                    Status = t.Status ?? "عطل جديد"
                })
                .ToListAsync();

            // 2. Group the data in-memory to build the exact dictionary the UI expects
            var dashboardData = rawData
                .GroupBy(t => new { t.CustomerId, t.CustomerName })
                .Select(g => new CustomerDashboardDto
                {
                    CustomerId = g.Key.CustomerId,
                    CustomerName = g.Key.CustomerName,
                    // Group by status within each customer, and count them into a dictionary
                    StatusCounts = g.GroupBy(x => x.Status)
                                    .ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .ToList();

            return Ok(dashboardData);
        }
    }
}