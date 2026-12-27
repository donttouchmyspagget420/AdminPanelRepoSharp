using AdminPanelRepoSharp.Models;
using Bogus;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Data;

public static class UserSeeder
{
    public const string DefaultPassword = "Password123!";

    // IMPORTANT: seeding is only for local development/demo use. Production
    // deployment should create real accounts through the registration page.
    public static async Task<int> SeedAsync(
        AppDbContext db,
        int count = 10,
        IPasswordHasher<User>? passwordHasher = null,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0 || await db.Users.AnyAsync(cancellationToken))
        {
            return 0;
        }

        var hasher = passwordHasher ?? new PasswordHasher<User>();

        // Note: Bogus generates valid enum values only; "suspended" is not a
        // valid task status, so seeded users use Unverified/Active/Blocked.
        var faker = new Faker<User>()
            .RuleFor(u => u.Name, f => f.Name.FullName())
            .RuleFor(u => u.Email, (f, u) =>
            {
                var first = u.Name.Split(' ')[0];
                var last = u.Name.Split(' ')[^1];
                return f.Internet.Email(first, last, "example.com", uniqueSuffix: Guid.NewGuid().ToString("N")[..8]).ToLowerInvariant();
            })
            .RuleFor(u => u.Status, f => f.PickRandom(UserStatus.Unverified, UserStatus.Active, UserStatus.Blocked))
            .RuleFor(u => u.LastLogin, f => f.Date.Recent(30).ToUniversalTime())
            .RuleFor(u => u.Password, _ => string.Empty);

        var users = faker.Generate(count);
        foreach (var user in users)
        {
            user.Password = hasher.HashPassword(user, DefaultPassword);
        }

        db.Users.AddRange(users);
        await db.SaveChangesAsync(cancellationToken);

        return users.Count;
    }
}
