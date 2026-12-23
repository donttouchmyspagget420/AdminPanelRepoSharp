using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Models;

[Index(nameof(Email), IsUnique = true)]
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Status { get; set; } = "unverified";
    public DateTime LastLogin { get; set; } = DateTime.Now;
}
