using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TravelCleanArch.Domain.Entities;
using TravelCleanArch.Domain.Entities.Master;
using TravelCleanArch.Domain.Enumerations;
using TravelCleanArch.Infrastructure.Persistence;
using DifficultyLevelEnum = TravelCleanArch.Domain.Enumerations.DifficultyLevel;

namespace TravelCleanArch.Infrastructure.Seeding;

/// <summary>
/// Imports the static site content (packages, destinations, Kailash booking packages, reviews,
/// team, blogs, ...) from the JSON file named in <see cref="SeedDataOptions"/>.
/// Add-only and idempotent: a row is inserted only when its key (slug / name / title) is missing.
/// </summary>
public sealed class SiteContentSeeder(
    AppDbContext db,
    IOptions<SeedDataOptions> options,
    ILogger<SiteContentSeeder> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly SeedDataOptions _opt = options.Value;
    private readonly DateTime _now = DateTime.UtcNow;

    public async Task SeedAsync(CancellationToken ct)
    {
        if (!_opt.Enabled)
        {
            logger.LogInformation("Site content seeding is disabled (SeedData:Enabled = false).");
            return;
        }

        var path = ResolvePath();
        if (!File.Exists(path))
        {
            logger.LogWarning("Site content seed file not found at {Path}; skipping.", path);
            return;
        }

        SiteSeedData? data;
        await using (var stream = File.OpenRead(path))
        {
            data = await JsonSerializer.DeserializeAsync<SiteSeedData>(stream, JsonOptions, ct);
        }

        if (data is null)
        {
            logger.LogWarning("Site content seed file {Path} is empty; skipping.", path);
            return;
        }

        var added = new Dictionary<string, int>();
        if (_opt.TrekkingTypes) added["trekking types"] = await SeedTrekkingTypesAsync(data, ct);
        if (_opt.Packages) added["packages"] = await SeedPackagesAsync(data, ct);
        if (_opt.Destinations) added["destinations"] = await SeedDestinationsAsync(data, ct);
        if (_opt.KailashYatraPackages) added["kailash yatra packages"] = await SeedKailashPackagesAsync(data, ct);
        if (_opt.Reviews) added["reviews"] = await SeedReviewsAsync(data, ct);
        if (_opt.Team) added["team members"] = await SeedTeamAsync(data, ct);
        if (_opt.BlogPosts) added["blog posts"] = await SeedBlogPostsAsync(data, ct);
        if (_opt.WhyWithUs) added["why-with-us items"] = await SeedWhyWithUsAsync(data, ct);
        if (_opt.WhoWeAre) added["who-we-are items"] = await SeedWhoWeAreAsync(data, ct);
        if (_opt.Certificates) added["certificates"] = await SeedCertificatesAsync(data, ct);
        if (_opt.Banners) added["banners"] = await SeedBannersAsync(data, ct);

        logger.LogInformation("Site content seeding finished: {Summary}",
            string.Join(", ", added.Select(x => $"{x.Value} {x.Key}")));
    }

    private string ResolvePath()
    {
        if (Path.IsPathRooted(_opt.FilePath)) return _opt.FilePath;
        var root = _opt.ContentRootPath ?? AppContext.BaseDirectory;
        return Path.GetFullPath(Path.Combine(root, _opt.FilePath));
    }

    // ── Trekking types (tour types) ───────────────────────────────────────────

    private async Task<int> SeedTrekkingTypesAsync(SiteSeedData data, CancellationToken ct)
    {
        var existing = await db.TrekkingTypes.Select(x => x.Title).ToListAsync(ct);
        var known = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var count = 0;

        foreach (var t in data.TrekkingTypes.Where(t => !string.IsNullOrWhiteSpace(t.Title) && !known.Contains(t.Title)))
        {
            var entity = new TrekkingType
            {
                Title = t.Title,
                ShortDescription = Limit(t.ShortDescription, 600) ?? t.Title,
                Description = t.Description,
                ImagePath = t.ImagePath,
                Ordering = t.Ordering,
                IsPublished = true,
                Country = ParseCountry(t.Country),
                HasRegions = t.HasRegions,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            };
            if (!string.IsNullOrWhiteSpace(t.ImagePath))
            {
                entity.Images.Add(new TrekkingTypeImage
                {
                    FilePath = t.ImagePath,
                    AltText = t.Title,
                    SortOrder = 1,
                    IsCover = true,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                });
            }

            db.TrekkingTypes.Add(entity);
            known.Add(t.Title);
            count++;
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Packages (Trekking) ──────────────────────────────────────────────────

    private async Task<int> SeedPackagesAsync(SiteSeedData data, CancellationToken ct)
    {
        var existingSlugs = new HashSet<string>(await db.Trekking.Select(x => x.Slug).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var types = await db.TrekkingTypes.ToListAsync(ct);
        var count = 0;

        foreach (var p in data.Packages)
        {
            if (string.IsNullOrWhiteSpace(p.Slug) || existingSlugs.Contains(p.Slug)) continue;

            var type = types.FirstOrDefault(x => string.Equals(x.Title, p.TrekkingType, StringComparison.OrdinalIgnoreCase));
            var country = ParseCountry(p.Country);

            var entity = new Trekking
            {
                Name = p.Name,
                Slug = p.Slug,
                ShortDescription = Limit(p.ShortDescription, 600) ?? p.Name,
                Destination = country.ToString(),
                OverviewCountry = country,
                Region = p.Region,
                TrekkingTypeId = type?.Id,
                DurationDays = p.DurationDays,
                OverviewDuration = Limit(p.DurationText, 100),
                MaxAltitudeMeters = p.MaxAltitudeMeters,
                MaxAltitudeFeet = p.MaxAltitudeFeet,
                DifficultyLevel = Enum.TryParse<DifficultyLevelEnum>(p.Difficulty, true, out var difficulty) ? difficulty : null,
                BestSeason = Enum.TryParse<Season>(p.BestSeason, true, out var season) ? season : null,
                ExpeditionStyle = Limit(p.HolidayStyle, 120),
                Route = Limit(p.StartsEnds, 160),
                Overview = p.OverviewHtml,
                HeroImageUrl = WebPath(p.HeroImage),
                MinGroupSize = 1,
                PriceOnRequest = p.PriceOnRequest || p.Price is null,
                Price = p.Price,
                CurrencyCode = string.IsNullOrWhiteSpace(p.CurrencyCode) ? "USD" : p.CurrencyCode,
                SeoTitle = p.Name,
                SeoDescription = Limit(p.ShortDescription, 300),
                Status = TravelStatus.published,
                Featured = p.Featured,
                Ordering = p.Ordering,
                Inclusions = p.Includes.Count > 0 ? string.Join("\n", p.Includes) : null,
                Exclusions = p.Excludes.Count > 0 ? string.Join("\n", p.Excludes) : null,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            };

            var order = 1;
            foreach (var h in p.Highlights.Where(x => !string.IsNullOrWhiteSpace(x)))
                entity.Highlights.Add(new TrekkingHighlight { Text = h, SortOrder = order++, CreatedAtUtc = _now, UpdatedAtUtc = _now });

            order = 1;
            foreach (var i in p.Includes.Where(x => !string.IsNullOrWhiteSpace(x)))
                entity.CostItems.Add(new TrekkingCostItem { Title = i, Type = CostItemType.Inclusion, SortOrder = order++, CreatedAtUtc = _now, UpdatedAtUtc = _now });
            foreach (var e in p.Excludes.Where(x => !string.IsNullOrWhiteSpace(x)))
                entity.CostItems.Add(new TrekkingCostItem { Title = e, Type = CostItemType.Exclusion, SortOrder = order++, CreatedAtUtc = _now, UpdatedAtUtc = _now });

            if (p.Itinerary.Count > 0)
            {
                var itinerary = new TrekkingItinerary
                {
                    SeasonTitle = "Day-to-day Itinerary",
                    SortOrder = 1,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                };
                foreach (var d in p.Itinerary.GroupBy(x => x.DayNumber).Select(g => g.First()).OrderBy(x => x.DayNumber))
                {
                    var day = new TrekkingItineraryDay
                    {
                        DayNumber = d.DayNumber,
                        ShortDescription = Limit(d.Title, 500),
                        Description = d.DescriptionHtml,
                        CreatedAtUtc = _now,
                        UpdatedAtUtc = _now
                    };
                    itinerary.Days.Add(day);
                    entity.ItineraryDays.Add(day);
                }
                entity.Itineraries.Add(itinerary);
            }

            order = 1;
            foreach (var img in p.Gallery.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                entity.MediaItems.Add(new TrekkingMedia
                {
                    Url = WebPath(img)!,
                    FilePath = WebPath(img),
                    Caption = p.Name,
                    MediaType = "Photo",
                    MediaKind = ExpeditionMediaType.Photo,
                    Ordering = order++,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                });
            }

            foreach (var f in p.FixedDepartures)
            {
                entity.FixedDepartures.Add(new TrekkingFixedDeparture
                {
                    StartDate = AsUtc(f.StartDate),
                    EndDate = AsUtc(f.EndDate),
                    ForDays = f.Days > 0 ? f.Days : (int)(f.EndDate - f.StartDate).TotalDays + 1,
                    Status = DepartureStatus.BookingOpen,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                });
            }

            db.Trekking.Add(entity);
            existingSlugs.Add(p.Slug);
            count++;
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Destinations ─────────────────────────────────────────────────────────

    private async Task<int> SeedDestinationsAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.MapDestinations.Select(x => x.Name).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var d in data.Destinations.Where(d => !string.IsNullOrWhiteSpace(d.Name) && !known.Contains(d.Name)))
        {
            var entity = new MapDestination
            {
                Name = Limit(d.Name, 200)!,
                ShortDescription = Limit(d.ShortDescription, 600) ?? d.Name,
                Description = d.Description,
                HeroImagePath = d.HeroImage,
                Ordering = d.Ordering,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            };
            if (!string.IsNullOrWhiteSpace(d.HeroImage))
            {
                entity.Images.Add(new MapDestinationImage
                {
                    ImagePath = d.HeroImage,
                    Caption = d.Name,
                    SortOrder = 1,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                });
            }
            db.MapDestinations.Add(entity);
            known.Add(d.Name);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Kailash booking packages ─────────────────────────────────────────────

    private async Task<int> SeedKailashPackagesAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.KailashYatraPackages.Select(x => x.Name).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var k in data.KailashYatraPackages.Where(k => !string.IsNullOrWhiteSpace(k.Name) && !known.Contains(k.Name)))
        {
            db.KailashYatraPackages.Add(new KailashYatraPackage
            {
                Name = Limit(k.Name, 300)!,
                AvailableMonths = Months(k.AvailableMonths),
                FullMoonMonths = Months(k.FullMoonMonths),
                Price = k.Price,
                Ordering = k.Ordering,
                IsActive = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(k.Name);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Reviews ──────────────────────────────────────────────────────────────

    private async Task<int> SeedReviewsAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.Reviews.Select(x => x.ReviewerName).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var order = await db.Reviews.CountAsync(ct);
        foreach (var r in data.Reviews.Where(r => !string.IsNullOrWhiteSpace(r.ReviewerName) && !known.Contains(r.ReviewerName)))
        {
            db.Reviews.Add(new Review
            {
                ReviewerName = r.ReviewerName,
                ReviewerRole = r.SourceName is null ? null : $"{r.SourceName} review",
                ReviewText = r.ReviewText,
                Rating = Math.Clamp(r.Rating, 1, 5),
                ReviewerImagePath = r.ReviewerImage,
                SourceName = r.SourceName,
                ReviewedOnUtc = r.ReviewedOn is null ? null : AsUtc(r.ReviewedOn.Value),
                Ordering = ++order,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(r.ReviewerName);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Team ─────────────────────────────────────────────────────────────────

    private async Task<int> SeedTeamAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.TeamMembers.Select(x => x.FullName).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var t in data.Team.Where(t => !string.IsNullOrWhiteSpace(t.FullName) && !known.Contains(t.FullName)))
        {
            db.TeamMembers.Add(new TeamMember
            {
                FullName = t.FullName,
                Role = t.Role,
                Biography = t.Biography,
                ImagePath = t.ImagePath,
                Ordering = t.Ordering,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(t.FullName);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Blog posts ───────────────────────────────────────────────────────────

    private async Task<int> SeedBlogPostsAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.BlogPosts.Select(x => x.Slug).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var hasFeatured = await db.BlogPosts.AnyAsync(x => x.IsFeatured, ct);
        var count = 0;
        var order = 0;
        foreach (var b in data.BlogPosts.OrderByDescending(x => x.PublishedOn))
        {
            order++;
            if (string.IsNullOrWhiteSpace(b.Slug) || known.Contains(b.Slug)) continue;
            db.BlogPosts.Add(new BlogPost
            {
                Title = b.Title,
                Slug = b.Slug,
                Summary = b.Summary,
                ContentHtml = b.ContentHtml,
                HeroImagePath = b.ImagePath,
                ThumbnailImagePath = b.ImagePath,
                PublishedOnUtc = b.PublishedOn is null ? null : AsUtc(b.PublishedOn.Value),
                Ordering = order,
                IsFeatured = !hasFeatured && order == 1,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(b.Slug);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Why with us ──────────────────────────────────────────────────────────

    private async Task<int> SeedWhyWithUsAsync(SiteSeedData data, CancellationToken ct)
    {
        if (data.WhyWithUs is null) return 0;

        if (data.WhyWithUs.Hero is { } hero && !await db.WhyWithUsHeroes.AnyAsync(ct))
        {
            db.WhyWithUsHeroes.Add(new WhyWithUsHero
            {
                Header = hero.Header,
                Title = hero.Title,
                Description = hero.Description,
                BackgroundImagePath = hero.BackgroundImage,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
        }

        var known = new HashSet<string>(await db.WhyWithUs.Select(x => x.Title).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var order = known.Count;
        foreach (var w in data.WhyWithUs.Items.Where(w => !string.IsNullOrWhiteSpace(w.Title) && !known.Contains(w.Title)))
        {
            db.WhyWithUs.Add(new WhyWithUs
            {
                Title = w.Title,
                Description = w.Description,
                Ordering = ++order,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(w.Title);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Who we are ───────────────────────────────────────────────────────────

    private async Task<int> SeedWhoWeAreAsync(SiteSeedData data, CancellationToken ct)
    {
        if (data.WhoWeAre is null) return 0;

        if (data.WhoWeAre.Hero is { } hero && !await db.WhoWeAreHeroes.AnyAsync(ct))
        {
            db.WhoWeAreHeroes.Add(new WhoWeAreHero
            {
                Header = hero.Header,
                Title = hero.Title,
                Description = hero.Description,
                BackgroundImagePath = hero.BackgroundImage,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
        }

        var known = new HashSet<string>(await db.WhoWeAre.Select(x => x.Title).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var order = known.Count;
        foreach (var w in data.WhoWeAre.Items.Where(w => !string.IsNullOrWhiteSpace(w.Title) && !known.Contains(w.Title)))
        {
            var entity = new WhoWeAre
            {
                Title = w.Title,
                SubDescription = w.SubDescription,
                Description = w.Description,
                ImagePath = w.ImagePath,
                Ordering = ++order,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            };
            if (!string.IsNullOrWhiteSpace(w.ImagePath))
            {
                entity.Images.Add(new WhoWeAreImage { ImagePath = w.ImagePath, Caption = w.Title, Ordering = 1, CreatedAtUtc = _now, UpdatedAtUtc = _now });
            }
            db.WhoWeAre.Add(entity);
            known.Add(w.Title);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Certificates / legal documents ───────────────────────────────────────

    private async Task<int> SeedCertificatesAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.CertificateDocuments.Select(x => x.Title).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var c in data.Certificates.Where(c => !string.IsNullOrWhiteSpace(c.Title) && !known.Contains(c.Title)))
        {
            db.CertificateDocuments.Add(new CertificateDocument
            {
                Title = c.Title,
                Category = c.Category,
                FilePath = c.ImagePath,
                ThumbnailImagePath = c.ImagePath,
                Ordering = c.Ordering,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            });
            known.Add(c.Title);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── Banners ──────────────────────────────────────────────────────────────

    private async Task<int> SeedBannersAsync(SiteSeedData data, CancellationToken ct)
    {
        var known = new HashSet<string>(await db.Banners.Select(x => x.Title).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var order = known.Count;
        foreach (var b in data.Banners.Where(b => !string.IsNullOrWhiteSpace(b.Title) && !known.Contains(b.Title)))
        {
            var banner = new Banner
            {
                Title = Limit(b.Title, 220)!,
                SubDescription = Limit(b.SubDescription, 1000),
                Description = b.Description,
                Ordering = ++order,
                IsPublished = true,
                CreatedAtUtc = _now,
                UpdatedAtUtc = _now
            };
            var imgOrder = 1;
            foreach (var img in b.Images.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                banner.Images.Add(new BannerImage
                {
                    ImagePath = img!,
                    SubDescription = Limit(b.SubDescription, 1000),
                    Description = b.Description,
                    Ordering = imgOrder++,
                    IsPublished = true,
                    CreatedAtUtc = _now,
                    UpdatedAtUtc = _now
                });
            }
            db.Banners.Add(banner);
            known.Add(b.Title);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static Country ParseCountry(string? value) =>
        Enum.TryParse<Country>(value, true, out var c) ? c : Country.Nepal;

    private static string Months(IEnumerable<int> months) =>
        string.Join(",", months.Where(m => m is >= 1 and <= 12).Distinct().OrderBy(m => m));

    /// <summary>Trekking images are stored as site-absolute paths ("/uploads/..."), like the admin does.</summary>
    private static string? WebPath(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : path.StartsWith('/') || path.Contains("://") ? path : "/" + path;

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static string? Limit(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim();
        return value.Length <= max ? value : value[..(max - 3)].TrimEnd() + "...";
    }
}
