using AdminPanelRepoSharp.Models;
using Bogus;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Data;

public static class UserSeeder
{
    public const string DefaultPassword = "Password123!";

    /// <summary>
    /// Seeds fake users when the Users table is empty.
    /// Returns the number of users inserted.
    /// </summary>
    public static async Task<int> SeedAsync(
        AppDbContext db,
        int count = 10,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0 || await db.Users.AnyAsync(cancellationToken))
        {
            return 0;
        }

        var hasher = new PasswordHasher<User>();

        var faker = new Faker<User>()
            .RuleFor(u => u.Name, f => f.Name.FullName())
            .RuleFor(u => u.Email, (f, u) =>
            {
                var first = u.Name.Split(' ')[0];
                var last = u.Name.Split(' ')[^1];
                return f.Internet.Email(first, last, "example.com", uniqueSuffix: Guid.NewGuid().ToString("N")[..8]);
            })
            .RuleFor(u => u.Status, f => f.PickRandom("unverified", "active", "suspended"))
            .RuleFor(u => u.LastLogin, f => f.Date.Recent(30))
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
