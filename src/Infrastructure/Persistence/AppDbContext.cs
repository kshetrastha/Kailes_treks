using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TravelCleanArch.Domain.Entities;
using TravelCleanArch.Domain.Entities.Master;
using TravelCleanArch.Domain.Entities.Media;
using TravelCleanArch.Infrastructure.Identity;

namespace TravelCleanArch.Infrastructure.Persistence;

public sealed class AppDbContext:
    IdentityDbContext<AppUser, AppRole, int>
{
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor? httpContextAccessor = null) : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public DbSet<TrekkingType> TrekkingTypes => Set<TrekkingType>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<ServiceRegion> ServiceRegions => Set<ServiceRegion>();
    public DbSet<FileDetail> FileDetails => Set<FileDetail>();
    public DbSet<FileMapping> FileMappings => Set<FileMapping>();

    public DbSet<TrekkingTypeImage> TrekkingTypeImages => Set<TrekkingTypeImage>();

    public DbSet<Trekking> Trekking => Set<Trekking>();
    public DbSet<TrekkingItinerary> TrekkingItineraries => Set<TrekkingItinerary>();
    public DbSet<TrekkingItineraryDay> TrekkingItineraryDays => Set<TrekkingItineraryDay>();
    public DbSet<TrekkingFaq> TrekkingFaqs => Set<TrekkingFaq>();
    public DbSet<TrekkingMedia> TrekkingMedia => Set<TrekkingMedia>();
    public DbSet<TrekkingMap> TrekkingMaps => Set<TrekkingMap>();
    public DbSet<TrekkingCostItem> TrekkingCostItems => Set<TrekkingCostItem>();
    public DbSet<TrekkingFixedDeparture> TrekkingFixedDepartures => Set<TrekkingFixedDeparture>();
    public DbSet<TrekkingGearList> TrekkingGearLists => Set<TrekkingGearList>();
    public DbSet<TrekkingHighlight> TrekkingHighlights => Set<TrekkingHighlight>();
    public DbSet<TrekkingReview> TrekkingReviews => Set<TrekkingReview>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<PrivacyPolicySection> PrivacyPolicySections => Set<PrivacyPolicySection>();
    public DbSet<AboutUsPage> AboutUsPages => Set<AboutUsPage>();
    public DbSet<AboutUsHighlight> AboutUsHighlights => Set<AboutUsHighlight>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<BannerImage> BannerImages => Set<BannerImage>();
    public DbSet<MasterFaq> MasterFaqs => Set<MasterFaq>();
    public DbSet<MapDestination> MapDestinations => Set<MapDestination>();
    public DbSet<MapDestinationImage> MapDestinationImages => Set<MapDestinationImage>();
    public DbSet<NewsletterSubscription> NewsletterSubscriptions => Set<NewsletterSubscription>();
    public DbSet<TrekkingInquiry> TrekkingInquiries => Set<TrekkingInquiry>();
    public DbSet<KailashYatraPackage> KailashYatraPackages => Set<KailashYatraPackage>();
    public DbSet<KailashBooking> KailashBookings => Set<KailashBooking>();
    public DbSet<PackageBooking> PackageBookings => Set<PackageBooking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(b =>
        {
            b.Property(x => x.FullName).HasMaxLength(200);
        });

        builder.Entity<PackageBooking>(b =>
        {
            b.HasIndex(x => x.Reference).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.SubmittedAtUtc);
            b.Property(x => x.Reference).HasMaxLength(32);
            b.HasOne(x => x.Trekking)
                .WithMany()
                .HasForeignKey(x => x.TrekkingId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        //ConfigureTrekking(builder);
        //ConfigureCompanyPages(builder);


        builder.Entity<MapDestination>(b =>
        {
            b.ToTable("map_destinations");
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.ShortDescription).HasMaxLength(600).IsRequired();
            b.Property(x => x.Description).HasColumnType("text").IsRequired();
            b.Property(x => x.HeroImagePath).HasMaxLength(500);
            b.HasIndex(x => new { x.IsPublished, x.Ordering });
            b.HasMany(x => x.Images)
                .WithOne(x => x.MapDestination)
                .HasForeignKey(x => x.MapDestinationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MapDestinationImage>(b =>
        {
            b.ToTable("map_destination_images");
            b.Property(x => x.ImagePath).HasMaxLength(500).IsRequired();
            b.Property(x => x.Caption).HasMaxLength(500);
            b.HasIndex(x => new { x.MapDestinationId, x.SortOrder });
        });

        builder.Entity<NewsletterSubscription>(b =>
        {
            b.ToTable("newsletter_subscriptions");
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.Property(x => x.SourcePage).HasMaxLength(500);
            b.Property(x => x.IpAddress).HasMaxLength(64);
            b.HasIndex(x => x.Email).IsUnique();
            b.HasIndex(x => x.SubscribedAtUtc);
        });

        builder.Entity<TrekkingInquiry>(b =>
        {
            b.ToTable("trekking_inquiries");
            b.Property(x => x.FullName).HasMaxLength(220).IsRequired();
            b.Property(x => x.EmailAddress).HasMaxLength(320).IsRequired();
            b.Property(x => x.Comment).HasMaxLength(4000).IsRequired();
            b.Property(x => x.SourcePage).HasMaxLength(500);
            b.Property(x => x.IpAddress).HasMaxLength(64);
            b.HasIndex(x => x.SubmittedAtUtc);
            b.HasIndex(x => x.TrekkingId);
            b.HasOne(x => x.Trekking)
                .WithMany()
                .HasForeignKey(x => x.TrekkingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Banner>(b =>
        {
            b.ToTable("company_banners");
            b.Property(x => x.Title).HasMaxLength(220).IsRequired();
            b.Property(x => x.SubDescription).HasMaxLength(1000);
            b.Property(x => x.Description).HasColumnType("text");
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsPublished);
            b.HasMany(x => x.Images).WithOne(x => x.Banner).HasForeignKey(x => x.BannerId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MasterFaq>(b =>
        {
            b.ToTable("master_faqs");
            b.Property(x => x.Question).HasMaxLength(500).IsRequired();
            b.Property(x => x.Answer).HasColumnType("text").IsRequired();
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsPublished);
        });

        builder.Entity<BannerImage>(b =>
        {
            b.ToTable("company_banner_images");
            b.Property(x => x.ImagePath).HasMaxLength(500).IsRequired();
            b.Property(x => x.SubDescription).HasMaxLength(1000);
            b.Property(x => x.Description).HasColumnType("text");
            b.HasIndex(x => x.BannerId);
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsPublished);
        });

        builder.Entity<KailashYatraPackage>(b =>
        {
            b.ToTable("kailash_yatra_packages");
            b.Property(x => x.Name).HasMaxLength(300).IsRequired();
            b.Property(x => x.AvailableMonths).HasMaxLength(50);
            b.Property(x => x.FullMoonMonths).HasMaxLength(50);
            b.Property(x => x.Price).HasColumnType("numeric(12,2)");
            b.HasIndex(x => x.Ordering);
            b.HasMany(x => x.Bookings).WithOne(x => x.Package).HasForeignKey(x => x.PackageId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<KailashBooking>(b =>
        {
            b.ToTable("kailash_bookings");
            b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            b.Property(x => x.GivenName).HasMaxLength(100).IsRequired();
            b.Property(x => x.MiddleName).HasMaxLength(100);
            b.Property(x => x.Gender).HasMaxLength(20).IsRequired();
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.Property(x => x.Nationality).HasMaxLength(100).IsRequired();
            b.Property(x => x.TelCountryCode).HasMaxLength(20);
            b.Property(x => x.TelAreaCode).HasMaxLength(20);
            b.Property(x => x.TelNumber).HasMaxLength(30);
            b.Property(x => x.MobileNumber).HasMaxLength(30);
            b.Property(x => x.Occupation).HasMaxLength(100);
            b.Property(x => x.Address).HasMaxLength(300);
            b.Property(x => x.City).HasMaxLength(100);
            b.Property(x => x.PostalCode).HasMaxLength(20);
            b.Property(x => x.Country).HasMaxLength(100);
            b.Property(x => x.PassportNumber).HasMaxLength(50).IsRequired();
            b.Property(x => x.PlaceOfIssue).HasMaxLength(100).IsRequired();
            b.Property(x => x.Insurance).HasMaxLength(300);
            b.Property(x => x.EmergencyName).HasMaxLength(200).IsRequired();
            b.Property(x => x.EmergencyRelationship).HasMaxLength(100).IsRequired();
            b.Property(x => x.EmergencyTelCountryCode).HasMaxLength(20);
            b.Property(x => x.EmergencyTelAreaCode).HasMaxLength(20);
            b.Property(x => x.EmergencyTelNumber).HasMaxLength(30);
            b.Property(x => x.EmergencyMobile).HasMaxLength(30);
            b.Property(x => x.HealthDeclaration).HasColumnType("text");
            b.Property(x => x.OtherHealthConcerns).HasColumnType("text");
            b.Property(x => x.SpecialRequests).HasColumnType("text");
            b.Property(x => x.BookingAmount).HasColumnType("numeric(12,2)");
            b.Property(x => x.IpAddress).HasMaxLength(64);
            b.HasIndex(x => x.SubmittedAtUtc);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.Email);
        });
    }

    private static void ConfigureTrekking(ModelBuilder builder)
    {
        builder.Entity<TrekkingType>(b =>
        {
            b.ToTable("trekking_types");
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.ShortDescription).HasMaxLength(600).IsRequired();
            b.Property(x => x.Description).HasMaxLength(4000);
            b.Property(x => x.ImagePath).HasMaxLength(500);
            b.HasMany(x => x.Images).WithOne(x => x.TrekkingType).HasForeignKey(x => x.TrekkingTypeId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.TrekkingItems).WithOne(x => x.TrekkingType).HasForeignKey(x => x.TrekkingTypeId).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsPublished);
        });

        builder.Entity<TrekkingTypeImage>(b =>
        {
            b.ToTable("trekking_type_images");
            b.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
            b.Property(x => x.AltText).HasMaxLength(200);
            b.HasIndex(x => x.TrekkingTypeId);
            b.HasIndex(x => new { x.TrekkingTypeId, x.SortOrder });
        });

        builder.Entity<Trekking>(b =>
        {
            b.ToTable("trekking");
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(220).IsRequired();
            b.Property(x => x.ShortDescription).HasMaxLength(600).IsRequired();
            b.Property(x => x.Destination).HasMaxLength(200).IsRequired();
            b.Property(x => x.Price).HasColumnType("numeric(12,2)");
            b.Property(x => x.SummitBonusUsd).HasColumnType("numeric(12,2)");
            b.Property(x => x.ExpeditionStyle).HasMaxLength(120);
            b.Property(x => x.PeakName).HasMaxLength(160);
            b.Property(x => x.OverviewDuration).HasMaxLength(100);
            b.Property(x => x.Route).HasMaxLength(160);
            b.Property(x => x.Rank).HasMaxLength(80);
            b.Property(x => x.WeatherReport).HasMaxLength(500);
            b.Property(x => x.Range).HasMaxLength(150);
            b.Property(x => x.WalkingPerDay).HasMaxLength(120);
            b.Property(x => x.Accommodation).HasMaxLength(200);
            b.Property(x => x.GroupSizeText).HasMaxLength(80);
            b.Property(x => x.Latitude).HasColumnType("numeric(10,6)");
            b.Property(x => x.Longitude).HasColumnType("numeric(10,6)");

            b.HasIndex(x => x.Slug).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.Destination);
            b.HasIndex(x => x.Featured);

            b.HasMany(x => x.Faqs).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.MediaItems).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Itineraries).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Maps).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.CostItems).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.FixedDepartures).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.GearLists).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Highlights).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Reviews).WithOne(x => x.Trekking).HasForeignKey(x => x.TrekkingId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TrekkingFaq>(b =>
        {
            b.ToTable("trekking_faqs");
            b.Property(x => x.Question).HasMaxLength(400).IsRequired();
            b.Property(x => x.Answer).HasMaxLength(4000).IsRequired();
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.Ordering });
        });

        builder.Entity<TrekkingMedia>(b =>
        {
            b.ToTable("trekking_media");
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.MediaType).HasMaxLength(50).IsRequired();
            b.Property(x => x.FilePath).HasMaxLength(500);
            b.Property(x => x.VideoUrl).HasMaxLength(500);
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.Ordering });
        });

        builder.Entity<TrekkingItinerary>(b =>
        {
            b.ToTable("trekking_itineraries");
            b.Property(x => x.SeasonTitle).HasMaxLength(200).IsRequired();
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.SortOrder });
            b.HasMany(x => x.Days).WithOne(x => x.TrekkingItinerary).HasForeignKey(x => x.TrekkingItineraryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TrekkingItineraryDay>(b =>
        {
            b.ToTable("trekking_itinerary_days");
            b.Property(x => x.ShortDescription).HasMaxLength(500);
            b.Property(x => x.Meals).HasMaxLength(200);
            b.Property(x => x.AccommodationType).HasMaxLength(200);
            b.HasIndex(x => x.TrekkingItineraryId);
            b.HasIndex(x => new { x.TrekkingItineraryId, x.DayNumber }).IsUnique();
        });

        builder.Entity<TrekkingMap>(b =>
        {
            b.ToTable("trekking_maps");
            b.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
            b.Property(x => x.Title).HasMaxLength(300);
            b.HasIndex(x => x.TrekkingId);
        });

        builder.Entity<TrekkingCostItem>(b =>
        {
            b.ToTable("trekking_cost_items");
            b.Property(x => x.Title).HasMaxLength(300).IsRequired();
            b.Property(x => x.ShortDescription).HasMaxLength(1000);
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.Type, x.SortOrder });
        });

        builder.Entity<TrekkingFixedDeparture>(b =>
        {
            b.ToTable("trekking_fixed_departures");
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.StartDate });
        });

        builder.Entity<TrekkingGearList>(b =>
        {
            b.ToTable("trekking_gear_lists");
            b.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
            b.Property(x => x.ImagePath).HasMaxLength(500);
            b.HasIndex(x => x.TrekkingId);
        });

        builder.Entity<TrekkingHighlight>(b =>
        {
            b.ToTable("trekking_highlights");
            b.Property(x => x.Text).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.SortOrder });
        });

        builder.Entity<TrekkingReview>(b =>
        {
            b.ToTable("trekking_reviews");
            b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            b.Property(x => x.EmailAddress).HasMaxLength(320).IsRequired();
            b.Property(x => x.UserPhotoPath).HasMaxLength(500);
            b.Property(x => x.VideoUrl).HasMaxLength(500);
            b.Property(x => x.ReviewText).HasMaxLength(4000).IsRequired();
            b.HasIndex(x => x.TrekkingId);
            b.HasIndex(x => new { x.TrekkingId, x.ModerationStatus });
        });
    }



    private static void ConfigureCompanyPages(ModelBuilder builder)
    {


        builder.Entity<BlogPost>(b =>
        {
            b.ToTable("company_blog_posts");
            b.Property(x => x.Title).HasMaxLength(280).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(320).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(2000);
            b.Property(x => x.ContentHtml).HasMaxLength(40000).IsRequired();
            b.Property(x => x.HeroImagePath).HasMaxLength(500);
            b.Property(x => x.ThumbnailImagePath).HasMaxLength(500);
            b.HasIndex(x => x.Slug).IsUnique();
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsFeatured);
            b.HasIndex(x => x.IsPublished);
        });
        builder.Entity<Review>(b =>
        {
            b.ToTable("company_reviews");
            b.Property(x => x.ReviewerName).HasMaxLength(220).IsRequired();
            b.Property(x => x.ReviewerRole).HasMaxLength(220);
            b.Property(x => x.ReviewText).HasMaxLength(6000).IsRequired();
            b.Property(x => x.ReviewerImagePath).HasMaxLength(500);
            b.Property(x => x.SourceName).HasMaxLength(220);
            b.Property(x => x.SourceUrl).HasMaxLength(500);
            b.HasIndex(x => x.Ordering);
            b.HasIndex(x => x.IsPublished);
        });
    }

}
