using System;
using System.Collections.Generic;

namespace TicketApp.Server.Dtos
{
    public class LoginRequestDto { public string Username { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; }
    public class LoginResponseDto { public long UserID { get; set; } public string Username { get; set; } = string.Empty; public string Role { get; set; } = string.Empty; public string? Token { get; set; } }

    public class ApprovalDecisionDto { public string Status { get; set; } = string.Empty; public string Note { get; set; } = string.Empty; }

    public class RequestedPartSelectionDto { public string PartName { get; set; } = string.Empty; public int Qty { get; set; } public int Stock { get; set; } public long ItemId { get; set; } }
    public class IssueRequestDto { public string Recipient { get; set; } = string.Empty; public string Note { get; set; } = string.Empty; public List<RequestedPartSelectionDto> Parts { get; set; } = new(); }

    public class TicketPartRequestDto
    {
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string RequestedText { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public long ItemID { get; set; }
        public string? InventoryNote { get; set; }
        public int RequestedQty { get; set; }
    }

    public class InventoryItemDto { public long ItemID { get; set; } public string ItemName { get; set; } = string.Empty; public bool IsActive { get; set; } public double Qty { get; set; } }

    public class CreateTicketPartRequestDto { public int TicketNumber { get; set; } public int? ItemID { get; set; } public int RequestedQty { get; set; } public string RequestedText { get; set; } = string.Empty; public string InventoryNote { get; set; } = string.Empty; }

    public class CreateTicketDto
    {
        public DateTime CallDate { get; set; }
        public int CustomerID { get; set; }
        public int BranchID { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string FixDescription { get; set; } = string.Empty;
        public string Remarks { get; set; } = string.Empty;
        public string SpareParts { get; set; } = string.Empty;
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool SendToWorkshop { get; set; }
        public bool SendToMaintenance { get; set; }
        public bool NeedsReview { get; set; }
    }

    public class TechnicianDto { public long TechnicianID { get; set; } public string TechnicianName { get; set; } = string.Empty; public bool IsActive { get; set; } }
    public class CustomerDto { public long CustomerID { get; set; } public string CustomerName { get; set; } = string.Empty; }
    public class BranchDto { public long BranchID { get; set; } public string BranchName { get; set; } = string.Empty; }

    public class TicketListItemDto { public long TicketNumber { get; set; } public DateTime CallDate { get; set; } public string Issue { get; set; } = string.Empty; public string? Status { get; set; } public long CustomerID { get; set; } public long BranchID { get; set; } public string Issuer { get; set; } = string.Empty; public string Equipment { get; set; } = string.Empty; public string FixDescription { get; set; } = string.Empty; public string Remarks { get; set; } = string.Empty; public string SpareParts { get; set; } = string.Empty; public DateTime? StartTime { get; set; } public DateTime? EndTime { get; set; } public bool SendToWorkshop { get; set; } public bool NeedsReview { get; set; } public string? ApprovalState { get; set; } }

    public class SupervisorApprovalQueueItemDto { public long TicketNumber { get; set; } public string CustomerName { get; set; } = string.Empty; public string BranchName { get; set; } = string.Empty; public string Issue { get; set; } = string.Empty; public string Equipment { get; set; } = string.Empty; public string SpareParts { get; set; } = string.Empty; public string TechApprovalStatus { get; set; } = string.Empty; public string FinApprovalStatus { get; set; } = string.Empty; public string ApprovalState { get; set; } = string.Empty; public DateTime CallDate { get; set; } public string? TechApprovalNote { get; set; } public string? FinApprovalNote { get; set; } }

    // Admin notification DTOs used by multiple forms
    public class AdminNotificationDto
    {
        // Keep both NotificationID and Id for compatibility
        public long NotificationID { get; set; }
        public long Id { get { return NotificationID; } set { NotificationID = value; } }

        // TicketNumber may be null in some responses
        public long? TicketNumber { get; set; }
        public string Message { get; set; } = string.Empty;
        public string FromRole { get; set; } = string.Empty;
        public string ToRole { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? IssueTo { get; set; }
    }

    public class GroupedNotificationDto
    {
        public long LatestID { get; set; }
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string StatusDb { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int HistoryCount { get; set; }
        public int UnreadCount { get; set; }
        public string RecentMessages { get; set; } = string.Empty;
    }
}
