namespace TicketApp.Server.Dtos
{
    public class TicketSparePartDto
    {
        public long? PartId { get; set; }
        public string PartName { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}