using CyberApp.Domain.Entities;
using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<SecuritySettings> SecuritySettings => Set<SecuritySettings>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PasswordHistoryEntry> PasswordHistory => Set<PasswordHistoryEntry>();
    public DbSet<SecurityAlert> SecurityAlerts => Set<SecurityAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Article>()
            .HasMany(a => a.Tags)
            .WithMany(t => t.Articles)
            .UsingEntity(j => j.ToTable("article_tags"));

        modelBuilder.Entity<Category>().ToTable("categories");
        modelBuilder.Entity<Article>().ToTable("articles");
        modelBuilder.Entity<Tag>().ToTable("tags");
        modelBuilder.Entity<Comment>().ToTable("comments");

        modelBuilder.Entity<Article>().HasIndex(a => a.IsHoneytoken);

        modelBuilder.Entity<SecuritySettings>(e =>
        {
            e.ToTable("security_settings");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.UpdatedBy).HasMaxLength(256);
        });

        modelBuilder.Entity<UserSession>(e =>
        {
            e.ToTable("user_sessions");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasMaxLength(32);
            e.Property(s => s.RefreshTokenHash).HasMaxLength(64).IsRequired();
            e.Property(s => s.PreviousRefreshTokenHash).HasMaxLength(64);
            e.Property(s => s.RevokedReason).HasMaxLength(64);
            e.Property(s => s.Ip).HasMaxLength(64);
            e.HasIndex(s => s.UserId);
            e.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PasswordHistoryEntry>(e =>
        {
            e.ToTable("password_history");
            e.HasKey(p => p.Id);
            e.Property(p => p.PasswordHash).IsRequired();
            e.HasIndex(p => p.UserId);
            e.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SecurityAlert>(e =>
        {
            e.ToTable("security_alerts");
            e.HasKey(a => a.Id);
            e.Property(a => a.Message).HasMaxLength(1000).IsRequired();
            e.Property(a => a.UserName).HasMaxLength(254);
            e.Property(a => a.Ip).HasMaxLength(64);
            e.Property(a => a.AcknowledgedBy).HasMaxLength(256);
            e.Property(a => a.Type).HasConversion<int>();
            e.Property(a => a.Severity).HasConversion<int>();
            e.HasIndex(a => a.CreatedAt);
        });
    }
}
