using Microsoft.EntityFrameworkCore;
using Rentcar.Models;
namespace Rentcar.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Brand> Brands { get; set; }
    public DbSet<VehicleModel> VehicleModels { get; set; }
    public DbSet<Car> Cars { get; set; }
    public DbSet<Branch> Branches { get; set; }
    public DbSet<Rental> Rentals { get; set; }
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Brand>(e =>
        {
            e.Property(b => b.Name).IsRequired();
            e.HasIndex(b => b.Name).IsUnique();
        });

        modelBuilder.Entity<Car>(e =>
        {
            e.HasIndex(x => x.Plate).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.Status, x.Year });

            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Transmission).HasConversion<string>();
            e.Property(x => x.FuelType).HasConversion<string>();
            e.Property(x=>x.CarType).HasConversion<string>();

            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasOne(x => x.VehicleModel)
                .WithMany(vm => vm.Cars)
                .HasForeignKey(x => x.VehicleModelId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch)
                .WithMany(b => b.Cars)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            
        });
        modelBuilder.Entity<Rental>(e =>
        {
            e.HasOne(r => r.Car)
                .WithMany(c => c.Rentals)
                .HasForeignKey(r => r.CarId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => new { r.CarId, r.StartDateUtc, r.EndDateUtc });
            e.Property(r => r.Price).HasColumnType("numeric(18,2)");
        });
        modelBuilder.Entity<Branch>(e => { e.Property(x => x.Name).HasMaxLength(64); });
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Tckn).IsUnique();
            e.Property(x=>x.Role).HasConversion<string>();
        });
        modelBuilder.Entity<VehicleModel>(e =>
        {
            e.HasOne(x => x.Brand)
                .WithMany(b => b.Models)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.BrandId, x.Name }).IsUnique();
        });
    }
            
}