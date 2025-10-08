namespace Rentcar.Models;

public enum UserRole
{
 User = 0 ,Admin = 1
}
public class User
{
 public int Id { get; set; }
 public int TokenVersion { get; set; } = 0;
 
 public string Tckn { get; set; } = string.Empty;
 public string Email { get; set; } = string.Empty;
 public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
 public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
 
 public string FirstName { get; set; } = string.Empty;
 public string LastName { get; set; } = string.Empty;
 public string? PhoneNumber { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public DateTime UpdatedAtUtc { get; set; }
 public bool IsActive { get; set; }
 public UserRole Role { get; set; } = UserRole.User;
 
}