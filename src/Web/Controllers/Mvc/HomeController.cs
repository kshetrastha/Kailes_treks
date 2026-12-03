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

    [HttpGet("why-with-us")]
    public async Task<IActionResult> WhyWithUs(CancellationToken ct)
    {
        var model = await BuildHomeIndexViewModelAsync(ct);
        var expedition = await uow.TrekkingService.GetPublicTrekkingHierarchyAsync(ct);
        return View(model);
    }

    [HttpGet("who-we-are")]
    public async Task<IActionResult> WhoWeAre(CancellationToken ct)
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

    [HttpGet("expeditions/type/{typeId:int}/{slug?}")]
    public async Task<IActionResult> ExpeditionsByType(
        int typeId,
        string? slug,
        [FromServices] IExpeditionTypeService expeditionTypeService,
        [FromServices] IExpeditionService expeditionService,
        CancellationToken ct)
    {
        var expeditionType = await expeditionTypeService.GetByIdAsync(typeId, ct);
        if (expeditionType is null || !expeditionType.IsPublished)
        {
            return NotFound();
        }

        var expectedSlug = ToSlug(expeditionType.Title);
        if (string.IsNullOrWhiteSpace(slug) || !string.Equals(slug, expectedSlug, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToActionPermanent(nameof(ExpeditionsByType), new { typeId, slug = expectedSlug });
        }

        var publishedExpeditions = (await expeditionService.ListAsync(
            search: null,
            status: "published",
            destination: null,
            featured: null,
            page: 1,
            pageSize: 200,
            ct)).Items;

        var model = new ExpeditionsByTypeViewModel
        {
            TypeId = expeditionType.Id,
            TypeTitle = expeditionType.Title,
            ShortDescription = expeditionType.ShortDescription,
            TypeDescription = expeditionType.Description,
            ImagePath = expeditionType.ImagePath,
            Expeditions = publishedExpeditions
                .Where(x => x.ExpeditionTypeId == expeditionType.Id)
                .OrderBy(x => x.Ordering)
                .ThenBy(x => x.Name)
                .Select(x => new ExpeditionTypeCardViewModel
                {
                    Slug = x.Slug,
                    Name = x.Name,
                    Destination = x.Destination,
                    DurationDays = x.DurationDays,
                    ShortDescription = x.ShortDescription,
                    ImagePath = x.HeroImageUrl
                })
                .ToList()
        };

        return View(model);
    }

    [HttpGet("expeditionsOld/{slug}")]
    public async Task<IActionResult> ExpeditionDetails(string slug, [FromServices] IExpeditionModuleService expeditionModuleService, CancellationToken ct)
    {




        var item = await expeditionModuleService.GetDetailsBySlugAsync(slug, ct);
        if (item is null) return NotFound();

        var vm = new ExpeditionModuleDetailsViewModel
        {
            Id = item.Id,
            Name = item.Name,
            ShortDescription = item.ShortDescription,
            DifficultyLevel = item.DifficultyLevel,
            Duration = item.Duration,
            MaxElevation = item.MaxElevation,
            BestSeason = item.BestSeason,
            Accommodation = item.Accommodation,
            WalkingHoursPerDay = item.WalkingHoursPerDay,
            GroupSize = item.GroupSize,
            BannerImagePath = item.BannerImagePath,
            ThumbnailImagePath = item.ThumbnailImagePath,
            Country = item.Overview?.Country,
            PeakName = item.Overview?.PeakName,
            Route = item.Overview?.Route,
            Rank = item.Overview?.Rank,
            Range = item.Overview?.Range,
            Coordinates = item.Overview?.Coordinates,
            WeatherInformation = item.Overview?.WeatherInformation,
            FullDescription = item.Overview?.FullDescription,
            MapEmbedCode = item.Overview?.MapEmbedCode,
            ItinerariesBySeason = item.Itineraries.GroupBy(x => x.SeasonTitle).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.OrderBy(x => x.DayNumber).Select(x => new ExpeditionItineraryRowViewModel { DayNumber = x.DayNumber, Title = x.Title, ShortDescription = x.ShortDescription, FullDescription = x.FullDescription, Accommodation = x.Accommodation, Meals = x.Meals, Elevation = x.Elevation }).ToList()),
            Inclusions = item.InclusionExclusions.Where(x => x.Type == "Inclusion").OrderBy(x => x.DisplayOrder).Select(x => x.Description).ToList(),
            Exclusions = item.InclusionExclusions.Where(x => x.Type == "Exclusion").OrderBy(x => x.DisplayOrder).Select(x => x.Description).ToList(),
            FixedDepartures = item.FixedDepartures.OrderBy(x => x.StartDate).Select(x => new ExpeditionDepartureRowViewModel { StartDate = x.StartDate, EndDate = x.EndDate, TotalSeats = x.TotalSeats, BookedSeats = x.BookedSeats, RemainingSeats = x.TotalSeats - x.BookedSeats, Price = x.Price, Currency = x.Currency, Status = x.Status, IsGuaranteed = x.IsGuaranteed }).ToList(),
            GearByCategory = item.Gears.GroupBy(x => x.Category).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.OrderBy(x => x.DisplayOrder).Select(x => new ExpeditionGearRowViewModel { ItemName = x.ItemName, IsMandatory = x.IsMandatory }).ToList()),
            Reviews = item.Reviews.Where(x => x.IsApproved).Select(x => new ExpeditionReviewRowViewModel { ClientName = x.ClientName, Country = x.Country, Rating = x.Rating, Title = x.Title, Comment = x.Comment, ImagePath = x.ImagePath }).ToList(),
            Faqs = item.Faqs.OrderBy(x => x.DisplayOrder).Select(x => new ExpeditionFaqRowViewModel { Question = x.Question, Answer = x.Answer }).ToList()
        };

        return View(vm);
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

    private static string ToSlug(string value)
    {
        return string.Join('-', value
            .Trim()
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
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
        var whyWithUsItems = (await uow.WhyWithUsService.ListOrderedAsync(publishedOnly: true, ct))
            .Select(x => new WhyWithUsItemViewModel
            {
                Title = x.Title,
                Description = x.Description,
                IconCssClass = x.IconCssClass
            })
            .ToList();

        var whyWithUsHero = await TryGetWhyWithUsHeroAsync(ct);

        var whoWeAreItems = await TryGetWhoWeAreItemsAsync(ct);

        var whoWeAreHero = await TryGetWhoWeAreHeroAsync(ct);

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
            WhyWithUsHeader = whyWithUsHero?.Header ?? "Because we are the best",
            WhyWithUsTitle = whyWithUsHero?.Title ?? "Why with us?",
            WhyWithUsDescription = whyWithUsHero?.Description ??
                "Amongst the crowd of new adventure companies sprouting every day, we are committed to responsible and sustainable tourism and have something of a history, culture, and experience that stands out for the technical infallibility, excellent management, and sincerity in providing services.",
            WhyWithUsBackgroundImagePath = whyWithUsHero?.BackgroundImagePath,
            WhyWithUsItems = whyWithUsItems,
            WhoWeAreHeader = whoWeAreHero?.Header ?? "You Dream, We Plan",
            WhoWeAreTitle = whoWeAreHero?.Title ?? "Who we are?",
            WhoWeAreDescription = whoWeAreHero?.Description ?? "Visit Kailash Treks is a government-registered Nepali trekking and tour operator organizing Kailash Manasarovar Yatra, pilgrimage holidays, Himalayan trekking and nature tours in Nepal, Tibet, India and Bhutan.",
            WhoWeAreBackgroundImagePath = whoWeAreHero?.BackgroundImagePath,
            WhoWeAreItems = whoWeAreItems,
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

    private async Task<WhyWithUsHero?> TryGetWhyWithUsHeroAsync(CancellationToken ct)
    {
        try
        {
            return await uow.WhyWithUsHeroService.GetFirstAsync(asNoTracking: true, ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return null;
        }
    }

    private async Task<List<WhoWeAreItemViewModel>> TryGetWhoWeAreItemsAsync(CancellationToken ct)
    {
        try
        {
            return await uow.WhoWeAreService.Query()
                .AsNoTracking()
                .Where(x => x.IsPublished)
                .OrderBy(x => x.Ordering)
                .ThenBy(x => x.Id)
                .Select(x => new WhoWeAreItemViewModel
                {
                    Title = x.Title,
                    SubDescription = x.SubDescription,
                    Description = x.Description,
                    ImagePath = x.ImagePath,
                    ImageCaption = x.ImageCaption,
                    Images = x.Images
                        .OrderBy(img => img.Ordering)
                        .ThenBy(img => img.Id)
                        .Select(img => new WhoWeAreImageItemViewModel
                        {
                            ImagePath = img.ImagePath,
                            Caption = img.Caption
                        })
                        .ToList()
                })
                .ToListAsync(ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return [];
        }
    }

    private async Task<WhoWeAreHero?> TryGetWhoWeAreHeroAsync(CancellationToken ct)
    {
        try
        {
            return await uow.WhoWeAreHeroService.GetFirstAsync(asNoTracking: true, ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return null;
        }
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
