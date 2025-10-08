using System.ComponentModel.DataAnnotations;

namespace Rentcar.DTOS;

public class RegisterRequestDto
{
    [Required,StringLength(11, MinimumLength = 11)]
    public string Tckn { get; set; } = string.Empty;
    
    [Required,EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
    
    [Required]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    public string LastName { get; set; } = string.Empty;
}