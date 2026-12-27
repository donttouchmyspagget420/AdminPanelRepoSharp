using Microsoft.EntityFrameworkCore;
using AdminPanelRepoSharp.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using AdminPanelRepoSharp.Middleware;
using Microsoft.AspNetCore.Mvc;
using AdminPanelRepoSharp.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();

builder.Services.Configure<EmailService>(
    builder.Configuration.GetSection("EmailService"));

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IOptionsSnapshot<EmailService>>().Value);

var app = builder.Build();

if (args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var count = 10;
    var seedIndex = Array.IndexOf(args, "--seed");
    if (seedIndex + 1 < args.Length && int.TryParse(args[seedIndex + 1], out var parsedCount))
    {
        count = parsedCount;
    }

    var inserted = await UserSeeder.SeedAsync(db, count);
    Console.WriteLine($"Seeded {inserted} user(s).");
    return;
}

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await UserSeeder.SeedAsync(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

app.UseMiddleware<UserMiddleware>();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
