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

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// IMPORTANT: register the concrete hasher expected by AuthController and seeder.
builder.Services.AddSingleton<PasswordHasher<User>>();

// Note: bind EmailSettings, and also accept legacy Email:* keys (for example
// secrets already stored as Email:Username / Email:Password).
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
        // Nota bene: enforce Secure cookies outside local HTTP development.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// IMPORTANT: every endpoint requires authentication unless explicitly marked
// [AllowAnonymous] (login, registration, verification, error page).
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// IMPORTANT: --migrate applies database migrations only; --seed additionally
// creates demo users when the database is empty.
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

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>();
    await UserSeeder.SeedAsync(db, passwordHasher: hasher);
}
else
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

// IMPORTANT: static assets are anonymous so CSS/JS load on the login page.
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=User}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
