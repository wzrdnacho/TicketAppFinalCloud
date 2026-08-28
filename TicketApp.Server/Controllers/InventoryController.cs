using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public class InventoryController : ControllerBase
    {
        private readonly AppDbContext _db;

        public InventoryController(AppDbContext db)
        {
            _db = db;
        }

        // ==========================================
        // 1. INVENTORY ITEMS (CRUD)
        // ==========================================

        [HttpGet("items")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetItems()
        {
            var items = await _db.InventoryItems
                .GroupJoin(
                    _db.InventoryStock,
                    item => item.ItemID,
                    stock => stock.ItemID,
                    (item, stocks) => new InventoryItemDto
                    {
                        ItemID = item.ItemID,
                        ItemName = item.ItemName,
                        Unit = item.Unit,
                        MinLevel = item.MinLevel,
                        IsActive = item.IsActive,
                        Qty = stocks.Select(x => x.Qty).FirstOrDefault()
                    })
                .OrderBy(x => x.ItemName)
                .ToListAsync();

            return Ok(items);
        }

        [HttpPost("items")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<ActionResult> AddItem([FromBody] CreateInventoryItemDto dto)
        {
            var item = new InventoryItem
            {
                ItemName = dto.ItemName,
                Unit = dto.Unit,
                MinLevel = dto.MinLevel,
                IsActive = true
            };
            _db.InventoryItems.Add(item);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("items/{id}")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<ActionResult> UpdateItem(int id, [FromBody] UpdateInventoryItemDto dto)
        {
            var item = await _db.InventoryItems.FindAsync(id);
            if (item == null) return NotFound("Item not found.");

            item.ItemName = dto.ItemName;
            item.Unit = dto.Unit;
            item.MinLevel = dto.MinLevel;
            item.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("items/delete/{id}")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<ActionResult> DeleteItem(int id)
        {
            var item = await _db.InventoryItems.FindAsync(id);
            if (item == null) return NotFound("Item not found.");

            _db.InventoryItems.Remove(item);
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ==========================================
        // 2. STOCK ADJUSTMENTS & ITEM HISTORY
        // ==========================================

        [HttpGet("movements/{itemId:int}")]
        public async Task<ActionResult> GetItemMovements(int itemId, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var query = _db.InventoryMovements.Where(m => m.ItemID == itemId).AsQueryable();

            if (from.HasValue) query = query.Where(m => m.CreatedAt >= from.Value.ToUniversalTime());
            if (to.HasValue) query = query.Where(m => m.CreatedAt <= to.Value.ToUniversalTime());

            var movements = await query
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new
                {
                    CreatedAt = m.CreatedAt,
                    Type = m.Type,
                    Qty = m.Qty,
                    Note = m.Note ?? string.Empty
                }).ToListAsync();

            return Ok(movements);
        }

        [HttpPost("stock/{itemId:int}")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<ActionResult> AdjustStock(int itemId, [FromBody] AdjustInventoryStockDto dto)
        {
            var stock = await _db.InventoryStock.FirstOrDefaultAsync(s => s.ItemID == itemId);
            if (stock == null)
            {
                stock = new InventoryStock { ItemID = itemId, Qty = 0 };
                _db.InventoryStock.Add(stock);
            }

            if (dto.Type == "IN") stock.Qty += dto.Qty;
            else if (dto.Type == "OUT") stock.Qty -= dto.Qty;

            _db.InventoryMovements.Add(new InventoryMovement
            {
                ItemID = itemId,
                Type = dto.Type,
                Qty = dto.Qty,
                Note = dto.Note,
                RefTicketNumber = dto.RefTicketNumber,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            // Trigger Global Re-evaluation because physical stock changed!
            await ReevaluateAllPendingRequestsAsync();

            return Ok();
        }

        // ==========================================
        // 3. WAREHOUSE & TICKETS LOGIC
        // ==========================================

        [HttpGet("movements/log")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult> GetWarehouseMovementLog()
        {
            var logs = await _db.InventoryMovements
                .Include(m => m.Item)
                .OrderByDescending(m => m.CreatedAt)
                .Take(200)
                .Select(m => new
                {
                    CreatedAt = m.CreatedAt,
                    ItemName = m.Item.ItemName,
                    Type = m.Type,
                    Qty = m.Qty,
                    Note = m.Note ?? "",
                    CustomerName = "—"
                })
                .ToListAsync();

            return Ok(logs);
        }

        [HttpGet("movements/all")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult> GetAllMovements(
    [FromQuery] DateTime? from,
    [FromQuery] DateTime? to,
    [FromQuery] long? customerId,
    [FromQuery] string? search)
        {
            var query = _db.InventoryMovements
                .Include(m => m.Item)
                .AsQueryable();

            // 1. Apply Date Filters
            if (from.HasValue)
                query = query.Where(m => m.CreatedAt >= from.Value.ToUniversalTime());
            if (to.HasValue)
                query = query.Where(m => m.CreatedAt <= to.Value.ToUniversalTime());

            // 2. Map to Tickets & Customers to get the Customer Name
            var movementsQuery = from m in query
                                 join t in _db.Tickets on m.RefTicketNumber equals t.TicketNumber into tGroup
                                 from t in tGroup.DefaultIfEmpty()
                                 join c in _db.Customers on t.CustomerID equals c.CustomerID into cGroup
                                 from c in cGroup.DefaultIfEmpty()
                                 select new
                                 {
                                     Movement = m,
                                     CustomerName = c != null ? c.CustomerName : "—",
                                     CustomerId = c != null ? (long?)c.CustomerID : null
                                 };

            // 3. Apply Customer Filter
            if (customerId.HasValue)
            {
                movementsQuery = movementsQuery.Where(x => x.CustomerId == customerId.Value);
            }

            // 4. Apply Text Search (Searches Item Name, Customer Name, and Notes)
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower();
                movementsQuery = movementsQuery.Where(x =>
                    (x.Movement.Item != null && x.Movement.Item.ItemName.ToLower().Contains(s)) ||
                    (x.Movement.Note != null && x.Movement.Note.ToLower().Contains(s)) ||
                    (x.CustomerName.ToLower().Contains(s))
                );
            }

            // 5. Execute and shape the data perfectly for the WinForms DataGridView
            var results = await movementsQuery
                .OrderByDescending(x => x.Movement.CreatedAt)
                .Take(1000) // Limits to 1000 to prevent crashing on massive databases
                .Select(x => new
                {
                    CreatedAt = x.Movement.CreatedAt,
                    CustomerName = x.CustomerName,
                    ItemName = x.Movement.Item != null ? x.Movement.Item.ItemName : "صنف محذوف",
                    Type = x.Movement.Type,
                    Qty = x.Movement.Qty,
                    Note = x.Movement.Note ?? string.Empty
                })
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("requests")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult> GetTicketPartRequests()
        {
            var requests = await _db.TicketPartRequests.ToListAsync();
            var ticketNumbers = requests.Select(r => r.TicketNumber).Distinct().ToList();

            var tickets = await _db.Tickets
                .Include(t => t.Customer)
                .Include(t => t.Branch)
                .Where(t => ticketNumbers.Contains(t.TicketNumber))
                .ToDictionaryAsync(t => t.TicketNumber);

            // FIX: Count how many parts have been officially issued (OUT movements) for each ticket
            var movementCounts = await _db.InventoryMovements
                .Where(m => m.RefTicketNumber != null && ticketNumbers.Contains(m.RefTicketNumber.Value) && m.Type == "OUT")
                .GroupBy(m => m.RefTicketNumber.Value)
                .Select(g => new { TicketNumber = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.TicketNumber, g => g.Count);

            var response = requests.Select(r =>
            {
                tickets.TryGetValue(r.TicketNumber, out var t);
                movementCounts.TryGetValue(r.TicketNumber, out var count); // defaults to 0 if none

                return new
                {
                    TicketNumber = r.TicketNumber,
                    CustomerName = t?.Customer?.CustomerName ?? "غير معروف",
                    BranchName = t?.Branch?.BranchName ?? "غير معروف",
                    RequestedText = r.RequestedText ?? "",
                    Status = r.Status,
                    InventoryNote = r.InventoryNote ?? "",
                    UpdatedAt = r.UpdatedAt,
                    HistoryCount = count // Maps to the new DTO property!
                };
            })
            .OrderByDescending(x => x.UpdatedAt)
            .ToList();

            return Ok(response);
        }

        [HttpPost("requests/{ticketNumber}/issue")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<IActionResult> IssueParts(int ticketNumber, [FromBody] IssueTicketPartRequestDto dto)
        {
            var req = await _db.TicketPartRequests.FirstOrDefaultAsync(r => r.TicketNumber == ticketNumber);
            if (req != null)
            {
                req.Status = "Issued";
                req.InventoryNote = dto.Note;
                req.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                // Parts issued, available stock changed, update everything else!
                await ReevaluateAllPendingRequestsAsync();
                return Ok();
            }
            return NotFound("Request not found.");
        }

        [HttpGet("purchase-plan")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult<List<PurchasePlanDto>>> GetPurchasePlan()
        {
            // 1. Get all physical items on the shelf
            var items = await _db.InventoryItems.Include(i => i.Stock).Where(i => i.IsActive).ToListAsync();

            // 2. Find all tickets that have NOT been fully issued yet
            var pendingTicketIds = await _db.TicketPartRequests
                .Where(r => r.Status != "Issued")
                .Select(r => r.TicketNumber)
                .ToListAsync();

            // 3. Grab every individual spare part requested inside those pending tickets
            var pendingParts = await _db.TicketSpareParts
                .Where(sp => pendingTicketIds.Contains(sp.TicketNumber) && !string.IsNullOrWhiteSpace(sp.PartName))
                .ToListAsync();

            // 4. Sum up the total demand for each part
            var demandDict = pendingParts
                .GroupBy(p => p.PartName)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity ?? 1));

            // 5. Build a string of Ticket Numbers that are waiting for each part (e.g., "30, 31, 32")
            var ticketsDict = pendingParts
                .GroupBy(p => p.PartName)
                .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.TicketNumber).Distinct()));

            // 6. Do the math
            var plan = items.Select(item => {
                double requested = demandDict.ContainsKey(item.ItemName) ? demandDict[item.ItemName] : 0;
                double stock = item.Stock?.Qty ?? 0;
                double shortage = Math.Max(0, requested - stock);

                return new PurchasePlanDto
                {
                    ItemID = item.ItemID,
                    ItemName = item.ItemName,
                    Stock = stock,
                    Requested = requested,
                    Shortage = shortage,
                    ExtraAvailable = Math.Max(0, stock - requested),
                    Recommendation = shortage > 0 ? "مطلوب شراء" : "المخزون يكفي",
                    Tickets = ticketsDict.ContainsKey(item.ItemName) ? ticketsDict[item.ItemName] : ""
                };
            }).ToList();

            // 7. BONUS: Catch manual parts that were typed in but don't exist in the warehouse system!
            var nonInventoryParts = demandDict.Keys.Where(k => !items.Any(i => i.ItemName == k)).ToList();
            foreach (var missing in nonInventoryParts)
            {
                double requested = demandDict[missing];
                plan.Add(new PurchasePlanDto
                {
                    ItemID = 0,
                    ItemName = missing,
                    Stock = 0,
                    Requested = requested,
                    Shortage = requested,
                    ExtraAvailable = 0,
                    Recommendation = "غير موجود بالمخزن",
                    Tickets = ticketsDict.ContainsKey(missing) ? ticketsDict[missing] : ""
                });
            }

            // Sort by items we desperately need first, then alphabetically
            return Ok(plan.OrderByDescending(p => p.Shortage).ThenBy(p => p.ItemName).ToList());
        }

        [HttpGet("requests/detailed")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult<List<InventoryRequestDto>>> GetDetailedRequests()
        {
            var requests = await _db.TicketPartRequests.ToListAsync();

            var ticketNumbers = requests.Select(r => r.TicketNumber).Distinct().ToList();
            var tickets = await _db.Tickets
                .Include(t => t.Customer)
                .Include(t => t.Branch)
                .Where(t => ticketNumbers.Contains(t.TicketNumber))
                .ToDictionaryAsync(t => t.TicketNumber);

            var result = new List<InventoryRequestDto>();

            foreach (var r in requests)
            {
                string cName = "غير معروف";
                string bName = "غير معروف";

                if (tickets.TryGetValue(r.TicketNumber, out var t))
                {
                    cName = t.Customer?.CustomerName ?? "غير معروف";
                    bName = t.Branch?.BranchName ?? "غير معروف";
                }

                var parts = await _db.TicketSpareParts
                    .Where(p => p.TicketNumber == r.TicketNumber && !string.IsNullOrWhiteSpace(p.PartName))
                    .ToListAsync();

                var partDtos = new List<RequestedPartDto>();
                foreach (var p in parts)
                {
                    var invItem = await _db.InventoryItems.Include(i => i.Stock).FirstOrDefaultAsync(i => i.ItemName == p.PartName);
                    int physicalStock = (int)(invItem?.Stock?.Qty ?? 0);

                    partDtos.Add(new RequestedPartDto
                    {
                        ItemId = invItem?.ItemID ?? 0,
                        PartName = p.PartName,
                        RequestedQty = p.Quantity ?? 1,
                        CurrentStock = physicalStock
                    });
                }

                result.Add(new InventoryRequestDto
                {
                    TicketNumber = r.TicketNumber,
                    CustomerName = cName,
                    BranchName = bName,
                    StatusDb = r.Status ?? "Requested",
                    StatusUi = r.Status,
                    RequestComment = r.RequestComment ?? string.Empty,
                    UpdatedAt = r.UpdatedAt,
                    Parts = partDtos
                });
            }

            return Ok(result);
        }

        [HttpPost("requests/{ticketNumber}/issue-parts")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<IActionResult> IssueMultipleParts(int ticketNumber, [FromBody] IssuePartsPayloadDto dto)
        {
            var request = await _db.TicketPartRequests.FirstOrDefaultAsync(r => r.TicketNumber == ticketNumber);
            if (request == null) return NotFound("Request not found.");

            var ticketParts = await _db.TicketSpareParts.Where(t => t.TicketNumber == ticketNumber).ToListAsync();

            foreach (var issued in dto.IssuedParts)
            {
                var partToDeduct = ticketParts.FirstOrDefault(p => p.PartName == issued.PartName);
                if (partToDeduct != null)
                {
                    partToDeduct.Quantity -= issued.Qty;
                    if (partToDeduct.Quantity <= 0)
                        _db.TicketSpareParts.Remove(partToDeduct);
                }

                var stock = await _db.InventoryStock.FirstOrDefaultAsync(s => s.ItemID == issued.ItemId);
                if (stock != null) stock.Qty -= issued.Qty;

                _db.InventoryMovements.Add(new InventoryMovement
                {
                    ItemID = (int)issued.ItemId,
                    Type = "OUT",
                    Qty = issued.Qty,
                    RefTicketNumber = ticketNumber,
                    Note = $"صرف للتذكرة {ticketNumber} | إلى: {dto.Recipient} | {dto.Note}",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            // If no parts left for this ticket, it is completely Issued
            var remainingParts = await _db.TicketSpareParts.Where(t => t.TicketNumber == ticketNumber).ToListAsync();
            if (!remainingParts.Any())
            {
                request.Status = "Issued";
                request.RequestedText = "";
                request.RequestedQty = 0;
                request.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            // Fire Global Engine: Re-evaluates ALL tickets, including this one if it has remaining parts
            await ReevaluateAllPendingRequestsAsync();

            return Ok();
        }

        public class UpdateRequestStatusDto
        {
            public string Status { get; set; } = string.Empty;
        }

        [HttpPost("requests/{ticketNumber}/update-status")]
        [Authorize(Roles = "Admin,Inventory")]
        public async Task<IActionResult> UpdateRequestStatus(int ticketNumber, [FromBody] UpdateRequestStatusDto dto)
        {
            var request = await _db.TicketPartRequests.FirstOrDefaultAsync(r => r.TicketNumber == ticketNumber);
            if (request == null) return NotFound("Request not found.");

            request.Status = dto.Status;
            request.UpdatedAt = DateTime.UtcNow;

            _db.AdminNotifications.Add(new AdminNotification
            {
                CreatedAt = DateTime.UtcNow,
                Type = "InventoryStatusUpdate",
                TicketNumber = ticketNumber,
                Message = $"قام المخزن بتحديث حالة التذكرة {ticketNumber} يدوياً إلى حالة جديدة.",
                FromRole = "Inventory",
                IsRead = false
            });

            await _db.SaveChangesAsync();
            return Ok();
        }


        [HttpGet("movements/ticket/{ticketNumber}")]
        [Authorize(Roles = "Admin,Inventory,Supervisor")]
        public async Task<ActionResult> GetTicketIssuanceLog(int ticketNumber)
        {
            var logs = await _db.InventoryMovements
                .Include(m => m.Item)
                .Where(m => m.RefTicketNumber == ticketNumber && m.Type == "OUT")
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new
                {
                    CreatedAt = m.CreatedAt,
                    ItemName = m.Item.ItemName,
                    Qty = m.Qty,
                    Note = m.Note ?? ""
                })
                .ToListAsync();

            return Ok(logs);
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

                    // Simple, independent check: Is the raw physical stock enough for THIS specific ticket?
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