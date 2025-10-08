using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOS;
using Rentcar.Models;

namespace Rentcar.Controllers.Public;

[ApiController]
[Route("api/[controller]")]
public class RentController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    public RentController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }
    [HttpGet("my-rentals")]
    public async Task<ActionResult<IEnumerable<UserRentalDto>>> GetMyRentals(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        CancellationToken ct = default)

    {
        var UserId = GetCurrentUserId();
        if (UserId is null) return Unauthorized();
        if (page <= 0 || pageSize <= 0 || pageSize > 100) pageSize = 10;
        bool? isActive = status switch
        {
            "active" => true,
            "deactive" => false,
            _ => null
        };
        var query = _db.Rentals
            .AsNoTracking()
            .Include(r => r.Car)
            .ThenInclude(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(r => r.Car.Branch)
            .Where(r => r.UserId == UserId)
            .Where(r => isActive == null || r.IsActive == isActive);
        var total = await query.CountAsync(ct);
        
        var rentals = await query
            .OrderByDescending(r=> r.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var result = _mapper.Map<List<UserRentalDto>>(rentals);
        return Ok(new { items = result, total });

    }

    [HttpPost]
    public async Task<ActionResult<UserRentalDto>> CreateRental(RentalCreateDto createDto,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if(userId is null) return Unauthorized();
        
        if (createDto.StartDateUtc>=createDto.EndDateUtc) return BadRequest("Start date must be before end date");
        if (createDto.StartDateUtc < DateTime.UtcNow) return BadRequest("Start date must be in the future");
        var car = await _db.Cars
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == createDto.CarId && c.Status == CarStatus.Available, ct);

        if (car == null)
        {
            return BadRequest("Car not found or not available");
        }
        
        var hasConflict = await _db.Rentals
            .AnyAsync(r => r.CarId == createDto.CarId && 
                           r.IsActive && 
                           r.StartDateUtc < createDto.EndDateUtc && 
                           r.EndDateUtc > createDto.StartDateUtc, ct);

        if (hasConflict)
        {
            return BadRequest("Car is already rented for the selected dates");
        }
        
        var days = (createDto.EndDateUtc.Date - createDto.StartDateUtc.Date).Days;
        if (days <= 0) days = 1;
        var TotalPrice = days * car.Price;
        var rental = new Rental
        {
            CarId = createDto.CarId,
            UserId = userId.Value,
            StartDateUtc = createDto.StartDateUtc,
            EndDateUtc = createDto.EndDateUtc,
            Price = TotalPrice,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        _db.Rentals.Add(rental);
        car.Status=CarStatus.Rented;
        car.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        var createdRental = await _db.Rentals
            .AsNoTracking()
            .Include(r => r.Car)
            .ThenInclude(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(r => r.Car.Branch)
            .FirstOrDefaultAsync(r => r.Id == rental.Id, ct);
        var result = _mapper.Map<UserRentalDto>(createdRental);
        return CreatedAtAction(nameof(GetRental), new { id = rental.Id }, result);
        }
        
    [HttpGet("{id:int}")] 
    public async Task<ActionResult<UserRentalDto>> GetRental(int id, CancellationToken ct = default)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized();
            var rental = await _db.Rentals
                .AsNoTracking()
                .Include(r => r.Car)
                .ThenInclude(c => c.VehicleModel)
                .ThenInclude(vm => vm.Brand)
                .Include(r => r.Car.Branch)
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);

            if (rental == null)
            {
                return NotFound();
            }

            var result = _mapper.Map<UserRentalDto>(rental);
            return Ok(result);
        }


    

    [HttpPost("{id}/Cancel")]
    public async Task<ActionResult> CancelRental(int id, CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();
        var rental = await _db.Rentals
            .Include(r=>r.Car)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);
        if (rental == null)
        {
            return NotFound();
        }
        if(!rental.IsActive)
        {
            return BadRequest("Rental is already canceled");
        }
        if (rental.StartDateUtc <= DateTime.UtcNow)
        {
            return BadRequest("Cannot cancel rental that has already started");
        }
        rental.IsActive = false;
        rental.UpdatedAtUtc = DateTime.UtcNow;
        rental.Car.Status = CarStatus.Available;
        rental.Car.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok((new { message = "Rental canceled successfully" }));
    }
    private int? GetCurrentUserId()
    {
        var UserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (UserIdClaim != null && int.TryParse(UserIdClaim.Value, out int userId))
        {
            return userId;
        }

        return null;
    }
}