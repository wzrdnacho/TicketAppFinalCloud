using System;
using System.ComponentModel.DataAnnotations;

namespace TicketApp.Server.Models
{
    public class TicketImage
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();
        public int TicketNumber { get; set; }
        public string FileName { get; set; } = string.Empty;
        public byte[] ImageData { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}