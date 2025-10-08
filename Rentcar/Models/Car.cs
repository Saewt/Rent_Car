namespace Rentcar.Models;

public enum CarStatus {Available, Rented}
public enum CarType {Sedan, Hatchback, Suv}
public enum Transmission {Automatic, Manual}
public enum FuelType {Petrol, Diesel, Electric}

public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<VehicleModel> Models { get; set; } = new List<VehicleModel>();
}

public class VehicleModel
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public ICollection<Car> Cars { get; set; } = new List<Car>();
}

public class Car
{
    public int Id {get; set;}
    public int VehicleModelId { get; set; }
    public VehicleModel VehicleModel { get; set; } = null!;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public string Plate { get; set; } = string.Empty;
    public string? Color { get; set; }
    public short Year { get; set; }
    public decimal Price { get; set; }
    public Transmission Transmission { get; set; }
    public FuelType FuelType { get; set; }
    public CarStatus Status { get; set; } = CarStatus.Available;
    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    
    public CarType CarType { get; set; }
    public int Seats { get; set; } = 5;
    public int Kilometers { get; set; } = 0;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } 
}

public class Branch
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Car> Cars { get; set; } = new List<Car>();
    
}