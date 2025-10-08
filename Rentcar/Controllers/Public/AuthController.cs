using Microsoft.AspNetCore.Mvc;
using Rentcar.Data;
using Rentcar.Services;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Rentcar.DTOS;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using Rentcar.Models;
using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Rentcar.Controllers.Public;
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMapper _mapper;
    private readonly JwtService _jwtService;

    public AuthController(ApplicationDbContext db, IMapper mapper, JwtService jwtService)
    {
        _db = db;
        _mapper = mapper;
        _jwtService = jwtService;
    }


    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterRequestDto request)
    {
        if (await _db.Users.AnyAsync(u=>u.Email == request.Email))
            return BadRequest("Email already exists");
        if (await _db.Users.AnyAsync(u=>u.Tckn == request.Tckn))
            return BadRequest("Tckn already exists");
        CreatePasswordHash(request.Password,out byte[] passwordHash,out byte[] passwordSalt);
        var user = _mapper.Map<User>(request);
        user.PasswordHash = passwordHash;
        user.PasswordSalt = passwordSalt;
        user.IsActive = true;
        user.UpdatedAtUtc = DateTime.UtcNow;
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        var token = _jwtService.GenerateToken(user);
        
        return Ok(new AuthResponseDto
        {
            Token = token,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
            FullName = $"{user.FirstName} {user.LastName}",
            Role = user.Role.ToString()
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequestDto request)
    {
        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null) return BadRequest("Invalid email");
        if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt))
            return BadRequest("Invalid password");
        if (!user.IsActive) return BadRequest("User is not active");

        var token = _jwtService.GenerateToken(user);
        return Ok(new AuthResponseDto {
            Token = token,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
            FullName = $"{user.FirstName} {user.LastName}",
            Role = user.Role.ToString()
        });
    }



    private void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512();
        passwordSalt = hmac.Key;
        passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
    }

    private bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512(passwordSalt);
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return computedHash.SequenceEqual(passwordHash);
    }
    [Authorize]
[HttpGet("me")]
public async Task<IActionResult> Me()
{
    var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

    // Claims'ten ve DB'den oku (taze)
    var roleFromClaim = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirst("role")?.Value;

    var dbUser = await _db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.Id, u.Email, Role = u.Role.ToString() })
                    .FirstOrDefaultAsync();

    return Ok(new {
        fromClaims = new { userId = userIdStr, role = roleFromClaim },
        fromDb = dbUser
    });
}

[Authorize]
[HttpPost("refresh")]
public async Task<ActionResult<AuthResponseDto>> Refresh()
{
    var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

    // KRİTİK: her seferinde DB'den taze oku
    var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    if (user is null || !user.IsActive) return Unauthorized();

    var token = _jwtService.GenerateToken(user);
    return Ok(new AuthResponseDto {
        Token = token,
        ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
        FullName = $"{user.FirstName} {user.LastName}",
        Role = user.Role.ToString()
    });
}
}