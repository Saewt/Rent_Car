using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Rentcar.Data;
using Rentcar.DTOS;
using Microsoft.EntityFrameworkCore;
using AutoMapper.QueryableExtensions;
using Rentcar.Models;

namespace Rentcar.Controllers.Public;

[ApiController]
[Route("api/[controller]")]
public class CarsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;

    public CarsController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CarListItemDto>>> Get(
        [FromQuery] CarSearchQueryDto q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        if(page <= 0) page = 1;
        if(pageSize <= 0 || pageSize >100 ) pageSize = 10;
        var cars = _db.Cars.AsNoTracking().Where(c => c.Status == CarStatus.Available);
        
        if (q.BranchId is not null)  cars = cars.Where(c => c.BranchId == q.BranchId);
        if (q.MinSeats is not null)  cars = cars.Where(c => c.Seats >= q.MinSeats);
        if (q.MaxPrice is not null)  cars = cars.Where(c => c.Price <= q.MaxPrice);
        if (!string.IsNullOrWhiteSpace(q.Brand)) cars = cars.Where(c => c.VehicleModel.Brand.Name == q.Brand);
        if(q.CarType is not null) cars = cars.Where(c => c.CarType == q.CarType);
        if (q.Transmission is not null)
        {
            var transmission = q.Transmission;
            cars = cars.Where(c => c.Transmission == transmission);
        }
        if (q.FuelType is not null)
        {
            var fuelType = q.FuelType;
            cars = cars.Where(c=>c.FuelType == fuelType);
        }
        
        var items = await cars
            .OrderBy(c=>c.Price)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<CarListItemDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);
        var total = await cars.CountAsync(ct);
        return Ok(new { items, total });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CarDetailDto>> GetById(int id, CancellationToken ct = default)
    {
        var car = await _db.Cars
            .AsNoTracking()
            .Include(c => c.VehicleModel)
            .ThenInclude(vm => vm.Brand)
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (car == null)
            return NotFound();

        return Ok(_mapper.Map<CarDetailDto>(car));
    }


}
