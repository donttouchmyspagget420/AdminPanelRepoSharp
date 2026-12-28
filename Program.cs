using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using AdminPanelRepoSharp.Data;
using AdminPanelRepoSharp.Middleware;
using AdminPanelRepoSharp.Models;
using AdminPanelRepoSharp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Note: all POST actions validate the antiforgery token automatically.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=app.db";
var sqliteBuilder = new SqliteConnectionStringBuilder(connectionString);
if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource) &&
    sqliteBuilder.DataSource != ":memory:" &&
    !Path.IsPathRooted(sqliteBuilder.DataSource))
{
    // Resolve relative SQLite paths against the content root so the database
    // location does not depend on the host's current working directory.
    var dbPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, sqliteBuilder.DataSource));
    var dbDirectory = Path.GetDirectoryName(dbPath);
    if (!string.IsNullOrEmpty(dbDirectory))
    {
        Directory.CreateDirectory(dbDirectory);
    }

    sqliteBuilder.DataSource = dbPath;
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(sqliteBuilder.ToString()));

builder.Services.AddSingleton<PasswordHasher<User>>();

builder.Services.AddOptions<EmailService>()
    .Bind(builder.Configuration.GetSection("EmailSettings"))
    .Configure(options =>
    {
        var legacy = builder.Configuration.GetSection("Email");
        if (string.IsNullOrWhiteSpace(options.Host) && !string.IsNullOrWhiteSpace(legacy["Host"]))
        {
            options.Host = legacy["Host"]!;
        }

        if (options.Port <= 0 && int.TryParse(legacy["Port"], out var legacyPort))
        {
            options.Port = legacyPort;
        }

        if (string.IsNullOrWhiteSpace(options.SenderName) && !string.IsNullOrWhiteSpace(legacy["SenderName"]))
        {
            options.SenderName = legacy["SenderName"]!;
        }

        if (string.IsNullOrWhiteSpace(options.Username) && !string.IsNullOrWhiteSpace(legacy["Username"]))
        {
            options.Username = legacy["Username"]!;
        }

        if (string.IsNullOrWhiteSpace(options.Password) && !string.IsNullOrWhiteSpace(legacy["Password"]))
        {
            options.Password = legacy["Password"]!;
        }
    });

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IOptionsSnapshot<EmailService>>().Value);
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddHostedService<EmailBackgroundService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/Login";
        options.Cookie.Name = "AdminPanelRepoSharp.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        // Note: the site may run without HTTPS on the free hosting plan, so only
        // mark the auth cookie Secure when the request itself is HTTPS.
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

if (args.Contains("--migrate") || args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (args.Contains("--seed"))
    {
        var count = 10;
        var seedIndex = Array.IndexOf(args, "--seed");
        if (seedIndex + 1 < args.Length && int.TryParse(args[seedIndex + 1], out var parsedCount))
        {
            count = parsedCount;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>();
        var inserted = await UserSeeder.SeedAsync(db, count, hasher);
        Console.WriteLine($"Seeded {inserted} user(s).");
    }

    return;
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>();
        await UserSeeder.SeedAsync(db, passwordHasher: hasher);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Auth/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Auth/Error", "?code={0}");

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<UserMiddleware>();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=User}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
