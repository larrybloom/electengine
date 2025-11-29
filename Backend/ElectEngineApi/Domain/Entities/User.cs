using System.ComponentModel.DataAnnotations;

namespace ElectEngine.Domain.Entities;

public class User
{
    public Guid Id { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }

    public List<string> Roles { get; set; } = new();

    public bool IsActive { get; set; } = true;

    public bool TwoFactorEnabled { get; set; } = false;
    public string? TwoFactorSecret { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
