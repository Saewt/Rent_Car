namespace Rentcar.DTOS;

public class CarListItemDto
{
    public int Id { get; set; }
    public string Brand { get; set;} = string.Empty;
    public string Model { get; set;} = string.Empty;
    public short Year { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public string Transmission { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Seats { get; set; }
}