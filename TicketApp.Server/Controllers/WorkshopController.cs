using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WorkshopController : ControllerBase
    {
        private readonly AppDbContext _db;

        public WorkshopController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet("tickets")]
        [Authorize(Roles = "Admin,Workshop,Supervisor")]
        public async Task<ActionResult<IEnumerable<TicketListItemDto>>> GetWorkshopTickets()
        {
            var tickets = await _db.Tickets
                .Include(x => x.Customer)
                .Include(x => x.Branch)
                .Where(x => x.SendToWorkshop)
                .OrderByDescending(x => x.TicketNumber)
                .Select(x => new TicketListItemDto
                {
                    TicketNumber = x.TicketNumber,
                    CallDate = x.CallDate,
                    CustomerID = x.CustomerID,
                    CustomerName = x.Customer != null ? x.Customer.CustomerName : "",
                    BranchID = x.BranchID,
                    BranchName = x.Branch != null ? x.Branch.BranchName : "",
                    Status = x.Status,
                    Issuer = x.Issuer,
                    Equipment = x.Equipment,
                    SpareParts = x.SpareParts,
                    Issue = x.Issue,
                    FixDescription = x.FixDescription,
                    Remarks = x.Remarks,
                    StartTime = x.StartTime,
                    EndTime = x.EndTime,
                    SendToWorkshop = x.SendToWorkshop
                })
                .ToListAsync();

            return Ok(tickets);
        }

        [HttpGet("tickets/{ticketNumber:int}")]
        [Authorize(Roles = "Admin,Workshop,Supervisor")]
        public async Task<ActionResult<TicketListItemDto>> GetWorkshopTicket(int ticketNumber)
        {
            var ticket = await _db.Tickets
                .Include(x => x.Customer)
                .Include(x => x.Branch)
                .Where(x => x.SendToWorkshop && x.TicketNumber == ticketNumber)
                .Select(x => new TicketListItemDto
                {
                    TicketNumber = x.TicketNumber,
                    CallDate = x.CallDate,
                    CustomerID = x.CustomerID,
                    CustomerName = x.Customer != null ? x.Customer.CustomerName : "",
                    BranchID = x.BranchID,
                    BranchName = x.Branch != null ? x.Branch.BranchName : "",
                    Status = x.Status,
                    Issuer = x.Issuer,
                    Equipment = x.Equipment,
                    SpareParts = x.SpareParts,
                    Issue = x.Issue,
                    FixDescription = x.FixDescription,
                    Remarks = x.Remarks,
                    StartTime = x.StartTime,
                    EndTime = x.EndTime,
                    SendToWorkshop = x.SendToWorkshop
                })
                .FirstOrDefaultAsync();

            if (ticket == null)
                return NotFound();

            return Ok(ticket);
        }

        [HttpPut("tickets/{ticketNumber:int}")]
        [Authorize(Roles = "Workshop")]
        public async Task<ActionResult> UpdateWorkshopTicket(int ticketNumber, UpdateWorkshopTicketDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null)
                return NotFound("Ticket not found.");

            if (!ticket.SendToWorkshop)
                return BadRequest("This ticket is not marked for workshop.");

            ticket.Status = dto.Status;
            ticket.FixDescription = dto.FixDescription;
            ticket.Remarks = dto.Remarks;
            ticket.StartTime = dto.StartTime;
            ticket.EndTime = dto.EndTime;

            _db.AdminNotifications.Add(new Models.AdminNotification
            {
                CreatedAt = DateTime.UtcNow,
                Type = "WorkshopUpdate",
                TicketNumber = ticket.TicketNumber,
                Message = $"Workshop updated ticket #{ticket.TicketNumber}.",
                FromRole = "Workshop",
                IsRead = false
            });

            await _db.SaveChangesAsync();

            return NoContent();
        }


        [HttpPost("tickets/{ticketNumber:int}/request-edit")]
        [Authorize(Roles = "Workshop,Admin,Supervisor")]
        public async Task<ActionResult> RequestTicketEdit(int ticketNumber, [FromBody] WorkshopEditRequestDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null)
                return NotFound("Ticket not found.");

            // Format the message to include the optional remark the user typed
            string notificationMessage = string.IsNullOrWhiteSpace(dto.Remark)
                ? $"الورشة تطلب تعديل التذكرة رقم {ticket.TicketNumber}."
                : $"طلب تعديل من الورشة للتذكرة {ticket.TicketNumber} | ملاحظة: {dto.Remark}";

            _db.AdminNotifications.Add(new Models.AdminNotification
            {
                CreatedAt = DateTime.UtcNow,
                Type = "WorkshopEditRequest",
                TicketNumber = ticket.TicketNumber,
                Message = notificationMessage,
                FromRole = "Workshop",
                IsRead = false
            });

            await _db.SaveChangesAsync();

            // Return an OK (200) status so the WinForms app knows it succeeded
            return Ok();
        }
    }
}