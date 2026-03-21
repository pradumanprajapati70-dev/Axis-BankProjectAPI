using Axis_BankProjectAPI.Model;
using Microsoft.EntityFrameworkCore;

namespace Axis_BankProjectAPI.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<LoginUser> Users => Set<LoginUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<LoginUser>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Email).IsRequired().HasMaxLength(150);
            entity.Property(x => x.Password).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Role).IsRequired().HasMaxLength(50);
            entity.Property(x => x.ProfileImageBase64).HasColumnType("nvarchar(max)");
            entity.Property(x => x.ProfileImageContentType).HasMaxLength(100);
            entity.HasIndex(x => new { x.Email, x.Role }).IsUnique();

            entity.HasData(
                new LoginUser
                {
                    Id = 1,
                    Name = "NexBank Admin",
                    Email = "admin@nexbank.com",
                    Password = "Admin@123",
                    Role = "Admin"
                },
                new LoginUser
                {
                    Id = 2,
                    Name = "NexBank User",
                    Email = "user@nexbank.com",
                    Password = "User@123",
                    Role = "User"
                });
        });
    }
}
