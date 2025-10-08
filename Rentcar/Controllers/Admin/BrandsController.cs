using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.DTOS;

namespace Rentcar.Controllers.Admin;

[ApiController]
[Route("api/admin/brands")]
[Authorize(Roles = "Admin")]
public class BrandsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public BrandsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BrandDto>>> GetBrands(CancellationToken ct = default)
    {
        var brands = await _db.Brands
            .AsNoTracking()
            .Select(b => new BrandDto
            {
                Id = b.Id,
                Name = b.Name
            })
            .OrderBy(b => b.Name)
            .ToListAsync(ct);

        return Ok(brands);
    }
}