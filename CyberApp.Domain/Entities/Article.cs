using CyberApp.Domain.Entities.Identity;

namespace CyberApp.Domain.Entities;

public enum ArticleStatus
{
    Draft,
    Published,
    Archived
}

public class Article
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    public ArticleStatus Status { get; set; } = ArticleStatus.Draft;

    /// <summary>Honeytoken article: hidden from every listing; reading it is an incident.</summary>
    public bool IsHoneytoken { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;

    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
