public class InventoryRequestDto
{
    public long TicketNumber { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string StatusDb { get; set; } = string.Empty;
    public string StatusUi { get; set; } = string.Empty;
    public string RequestComment { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public List<RequestedPartDto> Parts { get; set; } = new();
}

public class RequestedPartDto
{
    public long ItemId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int RequestedQty { get; set; }
    public int CurrentStock { get; set; }
}

public class IssuePartsPayloadDto
{
    public string Recipient { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public List<IssuedPartItemDto> IssuedParts { get; set; } = new();
}

public class IssuedPartItemDto
{
    public long ItemId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int Qty { get; set; }
}