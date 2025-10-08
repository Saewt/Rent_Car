using System.Text.Json.Serialization;
using Rentcar.Models;

namespace Rentcar.DTOS;

public class CarSearchQueryDto
{
    public int? BranchId { get; set; }
    public int? MinSeats { get; set; }
    public string? Brand { get; set; }
    
    
    public CarType? CarType { get; set; }
    
   
    public Transmission? Transmission { get; set; }
    public FuelType? FuelType { get; set; }
    public decimal? MaxPrice { get; set; }
}