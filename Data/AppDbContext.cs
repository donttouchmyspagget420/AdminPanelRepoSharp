using Microsoft.EntityFrameworkCore;
using AdminPanelRepoSharp.Models;

namespace AdminPanelRepoSharp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
}
