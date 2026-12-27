using Microsoft.EntityFrameworkCore;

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
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public UserStatus Status { get; set; } = UserStatus.Unverified;
    public DateTime LastLogin { get; set; } = DateTime.Now;
}
