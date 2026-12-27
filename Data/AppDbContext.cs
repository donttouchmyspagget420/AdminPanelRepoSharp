using Microsoft.EntityFrameworkCore;
using AdminPanelRepoSharp.Models;

namespace AdminPanelRepoSharp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<EmailVerification> EmailV => Set<EmailVerification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasMaxLength(320)
            .UseCollation("NOCASE");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<EmailVerification>()
            .HasOne(e => e.User)
            .WithOne(u => u.EmailVerification)
            .HasForeignKey<EmailVerification>(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EmailVerification>()
            .HasIndex(e => e.UserId)
            .IsUnique();

        modelBuilder.Entity<EmailVerification>()
            .HasIndex(e => e.Token)
            .IsUnique();
    }
}
