using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;
using TicketApp.Server.Models;


namespace TicketApp.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class JobOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public JobOrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/joborders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<JobOrderListDto>>> GetJobOrders()
        {
            // 1. Safely select the specific columns we need from the database first
            var rawData = await _context.Tickets
                .Where(t => t.JobOrderID != null)
                .Select(t => new
                {
                    JobOrderID = t.JobOrderID,
                    TicketNumber = t.TicketNumber,
                    BranchName = t.Branch != null ? t.Branch.BranchName : "غير معروف",
                    Remarks = t.Remarks
                })
                .ToListAsync();

            // 2. Group the data in memory where it can't crash Entity Framework
            var jobOrders = rawData
                .GroupBy(t => t.JobOrderID)
                .Select(g => new JobOrderListDto
                {
                    JobOrderID = g.Key ?? 0,
                    BranchName = g.First().BranchName,
                    Status = "جاري العمل", // Default status
                    Tickets = string.Join(", ", g.Select(x => x.TicketNumber)),
                    Remarks = g.First().Remarks ?? "—"
                })
                .OrderByDescending(j => j.JobOrderID) // Show newest orders at the top!
                .ToList();

            return Ok(jobOrders);
        }

        // GET: api/joborders/candidates
        [HttpGet("candidates")]
        public async Task<ActionResult<IEnumerable<JobOrderCandidateDto>>> GetCandidates(
            [FromQuery] string status, [FromQuery] string? branchName, [FromQuery] long? customerId)
        {
            var query = _context.Tickets.Where(t => t.JobOrderID == null);

            if (!string.IsNullOrWhiteSpace(status) && status != "الكل")
                query = query.Where(t => t.Status == status);

            if (!string.IsNullOrWhiteSpace(branchName) && branchName != "كل الفروع")
                query = query.Where(t => t.Branch.BranchName == branchName);

            var candidates = await query.Select(t => new JobOrderCandidateDto
            {
                TicketNumber = t.TicketNumber,
                CustomerName = t.Customer.CustomerName,
                Equipment = t.Equipment ?? "—",
                Issue = t.Issue ?? "—",
                SpareParts = t.SpareParts ?? "—"
            }).ToListAsync();

            return Ok(candidates);
        }

        // POST: api/joborders
        [HttpPost]
        public async Task<ActionResult<JobOrderDto>> SaveJobOrder([FromBody] SaveJobOrderDto dto)
        {
            // We use the ID to group these tickets together
            long jobOrderId = dto.JobOrderID ?? await _context.Tickets.MaxAsync(t => (long?)t.JobOrderID ?? 0) + 1;

            var tickets = await _context.Tickets.Where(t => dto.TicketNumbers.Contains(t.TicketNumber)).ToListAsync();

            foreach (var t in tickets)
            {
                t.JobOrderID = jobOrderId;
                t.Remarks = dto.Notes;
            }

            await _context.SaveChangesAsync();
            return Ok(new JobOrderDto { JobOrderID = jobOrderId });
        }


        [HttpGet("{id}/print-details")]
        public async Task<IActionResult> GetJobOrderPrintDetails(long id)
        {
            // Changed _db to _context to match this specific controller
            var printLines = await _context.Tickets
                .Include(t => t.Customer)
                .Where(t => t.JobOrderID == id)
                .Select(t => new JobOrderPrintLineDto
                {
                    Customer = t.Customer != null ? t.Customer.CustomerName : "غير معروف",
                    Equipment = t.Equipment ?? "",
                    Issue = t.Issue ?? "",
                    SpareParts = t.SpareParts ?? ""
                })
                .ToListAsync();

            return Ok(printLines);
        }


        // DELETE: api/joborders/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteJobOrder(long id)
        {
            var tickets = await _context.Tickets.Where(t => t.JobOrderID == id).ToListAsync();

            foreach (var t in tickets)
            {
                t.JobOrderID = null; // Unlink tickets
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}