using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Models;


[Index(nameof(Email), IsUnique = true)]
public class EmailVerification
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; } = DateTime.Now;
}
