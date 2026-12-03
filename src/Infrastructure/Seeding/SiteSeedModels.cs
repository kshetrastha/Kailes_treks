namespace TravelCleanArch.Infrastructure.Seeding;

// Shapes of SeedData/visitkailashtreks.json (camelCase in the file).

public sealed class SiteSeedData
{
    public string? Source { get; set; }
    public List<TrekkingTypeSeed> TrekkingTypes { get; set; } = [];
    public List<PackageSeed> Packages { get; set; } = [];
    public List<DestinationSeed> Destinations { get; set; } = [];
    public List<KailashYatraPackageSeed> KailashYatraPackages { get; set; } = [];
    public List<ReviewSeed> Reviews { get; set; } = [];
    public List<TeamMemberSeed> Team { get; set; } = [];
    public List<BlogPostSeed> BlogPosts { get; set; } = [];
    public HeroWithItemsSeed<WhyWithUsItemSeed>? WhyWithUs { get; set; }
    public HeroWithItemsSeed<WhoWeAreItemSeed>? WhoWeAre { get; set; }
    public List<CertificateSeed> Certificates { get; set; } = [];
    public List<BannerSeed> Banners { get; set; } = [];
}

public sealed class TrekkingTypeSeed
{
    public string Title { get; set; } = string.Empty;
    public string Country { get; set; } = "Nepal";
    public bool HasRegions { get; set; }
    public string ShortDescription { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public int Ordering { get; set; }
}

public sealed class PackageSeed
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? TrekkingType { get; set; }
    public string Country { get; set; } = "Nepal";
    public string? Region { get; set; }
    public string ShortDescription { get; set; } = string.Empty;
    public string? OverviewHtml { get; set; }
    public string? DurationText { get; set; }
    public int DurationDays { get; set; }
    public int MaxAltitudeMeters { get; set; }
    public int? MaxAltitudeFeet { get; set; }
    public string? Difficulty { get; set; }
    public string? HolidayStyle { get; set; }
    public string? StartsEnds { get; set; }
    public string? BestSeason { get; set; }
    public decimal? Price { get; set; }
    public string? CurrencyCode { get; set; }
    public bool PriceOnRequest { get; set; }
    public bool Featured { get; set; }
    public int Ordering { get; set; }
    public string? HeroImage { get; set; }
    public List<string> Gallery { get; set; } = [];
    public List<string> Highlights { get; set; } = [];
    public List<string> Includes { get; set; } = [];
    public List<string> Excludes { get; set; } = [];
    public List<ItineraryDaySeed> Itinerary { get; set; } = [];
    public List<FixedDepartureSeed> FixedDepartures { get; set; } = [];
    public string? SourceUrl { get; set; }
}

public sealed class ItineraryDaySeed
{
    public int DayNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? DescriptionHtml { get; set; }
}

public sealed class FixedDepartureSeed
{
    public string? Title { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Days { get; set; }
}

public sealed class DestinationSeed
{
    public string Name { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? HeroImage { get; set; }
    public int Ordering { get; set; }
}

public sealed class KailashYatraPackageSeed
{
    public string Name { get; set; } = string.Empty;
    public List<int> AvailableMonths { get; set; } = [];
    public List<int> FullMoonMonths { get; set; } = [];
    public decimal Price { get; set; }
    public int Ordering { get; set; }
}

public sealed class ReviewSeed
{
    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewText { get; set; } = string.Empty;
    public int Rating { get; set; } = 5;
    public DateTime? ReviewedOn { get; set; }
    public string? SourceName { get; set; }
    public string? ReviewerImage { get; set; }
}

public sealed class TeamMemberSeed
{
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Biography { get; set; }
    public string? ImagePath { get; set; }
    public int Ordering { get; set; }
}

public sealed class BlogPostSeed
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string ContentHtml { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public DateTime? PublishedOn { get; set; }
}

public sealed class HeroWithItemsSeed<TItem>
{
    public HeroSeed? Hero { get; set; }
    public List<TItem> Items { get; set; } = [];
}

public sealed class HeroSeed
{
    public string Header { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? BackgroundImage { get; set; }
}

public sealed class WhyWithUsItemSeed
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class WhoWeAreItemSeed
{
    public string Title { get; set; } = string.Empty;
    public string? SubDescription { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
}

public sealed class CertificateSeed
{
    public string Title { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? ImagePath { get; set; }
    public int Ordering { get; set; }
}

public sealed class BannerSeed
{
    public string Title { get; set; } = string.Empty;
    public string? SubDescription { get; set; }
    public string? Description { get; set; }
    public List<string?> Images { get; set; } = [];
}
