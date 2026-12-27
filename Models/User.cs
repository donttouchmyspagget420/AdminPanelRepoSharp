using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Models;

public enum UserStatus
{
    Unverified = 0,
    Active = 1,
    Blocked = 2
}

[Index(nameof(Email), IsUnique = true)]
public class User
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(320)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public UserStatus Status { get; set; } = UserStatus.Unverified;

    public DateTime LastLogin { get; set; } = DateTime.UtcNow;

    public EmailVerification? EmailVerification { get; set; }
}
