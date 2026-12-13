namespace TravelCleanArch.Domain.Entities;

public sealed class Review : BaseEntity
{
    public string ReviewerName { get; set; } = string.Empty;
    public string? ReviewerRole { get; set; }
    public string ReviewText { get; set; } = string.Empty;
    public int Rating { get; set; } = 5;
    public string? ReviewerImagePath { get; set; }
    public string? SourceName { get; set; }
    public string? SourceUrl { get; set; }
    public DateTime? ReviewedOnUtc { get; set; }
    public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class BlogPost : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string ContentHtml { get; set; } = string.Empty;
    public string? HeroImagePath { get; set; }
    public string? ThumbnailImagePath { get; set; }
    public DateTime? PublishedOnUtc { get; set; }
    public int Ordering { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class Banner : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? SubDescription { get; set; }
    public string? Description { get; set; }
    public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ICollection<BannerImage> Images { get; set; } = new List<BannerImage>();
}

public sealed class BannerImage : BaseEntity
{
    public int BannerId { get; set; }
    public Banner Banner { get; set; } = default!;
    public string ImagePath { get; set; } = string.Empty;
    public string? SubDescription { get; set; }
    public string? Description { get; set; }
    public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class MasterFaq : BaseEntity
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class PrivacyPolicySection : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string ContentHtml { get; set; } = string.Empty;
    public int Ordering { get; set; }
    public bool IsContactBlock { get; set; }
    public bool IsPublished { get; set; } = true;
}
