using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.Mappers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims; // RoleClaimType / NameClaimType
using Rentcar.Auth;
using Rentcar.Services;
using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using System.Linq; // Where/Select/SingleOrDefaultAsync

var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Controllers (enumlar string)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// CORS (Angular)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", p =>
    {
        p.WithOrigins("http://localhost:4200")
         .AllowAnyMethod()
         .AllowAnyHeader()
         .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();

// AutoMapper + JwtOptions + JwtService
builder.Services.AddAutoMapper(typeof(Program));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<JwtService>();

// AUTH: JwtBearer + Role claim ayarı + TokenVersion kontrolü
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier,
            ClockSkew = TimeSpan.Zero
        };

        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                // 1) Claim'lerden kullanıcı ve versiyonu al
                var userIdStr = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var verClaim = ctx.Principal?.FindFirst("ver")?.Value;

                if (!int.TryParse(userIdStr, out var userId))
                {
                    ctx.Fail("invalid user id");
                    return;
                }
                if (!int.TryParse(verClaim, out var tokenVerFromClaim))
                {
                    ctx.Fail("missing token version");
                    return;
                }

                // 2) DB'den güncel TokenVersion ve IsActive çek
                var db = ctx.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.TokenVersion, u.IsActive })
                    .SingleOrDefaultAsync();

                if (user is null || !user.IsActive)
                {
                    ctx.Fail("user not found or inactive");
                    return;
                }

                // 3) Eşleşmiyorsa token'ı reddet
                if (user.TokenVersion != tokenVerFromClaim)
                {
                    ctx.Fail("token revoked");
                    return;
                }

                // (opsiyonel) Rol değişmişse de düşürmek isterseniz:
                // var roleFromToken = ctx.Principal?.FindFirstValue(ClaimTypes.Role);
                // var roleFromDb = await db.Users.Where(u => u.Id == userId).Select(u => u.Role).SingleAsync();
                // if (!string.Equals(roleFromToken, roleFromDb.ToString(), StringComparison.Ordinal)) ctx.Fail("role changed");
            }
        };
    });

// Authorization (isteğe bağlı policy)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});

// Swagger + Bearer
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Rent Car API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Bearer: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    c.UseInlineDefinitionsForEnums();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAngularApp");

app.UseAuthentication(); // sıraya dikkat
app.UseAuthorization();

app.MapControllers();
app.Run();
