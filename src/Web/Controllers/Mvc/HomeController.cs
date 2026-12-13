using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TravelCleanArch.Application.Abstractions.Persistence;
using TravelCleanArch.Application.Abstractions.Travel;
using TravelCleanArch.Domain.Entities;
using TravelCleanArch.Infrastructure.Persistence;
using TravelCleanArch.Web.Models.Home;

namespace TravelCleanArch.Web.Controllers.Mvc;

public sealed class HomeController(IUnitOfWork uow, AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await BuildHomeIndexViewModelAsync(ct);

        return View(model);
    }

    [HttpGet("our-blogs")]
    public async Task<IActionResult> OurBlogs(CancellationToken ct)
    {
        var posts = await TryGetBlogPostsAsync(ct);
        var featured = posts.FirstOrDefault(x => x.IsFeatured) ?? posts.FirstOrDefault();
        var model = new BlogListViewModel
        {
            FeaturedPost = featured,
            OtherPosts = posts.ToList()
        };

        return View(model);
    }

    [HttpGet("our-blogs/{slug}")]
    public async Task<IActionResult> BlogDetails(string slug, CancellationToken ct)
    {
        var post = await TryGetBlogBySlugAsync(slug, ct);
        if (post is null) return NotFound();

        var latest = (await TryGetBlogPostsAsync(ct))
            .Where(x => x.Slug != slug)
            .Take(8)
            .ToList();

        var model = new BlogDetailViewModel
        {
            Title = post.Title,
            Slug = post.Slug,
            Summary = post.Summary,
            ContentHtml = post.ContentHtml,
            HeroImagePath = post.HeroImagePath,
            ThumbnailImagePath = post.ThumbnailImagePath,
            PublishedOnUtc = post.PublishedOnUtc,
            LatestPosts = latest
        };

        return View(model);
    }

    [HttpGet("contact")]
    public IActionResult Contact() => View();

    [HttpGet("faq")]
    public async Task<IActionResult> Faq(CancellationToken ct)
    {
        var faqs = (await uow.MasterFaqService.ListOrderedAsync(true, ct))
            .Select(x => new MasterFaqItemViewModel { Question = x.Question, Answer = x.Answer })
            .ToList();

        return View(new MasterFaqPageViewModel { Faqs = faqs });
    }

    [HttpGet("about-us")]
    public async Task<IActionResult> AboutUs(CancellationToken ct)
    {
        var model = MapAboutUs(await uow.AboutUsService.GetPageAsync(asNoTracking: true, publishedOnly: true, ct));
        if (model is null) return NotFound();

        return View(model);
    }

    [HttpGet("privacy-policy")]
    public async Task<IActionResult> PrivacyPolicy(CancellationToken ct)
    {
        var sections = await uow.PrivacyPolicyService.ListOrderedAsync(true, ct);

        var model = new PrivacyPolicyPageViewModel
        {
            Sections = sections
                .Where(x => !x.IsContactBlock)
                .Select(x => new PrivacyPolicySectionViewModel { Title = x.Title, ContentHtml = x.ContentHtml })
                .ToList(),
            ContactBlocks = sections
                .Where(x => x.IsContactBlock)
                .Select(x => new PrivacyPolicySectionViewModel { Title = x.Title, ContentHtml = x.ContentHtml })
                .ToList(),
            LastUpdatedUtc = sections.Count == 0 ? null : sections.Max(x => x.UpdatedAtUtc)
        };

        return View(model);
    }

    [HttpGet("routes/{destination}")]
    public async Task<IActionResult> MapDestination(string destination, CancellationToken ct)
    {
        var normalizedKey = NormalizeDestinationKey(destination);

        var publishedDestinations = await db.MapDestinations
            .AsNoTracking()
            .Include(x => x.Images)
            .Where(x => x.IsPublished)
            .ToListAsync(ct);

        var item = publishedDestinations
            .FirstOrDefault(x => NormalizeDestinationKey(x.Name) == normalizedKey);

        if (item is null) return NotFound();

        var model = new MapDestinationDetailsViewModel
        {
            Name = item.Name,
            ShortDescription = item.ShortDescription,
            Description = item.Description,
            HeroImagePath = item.HeroImagePath,
            Images = item.Images
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .Select(x => new MapDestinationDetailsImageViewModel
                {
                    ImagePath = x.ImagePath,
                    Caption = x.Caption
                })
                .ToList()
        };

        return View(model);
    }

    private static string NormalizeDestinationKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return new string(value
            .Trim()
            .ToLowerInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());
    }

    private async Task<HomeIndexViewModel> BuildHomeIndexViewModelAsync(CancellationToken ct)
    {
        var recentBlogs = (await TryGetBlogPostsAsync(ct)).Take(3).ToList();

        var bannerContent = (await TryGetBannerAsync(ct));
        var reviews = (await uow.ReviewService.ListOrderedAsync(publishedOnly: true, ct))
            .Select(x => new HomeReviewViewModel
            {
                ReviewerName = x.ReviewerName,
                ReviewerRole = x.ReviewerRole,
                ReviewText = x.ReviewText,
                Rating = x.Rating,
                ReviewerImagePath = x.ReviewerImagePath
            })
            .ToList();
        var aboutUs = MapAboutUs(await uow.AboutUsService.GetPageAsync(asNoTracking: true, publishedOnly: true, ct));

        var countryHierarchy = await uow.TrekkingService.GetPublicTrekkingHierarchyAsync(ct);
        var countryGroups = await uow.TrekkingService.GetPublicTrekkingPackageCountByCountryAsync(ct);



        return new HomeIndexViewModel
        {
            RecentBlogs = recentBlogs,
            GetBannerContent = bannerContent,
            TrekkingCountryGroupDtos = countryHierarchy,
            TrekkingCountryPackageCountDtos = countryGroups,
            Reviews = reviews,
            AboutUs = aboutUs
        };
    }

    private static AboutUsPageViewModel? MapAboutUs(AboutUsPage? page)
    {
        if (page is null) return null;

        return new AboutUsPageViewModel
        {
            Subtitle = page.Subtitle,
            Title = page.Title,
            Description = page.Description,
            ContentHtml = page.ContentHtml,
            PrimaryImagePath = page.PrimaryImagePath,
            SecondaryImagePath = page.SecondaryImagePath,
            BadgeText = page.BadgeText,
            ContactPhone = page.ContactPhone,
            ButtonText = page.ButtonText,
            ButtonUrl = page.ButtonUrl,
            Highlights = page.Highlights
                .Where(x => x.IsPublished)
                .OrderBy(x => x.Ordering)
                .ThenBy(x => x.Id)
                .Select(x => x.Text)
                .ToList()
        };
    }

    private async Task<List<BlogCardViewModel>> TryGetBlogPostsAsync(CancellationToken ct)
    {
        try
        {
            return (await uow.BlogPostService.ListOrderedAsync(true, ct))
                .Select(x => new BlogCardViewModel
                {
                    Title = x.Title,
                    Slug = x.Slug,
                    Summary = x.Summary,
                    ThumbnailImagePath = x.ThumbnailImagePath ?? x.HeroImagePath,
                    PublishedOnUtc = x.PublishedOnUtc,
                    IsFeatured = x.IsFeatured
                })
                .ToList();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return [];
        }
    }

    private async Task<BlogPost?> TryGetBlogBySlugAsync(string slug, CancellationToken ct)
    {
        try
        {
            return await uow.BlogPostService.GetBySlugAsync(slug, true, ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return null;
        }
    }

    private async Task<Banner?> TryGetBannerAsync(CancellationToken ct)
    {
        try
        {
            var banner = await uow.BannerService
                .Query()
                .Include(x => x.Images)
                .FirstOrDefaultAsync(ct);

            return banner;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return null;
        }
    }
}
