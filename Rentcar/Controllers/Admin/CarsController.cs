using Microsoft.AspNetCore.Mvc;
using Rentcar.Data;
using Rentcar.Mappers;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Rentcar.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Rentcar.DTOS;

namespace Rentcar.Controllers.Admin;


[ApiController]
[Route("api/admin/cars")]
public class CarsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    public CarsController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }
    
    [HttpGet("{carId:int}/rentals")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<RentalListItemDto>>> GetCarRentals(int carId,
        [FromQuery] bool onlyActive,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0 || pageSize > 100) pageSize = 20;
        var q = _db.Rentals
            .AsNoTracking()
            .Where(r => r.CarId == carId)
            .Include(r=>r.Car).ThenInclude(c=>c.VehicleModel).ThenInclude(vm=>vm.Brand)
            .Include(r=>r.User)
            .OrderByDescending(r=>r.StartDateUtc)
            .AsQueryable();
        if(onlyActive== true)
            q = q.Where(r=>r.IsActive);
        if (from is not null) q = q.Where(r => r.StartDateUtc >= from);
        if (to is not null) q = q.Where(r => r.EndDateUtc <= to);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<RentalListItemDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        return Ok(items);
    }

    // GET: api/admin/cars
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<CarListItemDto>>> GetCars(
        [FromQuery] string? search,
        [FromQuery] CarStatus? status,
        [FromQuery] int? brandId,
        [FromQuery] int? modelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0 || pageSize > 100) pageSize = 20;

        var query = _db.Cars
            .AsNoTracking()
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim().ToLower();
            query = query.Where(c => 
                c.Plate.ToLower().Contains(search) ||
                c.VehicleModel.Name.ToLower().Contains(search) ||
                c.VehicleModel.Brand.Name.ToLower().Contains(search));
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(c => c.VehicleModel.BrandId == brandId.Value);
        }

        if (modelId.HasValue)
        {
            query = query.Where(c => c.VehicleModelId == modelId.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var cars = await query
            .OrderBy(c => c.VehicleModel.Brand.Name)
            .ThenBy(c => c.VehicleModel.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<CarListItemDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        Response.Headers.Add("X-Total-Count", totalCount.ToString());

        return Ok(cars);
    }

    // GET: api/admin/cars/{id}
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CarDetailDto>> GetCarById(int id, CancellationToken ct = default)
    {
        var car = await _db.Cars
            .AsNoTracking()
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (car == null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<CarDetailDto>(car));
    }

    // POST: api/admin/cars
    [HttpPost]
    [Authorize(Roles = "Admin")]   
    public async Task<ActionResult<CarDetailDto>> CreateCar(
        [FromBody] CarCreateDto carDto,
        CancellationToken ct = default)
    {
        // Validate model and branch existence
        var vehicleModelExists = await _db.VehicleModels
            .AnyAsync(vm => vm.Id == carDto.VehicleModelId, ct);
        
        if (!vehicleModelExists)
        {
            return BadRequest(new { message = "Invalid vehicle model ID" });
        }

        var branchExists = await _db.Branches
            .AnyAsync(b => b.Id == carDto.BranchId, ct);
        
        if (!branchExists)
        {
            return BadRequest(new { message = "Invalid branch ID" });
        }

        // Check for duplicate plate
        var plateExists = await _db.Cars
            .AnyAsync(c => c.Plate == carDto.Plate, ct);
        
        if (plateExists)
        {
            return BadRequest(new { message = "A car with this plate already exists" });
        }

        var car = _mapper.Map<Car>(carDto);
        car.CreatedAtUtc = DateTime.UtcNow;
        car.UpdatedAtUtc = car.CreatedAtUtc;

        _db.Cars.Add(car);
        await _db.SaveChangesAsync(ct);

        // Reload with relations for response
        var createdCar = await _db.Cars
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == car.Id, ct);

        return CreatedAtAction(
            nameof(GetCarById),
            new { id = car.Id },
            _mapper.Map<CarDetailDto>(createdCar));
    }

    // PUT: api/admin/cars/{id}
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]  
    public async Task<ActionResult<CarDetailDto>> UpdateCar(
        int id,
        [FromBody] CarUpdateDto carDto,
        CancellationToken ct = default)
    {
        var car = await _db.Cars
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (car == null)
        {
            return NotFound();
        }

        // Validate model and branch existence if they're being updated
        if (carDto.VehicleModelId.HasValue)
        {
            var vehicleModelExists = await _db.VehicleModels
                .AnyAsync(vm => vm.Id == carDto.VehicleModelId.Value, ct);
            
            if (!vehicleModelExists)
            {
                return BadRequest(new { message = "Invalid vehicle model ID" });
            }
        }

        if (carDto.BranchId.HasValue)
        {
            var branchExists = await _db.Branches
                .AnyAsync(b => b.Id == carDto.BranchId.Value, ct);
            
            if (!branchExists)
            {
                return BadRequest(new { message = "Invalid branch ID" });
            }
        }

        // Check for duplicate plate if it's being updated
        if (!string.IsNullOrWhiteSpace(carDto.Plate) && carDto.Plate != car.Plate)
        {
            var plateExists = await _db.Cars
                .AnyAsync(c => c.Plate == carDto.Plate, ct);
            
            if (plateExists)
            {
                return BadRequest(new { message = "A car with this plate already exists" });
            }
        }

        _mapper.Map(carDto, car);
        car.UpdatedAtUtc = DateTime.UtcNow;
        
        await _db.SaveChangesAsync(ct);

        // Reload with relations for response
        var updatedCar = await _db.Cars
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == car.Id, ct);

        return Ok(_mapper.Map<CarDetailDto>(updatedCar));
    }

    // DELETE: api/admin/cars/{id}
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> DeleteCar(int id, CancellationToken ct = default)
    {
        var car = await _db.Cars
            .Include(c => c.Rentals)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (car == null)
        {
            return NotFound();
        }

        // Check if car has any rentals
        if (car.Rentals.Any())
        {
            // Option 1: Prevent deletion
            return BadRequest(new { message = "Cannot delete a car with rental history" });
            
            // Option 2: Soft delete (uncomment if you prefer this approach)
            // car.Status = CarStatus.Deleted;
            // await _db.SaveChangesAsync(ct);
            // return NoContent();
        }

        _db.Cars.Remove(car);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}