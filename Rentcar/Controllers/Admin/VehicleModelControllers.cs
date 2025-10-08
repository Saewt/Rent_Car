using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOS;

namespace Rentcar.Controllers.Admin;

[ApiController]
[Route("api/admin/vehicle-models")]
[Authorize(Roles = "Admin")]
public class VehicleModelsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public VehicleModelsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/admin/vehicle-models?brandId=5
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VehicleModelDto>>> GetVehicleModels(
        [FromQuery] int? brandId,
        CancellationToken ct = default)
    {
        var query = _db.VehicleModels
            .AsNoTracking()
            .Include(vm => vm.Brand)
            .AsQueryable();

        if (brandId.HasValue)
            query = query.Where(vm => vm.BrandId == brandId.Value);

        var models = await query
            .OrderBy(vm => vm.Brand.Name)
            .ThenBy(vm => vm.Name)
            .Select(vm => new VehicleModelDto
            {
                Id = vm.Id,
                Name = vm.Name,
                BrandId = vm.BrandId,
                BrandName = vm.Brand.Name
            })
            .ToListAsync(ct);

        return Ok(models);
    }
}