namespace Rentcar.DTOS;

public class RentalListItemDto
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string CarName { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string CustomerTckn { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public decimal Price { get; set; }
    public string RentStatus { get; set; } = string.Empty;
}

public class RentalCreateDto
{
    public int CarId { get; set; }
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
}

public class UserRentalDto
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string CarName { get; set; } = string.Empty;
    public string CarPlate { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
public class UpdateRentalStatusDto
{
    public bool IsActive { get; set; }
}