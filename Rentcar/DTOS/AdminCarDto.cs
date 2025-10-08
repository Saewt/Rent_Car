using Rentcar.Models;

namespace Rentcar.DTOS;

// DTO for creating a new car
public class CarCreateDto
{
    public int VehicleModelId { get; set; }
    public int BranchId { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string? Color { get; set; }
    public short Year { get; set; }
    public decimal Price { get; set; }
    public Transmission Transmission { get; set; } = Transmission.Automatic;
    public FuelType FuelType { get; set; } = FuelType.Petrol;
    public CarType CarType { get; set; } = CarType.Sedan;
    public int Seats { get; set; } = 5;
    public int Kilometers { get; set; } = 0;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
}

// DTO for updating an existing car
public class CarUpdateDto
{
    public int? VehicleModelId { get; set; }
    public int? BranchId { get; set; }
    public string? Plate { get; set; }
    public string? Color { get; set; }
    public short? Year { get; set; }
    public decimal? Price { get; set; }
    public Transmission? Transmission { get; set; }
    public FuelType? FuelType { get; set; }
    public CarStatus? Status { get; set; }
    public CarType? CarType { get; set; }
    public int? Seats { get; set; }
    public int? Kilometers { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
}

// DTO for detailed car information
public class CarDetailDto
{
    public int Id { get; set; }
    public int VehicleModelId { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string Plate { get; set; } = string.Empty;
    public string? Color { get; set; }
    public short Year { get; set; }
    public decimal Price { get; set; }
    public Transmission Transmission { get; set; }
    public FuelType FuelType { get; set; }
    public CarStatus Status { get; set; }
    public CarType CarType { get; set; }
    public int Seats { get; set; }
    public int Kilometers { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}