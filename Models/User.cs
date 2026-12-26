using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AdminPanelRepoSharp.Models;

public enum UserStatus
{
    Unverified,
    Active,
    Blocked
}

[Index(nameof(Email), IsUnique = true)]
public class User
{
    [Required]
    public int Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
    [Required]
    public UserStatus Status { get; set; } = UserStatus.Unverified;
    [Required]
    public DateTime LastLogin { get; set; } = DateTime.Now;
}
