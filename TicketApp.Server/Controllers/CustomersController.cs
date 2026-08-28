using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Data;
using TicketApp.Server.Dtos;

namespace TicketApp.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly AppDbContext _db;

        public CustomersController(AppDbContext db)
        {
            _db = db;
        }


        [HttpPost]
        public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerDto dto)
        {
            try
            {
                var customer = new Models.Customer { CustomerName = dto.CustomerName };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync();
                return Ok(customer);
            }
            catch (DbUpdateException) // This catches unique constraint violations
            {
                return BadRequest("هذا الاسم موجود مسبقاً في النظام.");
            }
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CustomerDto>>> GetCustomers()
        {
            var customers = await _db.Customers
                .OrderBy(x => x.CustomerName)
                .Select(x => new CustomerDto
                {
                    CustomerID = x.CustomerID,
                    CustomerName = x.CustomerName
                })
                .ToListAsync();

            return Ok(customers);
        }

        [HttpGet("lookup")]
        public async Task<ActionResult<IEnumerable<LookupItemDto>>> GetCustomerLookup()
        {
            var customers = await _db.Customers
                .OrderBy(c => c.CustomerName)
                .Select(c => new LookupItemDto
                {
                    Id = c.CustomerID,
                    Name = c.CustomerName
                })
                .ToListAsync();

            return Ok(customers);
        }
    }
}