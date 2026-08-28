using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    [Route("api/technicians")] // Explicit route to prevent conflicts
    public class TechniciansController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TechniciansController(AppDbContext db) => _db = db;

        // Matches: GET api/technicians
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TechnicianDto>>> GetTechnicians()
        {
            return await _db.Technicians
                .OrderBy(t => t.TechnicianName)
                .Select(t => new TechnicianDto
                {
                    TechnicianID = t.TechnicianID,
                    TechnicianName = t.TechnicianName,
                    IsActive = t.IsActive
                })
                .ToListAsync();
        }

        // Matches: POST api/technicians
        [HttpPost]
        public async Task<IActionResult> CreateTechnician([FromBody] CreateTechnicianDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.TechnicianName))
                return BadRequest("اسم الفني مطلوب."); // "Technician name is required"

            var tech = new Models.Technician
            {
                TechnicianName = dto.TechnicianName,
                IsActive = dto.IsActive
            };

            _db.Technicians.Add(tech);
            await _db.SaveChangesAsync();

            return Ok();
        }
    }
}