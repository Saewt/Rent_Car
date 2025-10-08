using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Rentcar.Data;
using Rentcar.DTOS;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Rentcar.Models;
using System;
using System.Linq;


namespace Rentcar.Controllers.Admin;
[ApiController]
[Route("api/admin/users")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    public UsersController(ApplicationDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserListDto>>> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] UserRole? role = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var query = _db.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    u.FirstName.Contains(search) || u.LastName.Contains(search) || u.Email.Contains(search) ||
                    u.PhoneNumber.Contains(search) || u.Tckn.Contains(search));
            }

            if (role.HasValue)
            {
                query = query.Where(u => u.Role == role.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive.Value);
            }

            var users = await query
                .OrderByDescending(u => u.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            var userDtos = users.Select(u => new UserListDto
            {
                Id = u.Id,
                FullName = $"{u.FirstName} {u.LastName}".Trim(),
                Email = u.Email,
                Role = u.Role.ToString(),
                IsActive = u.IsActive,
                CreatedAtUtc = u.CreatedAtUtc,
                UpdatedAtUtc = u.UpdatedAtUtc,
                PhoneNumber = u.PhoneNumber ?? string.Empty,
                Tckn = u.Tckn
            }).ToList();
            return Ok(userDtos);

        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error occurred while retrieving users", error = ex.Message });
        }

    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserListDto>> GetUser(int id)
    {
        try
        {
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();
            var userDto = _mapper.Map<UserListDto>(user);
            return Ok(userDto);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error occurred while retrieving user", error = ex.Message });
        }
    }
    
    [HttpPut("{id}/role")]
    public async Task<ActionResult> UpdateUserRole(int id, [FromBody] UpdateUserRoleRequest request)
    {
        try
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            user.Role = request.Role;
            user.UpdatedAtUtc = DateTime.UtcNow;
            user.TokenVersion++;

            await _db.SaveChangesAsync();

            return Ok(new { message = "User role updated successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while updating user role.", error = ex.Message });
        }
    }
    
    
    [HttpPut("{id}/toggle-status")]
    public async Task<ActionResult> ToggleUserStatus(int id)
    {
        try
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            user.IsActive = !user.IsActive;
            user.UpdatedAtUtc = DateTime.UtcNow;
            user.TokenVersion++;

            await _db.SaveChangesAsync();

            return Ok(new { 
                message = $"User {(user.IsActive ? "activated" : "deactivated")} successfully.",
                isActive = user.IsActive 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while updating user status.", error = ex.Message });
        }
    }

    /// <summary>
    /// Get user statistics
    /// </summary>
    [HttpGet("statistics")]
    public async Task<ActionResult> GetUserStatistics()
    {
        try
        {
            var totalUsers = await _db.Users.CountAsync();
            var activeUsers = await _db.Users.CountAsync(u => u.IsActive);
            var inactiveUsers = totalUsers - activeUsers;
            var adminUsers = await _db.Users.CountAsync(u => u.Role == UserRole.Admin);
            var regularUsers = totalUsers - adminUsers;

            var recentUsers = await _db.Users
                .Where(u => u.CreatedAtUtc >= DateTime.UtcNow.AddDays(-30))
                .CountAsync();

            var statistics = new
            {
                TotalUsers = totalUsers,
                ActiveUsers = activeUsers,
                InactiveUsers = inactiveUsers,
                AdminUsers = adminUsers,
                RegularUsers = regularUsers,
                RecentUsers = recentUsers
            };

            return Ok(statistics);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while retrieving statistics.", error = ex.Message });
        }
    }

    /// <summary>
    /// Get user's rental history
    /// </summary>
    [HttpGet("{id}/rentals")]
    public async Task<ActionResult> GetUserRentals(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            var rentals = await _db.Set<Rental>()
                .Include(r => r.Car)
                .Where(r => r.UserId == id)
                .OrderByDescending(r => r.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.Id,
                    CarName = r.Car.VehicleModel.Brand.Name + " " + r.Car.VehicleModel.Name, 
                    r.StartDateUtc,
                    r.EndDateUtc,
                    r.Price,
                    r.IsActive,
                    r.CreatedAtUtc
                })
                .ToListAsync();

            return Ok(rentals);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while retrieving user rentals.", error = ex.Message });
        }
    }

    /// <summary>
    /// Delete a user (soft delete by setting IsActive = false)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteUser(int id)
    {
        try
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            // Check if user has active rentals
            var hasActiveRentals = await _db.Set<Rental>()
                .AnyAsync(r => r.UserId == id && r.IsActive);

            if (hasActiveRentals)
            {
                return BadRequest(new { message = "Cannot delete user with active rentals." });
            }

            // Soft delete
            user.IsActive = false;
            user.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while deleting the user.", error = ex.Message });
        }
    }
}




public class UpdateUserRoleRequest
{
    public UserRole Role { get; set; }
}