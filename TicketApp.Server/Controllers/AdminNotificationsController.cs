using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    // THE ROUTING FIX: Changed from "api/[controller]" so it perfectly matches the WinForms app
    [Route("api/notifications")]
    [Authorize]
    public class AdminNotificationsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AdminNotificationsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<ActionResult<IEnumerable<AdminNotificationDto>>> GetNotifications([FromQuery] bool unreadOnly = false)
        {
            var query = _db.AdminNotifications.AsQueryable();

            if (unreadOnly)
                query = query.Where(x => !x.IsRead);

            var notifications = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.NotificationID)
                .Select(x => new AdminNotificationDto
                {
                    NotificationID = x.NotificationID,
                    CreatedAt = x.CreatedAt,
                    Type = x.Type,
                    TicketNumber = x.TicketNumber,
                    Message = x.Message,
                    FromRole = x.FromRole,
                    IsRead = x.IsRead
                })
                .ToListAsync();

            return Ok(notifications);
        }

        [HttpPost("{notificationId:int}/read")]
        public async Task<ActionResult> MarkAsRead(int notificationId)
        {
            var notification = await _db.AdminNotifications.FirstOrDefaultAsync(x => x.NotificationID == notificationId);
            if (notification == null)
                return NotFound();

            notification.IsRead = true;
            await _db.SaveChangesAsync();

            return NoContent();
        }

        // =========================================================
        // THE MISSING WORKSHOP & INVENTORY ENDPOINTS
        // =========================================================

        [HttpGet("workshop")]
        public async Task<ActionResult<IEnumerable<AdminNotificationDto>>> GetWorkshopNotifications()
        {
            var notifications = await _db.AdminNotifications
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new AdminNotificationDto
                {
                    NotificationID = x.NotificationID,
                    CreatedAt = x.CreatedAt,
                    Type = x.Type,
                    TicketNumber = x.TicketNumber,
                    Message = x.Message,
                    FromRole = x.FromRole,
                    IsRead = x.IsRead
                })
                .ToListAsync();

            return Ok(notifications);
        }

        [HttpGet("workshop/unread")]
        public async Task<ActionResult<IEnumerable<AdminNotificationDto>>> GetUnreadWorkshopNotifications()
        {
            var notifications = await _db.AdminNotifications
                .Where(x => !x.IsRead)
                .Select(x => new AdminNotificationDto { NotificationID = x.NotificationID }) // Minimal mapping for count
                .ToListAsync();

            return Ok(notifications);
        }

        [HttpGet("inventory/unread")]
        public async Task<ActionResult<IEnumerable<AdminNotificationDto>>> GetUnreadInventoryNotifications()
        {
            // Failsafe endpoint to prevent your _notifBadgeTimer from crashing!
            var notifications = await _db.AdminNotifications
                .Where(x => !x.IsRead && x.Type == "Inventory")
                .Select(x => new AdminNotificationDto { NotificationID = x.NotificationID })
                .ToListAsync();

            return Ok(notifications);
        }
    }
}