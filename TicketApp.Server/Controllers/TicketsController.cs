using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.IO;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;
using TicketApp.Server.Models;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TicketsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Inventory,Workshop,Supervisor")]
        public async Task<ActionResult<IEnumerable<TicketListItemDto>>> GetTickets(
            [FromQuery] int? customerId,
            [FromQuery] int? branchId,
            [FromQuery] string? status,
            [FromQuery] string? statusGroup,
            [FromQuery] int? ticketType,
            [FromQuery] long? technicianId)
        {
            var query = _db.Tickets
                .Include(x => x.Customer)
                .Include(x => x.Branch)
                .AsQueryable();

            if (customerId.HasValue) query = query.Where(x => x.CustomerID == customerId.Value);
            if (branchId.HasValue) query = query.Where(x => x.BranchID == branchId.Value);

            // THE SMART FILTER LOGIC
            if (!string.IsNullOrWhiteSpace(status))
            {
                // If they explicitly ask for a specific status (including "مؤرشف"), give it to them
                query = query.Where(x => x.Status == status);
            }
            else if (!string.IsNullOrWhiteSpace(statusGroup))
            {
                var statuses = statusGroup.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                          .Select(s => s.Trim())
                                          .ToList();
                query = query.Where(x => statuses.Contains(x.Status));
            }
            else
            {
                // THE LAG KILLER: If they didn't specify a status, hide ALL archived tickets by default!
                query = query.Where(x => x.Status != "مؤرشف");
            }

            if (ticketType.HasValue)
            {
                if (ticketType.Value == 1) query = query.Where(x => x.SendToWorkshop == false && x.SendToMaintenance == false);
                else if (ticketType.Value == 2) query = query.Where(x => x.SendToWorkshop == true);
                else if (ticketType.Value == 3) query = query.Where(x => x.SendToMaintenance == true);
                else if (ticketType.Value == 4) query = query.Where(x => x.NeedsReview == true);
            }

            if (technicianId.HasValue)
            {
                query = query.Where(x => x.TicketTechnicians.Any(tt => tt.TechnicianID == technicianId.Value));
            }

            var tickets = await query
                .OrderByDescending(x => x.TicketNumber)
                .Take(500) // ENTERPRISE SAFETY NET: Never load more than 500 rows at once!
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
                    SendToWorkshop = x.SendToWorkshop,
                    SendToMaintenance = x.SendToMaintenance,
                    NeedsReview = x.NeedsReview,
                    ApprovalState = x.ApprovalState
                })
                .ToListAsync();

            return Ok(tickets);
        }

        [HttpGet("{ticketNumber:int}")]
        [Authorize(Roles = "Admin,Inventory,Workshop,Supervisor")]
        public async Task<ActionResult<TicketListItemDto>> GetTicket(int ticketNumber)
        {
            var ticket = await _db.Tickets
                .Include(x => x.Customer)
                .Include(x => x.Branch)
                .Where(x => x.TicketNumber == ticketNumber)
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
                    SendToWorkshop = x.SendToWorkshop,
                    SendToMaintenance = x.SendToMaintenance,
                    NeedsReview = x.NeedsReview,
                    ApprovalState = x.ApprovalState // <-- ADDED HERE
                })
                .FirstOrDefaultAsync();

            if (ticket == null) return NotFound();
            return Ok(ticket);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> CreateTicket(CreateTicketDto dto)
        {
            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // 1. Build the parts string
                string partsString = dto.SpareParts != null && dto.SpareParts.Any()
                    ? string.Join(", ", dto.SpareParts.Select(p => p.Quantity > 1 ? $"{p.PartName} × {p.Quantity}" : p.PartName))
                    : "";

                // 2. Grab your manual note
                string note = dto.SparePartsText ?? "";

                // 3. Combine them ONLY for the main Ticket grid
                string combinedSummary = string.IsNullOrWhiteSpace(note) ? partsString : (string.IsNullOrWhiteSpace(partsString) ? note : $"{partsString} | {note}");

                var ticket = new Ticket
                {
                    CallDate = dto.CallDate,
                    CustomerID = dto.CustomerID,
                    BranchID = dto.BranchID,
                    Status = dto.Status,
                    Issuer = dto.Issuer,
                    Equipment = dto.Equipment,
                    SpareParts = combinedSummary, // Main Tickets table gets the combined string
                    Issue = dto.Issue,
                    FixDescription = dto.FixDescription,
                    Remarks = dto.Remarks,
                    StartTime = dto.StartTime,
                    EndTime = dto.EndTime,
                    SendToWorkshop = dto.SendToWorkshop,
                    SendToMaintenance = dto.SendToMaintenance,
                    NeedsReview = dto.NeedsReview
                };

                _db.Tickets.Add(ticket);
                await _db.SaveChangesAsync();

                if (dto.SpareParts != null && dto.SpareParts.Any())
                {
                    var parts = dto.SpareParts.Select(sp => new TicketSparePart
                    {
                        TicketNumber = ticket.TicketNumber,
                        PartName = sp.PartName,
                        Quantity = sp.Quantity,
                        PartId = sp.PartId
                    }).ToList();

                    _db.TicketSpareParts.AddRange(parts);

                    // Create the base request row. Status gets set by the Global Engine below.
                    _db.TicketPartRequests.Add(new TicketPartRequest
                    {
                        TicketNumber = ticket.TicketNumber,
                        Status = "Requested",
                        UpdatedAt = DateTime.UtcNow,
                        // ONLY save the manual note, never the part names!
                        RequestComment = string.IsNullOrWhiteSpace(note) ? "" : note
                    });
                }

                await _db.SaveChangesAsync();

                // Fire Global Engine so it syncs up properly with all existing tickets
                await ReevaluateAllPendingRequestsAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetTicket), new { ticketNumber = ticket.TicketNumber }, new { ticket.TicketNumber });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpPost("{ticketNumber:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> UpdateTicket(int ticketNumber, UpdateTicketDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound();

            ticket.CallDate = dto.CallDate;
            ticket.CustomerID = dto.CustomerID;
            ticket.BranchID = dto.BranchID;
            ticket.Status = dto.Status;
            ticket.Issuer = dto.Issuer;
            ticket.Equipment = dto.Equipment;
            string partsString = dto.SpareParts != null && dto.SpareParts.Any()
    ? string.Join(", ", dto.SpareParts.Select(p => p.Quantity > 1 ? $"{p.PartName} × {p.Quantity}" : p.PartName))
    : "";
            string note = dto.SparePartsText ?? "";
            string combinedSummary = string.IsNullOrWhiteSpace(note) ? partsString : (string.IsNullOrWhiteSpace(partsString) ? note : $"{partsString} | {note}");

            ticket.SpareParts = combinedSummary;

            // Dynamically update the note in the Inventory Requests grid!
            var req = await _db.TicketPartRequests.FirstOrDefaultAsync(r => r.TicketNumber == ticketNumber);
            if (req != null)
            {
                req.RequestComment = string.IsNullOrWhiteSpace(note) ? "" : note;
            }
            ticket.Issue = dto.Issue;
            ticket.FixDescription = dto.FixDescription;
            ticket.Remarks = dto.Remarks;
            ticket.StartTime = dto.StartTime;
            ticket.EndTime = dto.EndTime;
            ticket.SendToWorkshop = dto.SendToWorkshop;
            ticket.SendToMaintenance = dto.SendToMaintenance;
            ticket.NeedsReview = dto.NeedsReview;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{ticketNumber:int}/technicians")]
        [Authorize(Roles = "Admin,Workshop,Supervisor")]
        public async Task<IActionResult> SaveTicketTechnicians(int ticketNumber, [FromBody] List<SaveTechDto> techs)
        {
            var ticket = await _db.Tickets
                .Include(t => t.TicketTechnicians)
                .FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);

            if (ticket == null) return NotFound("Ticket not found.");

            _db.TicketTechnicians.RemoveRange(ticket.TicketTechnicians);

            foreach (var t in techs)
            {
                _db.TicketTechnicians.Add(new TicketTechnician
                {
                    TicketNumber = ticketNumber,
                    TechnicianID = t.TechnicianID,
                    TechOrder = t.TechOrder,
                    Role = t.Role
                });
            }

            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("{ticketNumber:int}/technicians")]
        [Authorize]
        public async Task<IActionResult> GetTicketTechnicians(int ticketNumber)
        {
            var techs = await _db.TicketTechnicians
                .Where(t => t.TicketNumber == ticketNumber)
                .Select(t => new { t.TechnicianID, t.TechOrder, t.Role })
                .ToListAsync();

            return Ok(techs);
        }

        [HttpPost("{ticketNumber:int}/flags")]
        [Authorize]
        public async Task<IActionResult> UpdateTicketFlags(int ticketNumber, [FromBody] UpdateFlagsDto dto)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);
            if (ticket == null) return NotFound();

            if (dto.SendToWorkshop.HasValue) ticket.SendToWorkshop = dto.SendToWorkshop.Value;
            if (dto.SendToMaintenance.HasValue) ticket.SendToMaintenance = dto.SendToMaintenance.Value;
            if (dto.NeedsReview.HasValue) ticket.NeedsReview = dto.NeedsReview.Value;

            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("{ticketNumber:int}/spares")]
        [Authorize]
        public async Task<IActionResult> SaveTicketSpares(int ticketNumber, [FromBody] List<TicketSparePartDto> parts)
        {
            var existingSpares = await _db.TicketSpareParts.Where(p => p.TicketNumber == ticketNumber).ToListAsync();
            _db.TicketSpareParts.RemoveRange(existingSpares);

            foreach (var p in parts)
            {
                _db.TicketSpareParts.Add(new TicketSparePart
                {
                    TicketNumber = ticketNumber,
                    PartName = p.PartName,
                    Quantity = p.Quantity,
                    PartId = p.PartId
                });
            }

            await _db.SaveChangesAsync();
            await _db.SaveChangesAsync();

            // 1. Create or remove the base Request Row based on whether parts were sent
            await EvaluateAndSavePartRequestStatus(ticketNumber, parts);

            // 2. Fire Global Engine to recalculate allocations for EVERY ticket
            await ReevaluateAllPendingRequestsAsync();

            return Ok();
        }

        [HttpGet("{ticketNumber:int}/spares")]
        [Authorize]
        public async Task<IActionResult> GetTicketSpares(int ticketNumber)
        {
            var spares = await _db.TicketSpareParts
                .Where(p => p.TicketNumber == ticketNumber)
                .Select(p => new TicketSparePartDto
                {
                    PartId = p.PartId,
                    PartName = p.PartName,
                    Quantity = p.Quantity ?? 1
                })
                .ToListAsync();

            return Ok(spares);
        }

        [HttpGet("available-parts")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetAvailableParts([FromQuery] int? excludeTicketId)
        {
            var items = await _db.InventoryItems.Include(i => i.Stock).Where(i => i.IsActive).ToListAsync();

            var result = items.Select(i => {
                int physicalStock = (int)(i.Stock?.Qty ?? 0);
                return new InventoryItemDto
                {
                    ItemID = i.ItemID,
                    ItemName = i.ItemName,
                    Unit = i.Unit,
                    IsActive = i.IsActive,
                    Qty = physicalStock // Raw physical stock!
                };
            }).OrderBy(i => i.ItemName).ToList();

            return Ok(result);
        }

        [HttpGet("migrate-legacy-statuses")]
        [AllowAnonymous]
        public async Task<IActionResult> MigrateLegacyStatuses()
        {
            await ReevaluateAllPendingRequestsAsync();
            return Ok($"Migration Complete! The Independent Engine has evaluated all tickets against the raw physical stock.");
        }

        // ==========================================
        // 4. TICKET IMAGES LOGIC (CLOUD SAFE DATABASE)
        // ==========================================

        [HttpGet("{ticketNumber:int}/images")]
        [Authorize]
        public async Task<IActionResult> GetTicketImages(int ticketNumber)
        {
            // Dynamically gets the base URL
            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            var urls = await _db.TicketImages
                .Where(i => i.TicketNumber == ticketNumber)
                .Select(i => $"{baseUrl}/api/tickets/image-file/{i.Id}")
                .ToListAsync();

            return Ok(urls);
        }

        [HttpGet("image-file/{id:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetImageFile(Guid id)
        {
            var img = await _db.TicketImages.FindAsync(id);
            if (img == null || img.ImageData == null) return NotFound("Image not found in database.");

            return File(img.ImageData, img.ContentType ?? "image/jpeg");
        }

        [HttpPost("{ticketNumber:int}/images")]
        [Authorize]
        public async Task<IActionResult> UploadImage(int ticketNumber, IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم العثور على صورة صالحة.");

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);

            var img = new TicketImage
            {
                TicketNumber = ticketNumber,
                FileName = file.FileName,
                ContentType = file.ContentType,
                ImageData = ms.ToArray(),
                UploadedAt = DateTime.UtcNow
            };

            _db.TicketImages.Add(img);
            await _db.SaveChangesAsync();

            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            return Ok(new { imageUrl = $"{baseUrl}/api/tickets/image-file/{img.Id}" });
        }

        public class DeleteImageDto { public string ImageUrl { get; set; } = string.Empty; }

        [HttpPost("{ticketNumber:int}/images/delete")]
        [Authorize]
        public async Task<IActionResult> DeleteImage(int ticketNumber, [FromBody] DeleteImageDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ImageUrl)) return BadRequest();

            var idString = dto.ImageUrl.Split('/').LastOrDefault();
            if (Guid.TryParse(idString, out Guid id))
            {
                var img = await _db.TicketImages.FirstOrDefaultAsync(i => i.Id == id && i.TicketNumber == ticketNumber);
                if (img != null)
                {
                    _db.TicketImages.Remove(img);
                    await _db.SaveChangesAsync();
                }
            }

            return Ok();
        }

        // DTO for the Archive request
        public class ArchiveTicketsDto
        {
            public DateTime FromDate { get; set; }
            public DateTime ToDate { get; set; }
        }

        [HttpPost("archive")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> ArchiveTickets([FromBody] ArchiveTicketsDto dto)
        {
            // Adjust dates to cover the entire selected days
            var startDate = dto.FromDate.ToUniversalTime();
            var endDate = dto.ToDate.AddDays(1).ToUniversalTime();

            var tickets = await _db.Tickets
                .Where(t => t.CallDate >= startDate && t.CallDate < endDate)
                .ToListAsync();

            if (!tickets.Any())
            {
                return BadRequest("لا توجد تذاكر في هذا النطاق الزمني لأرشفتها.");
            }

            // ==========================================
            // OPTION A: Soft Archive (HIGHLY RECOMMENDED)
            // Changes status to "مؤرشف" to protect your Inventory History
            // ==========================================
            foreach (var t in tickets)
            {
                t.Status = "مؤرشف";
            }

            // ==========================================
            // OPTION B: Hard Delete (Use at your own risk)
            // Uncomment the line below if you truly want to wipe them from the database
            // ==========================================
            // _db.Tickets.RemoveRange(tickets);

            await _db.SaveChangesAsync();
            return Ok();
        }
        private async Task EvaluateAndSavePartRequestStatus(int ticketNumber, List<TicketSparePartDto> parts)
        {
            var req = await _db.TicketPartRequests.FirstOrDefaultAsync(r => r.TicketNumber == ticketNumber);

            if (parts == null || !parts.Any())
            {
                if (req != null) _db.TicketPartRequests.Remove(req);
                await _db.SaveChangesAsync();
                return;
            }

            if (req == null)
            {
                req = new TicketPartRequest { TicketNumber = ticketNumber, UpdatedAt = DateTime.UtcNow };
                _db.TicketPartRequests.Add(req);
            }

            if (req.Status == "Issued") return;

            req.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            req.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        // ========================================================
        // THE GLOBAL RE-EVALUATION ENGINE (INDEPENDENT LOGIC)
        // ========================================================
        private async Task ReevaluateAllPendingRequestsAsync()
        {
            var pendingRequests = await _db.TicketPartRequests
                .Where(r => r.Status != "Issued")
                .ToListAsync();

            if (!pendingRequests.Any()) return;

            var pendingTicketIds = pendingRequests.Select(r => r.TicketNumber).ToList();

            var allPendingSpares = await _db.TicketSpareParts
                .Where(sp => pendingTicketIds.Contains(sp.TicketNumber) && !string.IsNullOrWhiteSpace(sp.PartName))
                .ToListAsync();

            var inventoryItems = await _db.InventoryItems.Include(i => i.Stock).ToListAsync();

            foreach (var req in pendingRequests)
            {
                var ticketSpares = allPendingSpares.Where(sp => sp.TicketNumber == req.TicketNumber).ToList();
                if (!ticketSpares.Any()) continue;

                int fullyAvail = 0;
                int outOfStock = 0;

                foreach (var p in ticketSpares)
                {
                    var dbItem = inventoryItems.FirstOrDefault(i => i.ItemName == p.PartName);

                    double physicalStock = dbItem?.Stock?.Qty ?? 0;
                    double requestedQty = p.Quantity ?? 1;

                    if (physicalStock >= requestedQty) fullyAvail++;
                    else if (physicalStock <= 0) outOfStock++;
                }

                string calcStatus = "Partial";
                if (fullyAvail == ticketSpares.Count) calcStatus = "Available";
                else if (outOfStock == ticketSpares.Count) calcStatus = "NotAvailable";

                if (req.Status != calcStatus)
                {
                    req.Status = calcStatus;
                    req.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _db.SaveChangesAsync();
        }
    }
}