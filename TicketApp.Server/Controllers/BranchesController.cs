using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    [Route("api/branches")]
    public class BranchesController : ControllerBase
    {
        private readonly AppDbContext _db;

        public BranchesController(AppDbContext db) => _db = db;

        // Matches: GET api/branches/links
        [HttpGet("links")]
        public async Task<ActionResult<IEnumerable<BranchLinkDto>>> GetBranchLinks()
        {
            return await _db.CustomerBranches
                .Include(x => x.Branch)
                .Include(x => x.Customer)
                .Select(x => new BranchLinkDto
                {
                    BranchID = x.BranchID,
                    CustomerID = x.CustomerID,
                    CustomerName = x.Customer!.CustomerName,
                    BranchName = x.Branch!.BranchName
                }).ToListAsync();
        }

        // Matches: POST api/branches
        [HttpPost]
        public async Task<IActionResult> CreateBranch([FromBody] CreateBranchDto dto)
        {
            var branch = new Models.Branch { BranchName = dto.BranchName };
            _db.Branches.Add(branch);
            await _db.SaveChangesAsync();

            var link = new Models.CustomerBranch { BranchID = branch.BranchID, CustomerID = (int)dto.CustomerId };
            _db.CustomerBranches.Add(link);
            await _db.SaveChangesAsync();

            return Ok();
        }


        // Add this to BranchesController.cs
        [HttpGet] // This handles: GET api/branches?customerId=...
        public async Task<ActionResult<IEnumerable<BranchDto>>> GetBranches([FromQuery] long? customerId)
        {
            if (customerId.HasValue)
            {
                // Fetch only branches linked to the specific customer
                return await _db.CustomerBranches
                    .Where(x => x.CustomerID == customerId.Value)
                    .Select(x => new BranchDto
                    {
                        BranchID = (int)x.BranchID,
                        BranchName = x.Branch!.BranchName
                    })
                    .ToListAsync();
            }

            // Fallback: return all branches if no ID provided
            return await _db.Branches
                .Select(x => new BranchDto { BranchID = (int)x.BranchID, BranchName = x.BranchName })
                .ToListAsync();
        }

        // Matches: DELETE api/branches/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBranch(long id)
        {
            var branch = await _db.Branches.FindAsync(id);
            if (branch == null) return NotFound();
            _db.Branches.Remove(branch);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}