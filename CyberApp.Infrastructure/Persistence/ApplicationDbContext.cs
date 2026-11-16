using CyberApp.Domain;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Entities.Identity;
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
    public DbSet<Login> Logins => Set<Login>();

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
        modelBuilder.Entity<Login>().ToTable("logins");
    }
}