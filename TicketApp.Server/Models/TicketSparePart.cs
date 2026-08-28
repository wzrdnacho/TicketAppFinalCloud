using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketApp.Server.Models
{
    public class TicketSparePart
    {
        [Key]
        public int Id { get; set; }

        public int TicketNumber { get; set; }

        [ForeignKey("TicketNumber")]
        public Ticket? Ticket { get; set; }

        public string PartName { get; set; } = string.Empty;
        public int? Quantity { get; set; }
        public long? PartId { get; set; }
    }
}