using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    // THE FIX 1: Hardcode the exact URL WinForms is looking for
    [Route("api/supervisor/approvals")]
    [Authorize(Roles = "Supervisor")]
    public class SupervisorApprovalsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public SupervisorApprovalsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SupervisorApprovalQueueItemDto>>> GetQueue()
        {
            var items = await _db.Tickets
                .Include(x => x.Customer)
                .Include(x => x.Branch)
                .Select(x => new SupervisorApprovalQueueItemDto
                {
                    TicketNumber = x.TicketNumber,
                    CustomerName = x.Customer != null ? x.Customer.CustomerName : "",
                    BranchName = x.Branch != null ? x.Branch.BranchName : "",
                    Equipment = x.Equipment,
                    Issue = x.Issue,
                    SpareParts = x.SpareParts,
                    TechApprovalStatus = x.TechApprovalStatus ?? "Pending",
                    FinApprovalStatus = x.FinApprovalStatus ?? "Pending",
                    ApprovalState = x.ApprovalState ?? "Pending",
                    // Fetch the notes from the database
                    TechApprovalNote = x.TechApprovalNote,
                    FinApprovalNote = x.FinApprovalNote
                })
                // THE FIX: Perfect Sorting Order (Pending = 0, Approved = 1, Rejected = 2)
                .OrderBy(x => x.ApprovalState == "Pending" ? 0 : x.ApprovalState == "Approved" ? 1 : 2)
                .ThenByDescending(x => x.TicketNumber)
                .ToListAsync();

            return Ok(items);
        }

        // THE FIX 2: Change /technical to /tech
        [HttpPost("{ticketNumber:int}/tech")]
        public async Task<ActionResult> DecideTechnical(int ticketNumber, ApprovalDecisionDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound();

            if (dto.Status != "Approved" && dto.Status != "Rejected")
                return BadRequest("Status must be Approved or Rejected.");

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = int.TryParse(userIdClaim, out var parsed) ? parsed : null;

            ticket.TechApprovalStatus = dto.Status;
            ticket.TechApprovalBy = userId;
            ticket.TechApprovalAt = DateTime.UtcNow;
            ticket.TechApprovalNote = dto.Note?.Trim();
            ticket.ApprovalState = ComputeApprovalState(ticket.TechApprovalStatus, ticket.FinApprovalStatus);

            // THE NEW LOGIC: Auto-Cancel the ticket if the supervisor rejects it!
            if (ticket.ApprovalState == "Rejected")
            {
                ticket.Status = "ملغى";
            }
            else if (ticket.ApprovalState == "Approved" && ticket.Status == "ملغى")
            {
                // Optional safety net: If they accidentally rejected it and change their mind to Approved, 
                // bounce the ticket back to 'New' so it isn't stuck as cancelled.
                ticket.Status = "عطل جديد";
            }

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // THE FIX 3: Change /financial to /fin
        [HttpPost("{ticketNumber:int}/fin")]
        public async Task<ActionResult> DecideFinancial(int ticketNumber, ApprovalDecisionDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound();

            if (dto.Status != "Approved" && dto.Status != "Rejected")
                return BadRequest("Status must be Approved or Rejected.");

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = int.TryParse(userIdClaim, out var parsed) ? parsed : null;

            ticket.FinApprovalStatus = dto.Status;
            ticket.FinApprovalBy = userId;
            ticket.FinApprovalAt = DateTime.UtcNow;
            ticket.FinApprovalNote = dto.Note?.Trim();
            ticket.ApprovalState = ComputeApprovalState(ticket.TechApprovalStatus, ticket.FinApprovalStatus);

            // THE NEW LOGIC: Auto-Cancel the ticket if the supervisor rejects it!
            if (ticket.ApprovalState == "Rejected")
            {
                ticket.Status = "ملغى";
            }
            else if (ticket.ApprovalState == "Approved" && ticket.Status == "ملغى")
            {
                // Optional safety net: If they accidentally rejected it and change their mind to Approved, 
                // bounce the ticket back to 'New' so it isn't stuck as cancelled.
                ticket.Status = "عطل جديد";
            }

            await _db.SaveChangesAsync();
            return NoContent();
        }

        private static string ComputeApprovalState(string? tech, string? fin)
        {
            if (string.Equals(tech, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fin, "Rejected", StringComparison.OrdinalIgnoreCase))
                return "Rejected";

            if (string.Equals(tech, "Approved", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(fin, "Approved", StringComparison.OrdinalIgnoreCase))
                return "Approved";

            return "Pending";
        }

        [HttpPost("{ticketNumber:int}/notes")]
        public async Task<ActionResult> UpdateNotesOnly(int ticketNumber, [FromBody] UpdateNotesDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound("Ticket not found.");

            ticket.TechApprovalNote = dto.TechNote;
            ticket.FinApprovalNote = dto.FinNote;

            await _db.SaveChangesAsync();
            return Ok();
        }
        public class UpdateNotesDto
        {
            public string TechNote { get; set; } = string.Empty;
            public string FinNote { get; set; } = string.Empty;
        }
    }
}