using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOS;
using Rentcar.Models;

namespace Rentcar.Controllers.Admin;

[ApiController]
[Route("api/admin/rentals")]
public class RentalsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    
    public RentalsController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<RentalListItemDto>>> GetRentals([FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] int? branchId = null,
        [FromQuery] int? carId = null,
        [FromQuery] string? userEmail = null,
        [FromQuery] string? status = null,                 
        [FromQuery] DateTime? startFrom = null,            
        [FromQuery] DateTime? endTo = null,                
        [FromQuery] string? sort = "startDate_desc",    
        CancellationToken ct = default)
    {
        if(page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Invalid page or page size");
        }

        bool? isActive = status is null
            ? (bool?)null
            : status.Equals("active", StringComparison.OrdinalIgnoreCase) ? true
                : status.Equals("deactive", StringComparison.OrdinalIgnoreCase) ? false
                    : null;

        var q = _db.Rentals
            .AsNoTracking()
            .Include(r => r.Car)
                .ThenInclude(c => c.VehicleModel)
                .ThenInclude(vm => vm.Brand)
            .Include(r => r.Car.Branch)
            .Include(r => r.User)
            .Where(r => branchId == null || r.Car.BranchId == branchId)
            .Where(r => carId == null || r.CarId == carId)
            .Where(r => userEmail == null || r.User.Email.ToLower().Contains(userEmail.ToLower()))
            .Where(r => isActive == null || r.IsActive == isActive)
            .Where(r => startFrom == null || r.StartDateUtc >= startFrom)
            .Where(r => endTo == null || r.EndDateUtc <= endTo);

        var total = await q.CountAsync(ct);
        
        q = (sort ?? "").ToLower() switch
        {
            "startdate_asc" => q.OrderBy(r => r.StartDateUtc),
            "startdate_desc" => q.OrderByDescending(r => r.StartDateUtc),
            "enddate_asc" => q.OrderBy(r => r.EndDateUtc),
            "enddate_desc" => q.OrderByDescending(r => r.EndDateUtc),
            "price_asc" => q.OrderBy(r => r.Price),
            "price_desc" => q.OrderByDescending(r => r.Price),
            "created_asc" => q.OrderBy(r => r.CreatedAtUtc),
            "created_desc" => q.OrderByDescending(r => r.CreatedAtUtc),
            "customer_asc" => q.OrderBy(r => r.User.FirstName).ThenBy(r => r.User.LastName),
            "customer_desc" => q.OrderByDescending(r => r.User.FirstName).ThenByDescending(r => r.User.LastName),
            _ => q.OrderByDescending(r => r.StartDateUtc)
        };

        var rentals = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var result = _mapper.Map<List<RentalListItemDto>>(rentals);

        return Ok(new { items = result, total });
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RentalListItemDto>> GetRental(int id, CancellationToken ct = default)
    {
        var rental = await _db.Rentals
            .AsNoTracking()
            .Include(r => r.Car)
                .ThenInclude(c => c.VehicleModel)
                .ThenInclude(vm => vm.Brand)
            .Include(r => r.Car.Branch)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (rental == null)
        {
            return NotFound();
        }

        var result = _mapper.Map<RentalListItemDto>(rental);
        return Ok(result);
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRentalStatus(int id, [FromBody] UpdateRentalStatusDto request, CancellationToken ct = default)
    {
        var rental = await _db.Rentals
            .Include(r => r.Car)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rental == null) return NotFound();

        rental.IsActive = request.IsActive;
        rental.UpdatedAtUtc = DateTime.UtcNow;

        // Kiralama aktifse araba Rented, değilse Available
        rental.Car.Status = request.IsActive ? CarStatus.Rented : CarStatus.Available;
        rental.Car.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

// DTO for status update
public class UpdateRentalStatusDto
{
    public bool IsActive { get; set; }
}