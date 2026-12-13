using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace TravelCleanArch.Web.Areas.Admin.Models;

public sealed class ReviewFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(220)] public string ReviewerName { get; set; } = string.Empty;
    [StringLength(220)] public string? ReviewerRole { get; set; }
    [Required, StringLength(6000)] public string ReviewText { get; set; } = string.Empty;
    [Range(1, 5)] public int Rating { get; set; } = 5;
    [StringLength(220)] public string? SourceName { get; set; }
    [Url, StringLength(500)] public string? SourceUrl { get; set; }
    [DataType(DataType.Date)] public DateTime? ReviewedOnUtc { get; set; }
    public string? ExistingImagePath { get; set; }
    public IFormFile? Image { get; set; }
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
}


public sealed class BlogPostFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(280)] public string Title { get; set; } = string.Empty;
    [StringLength(320)] public string? Slug { get; set; }
    [StringLength(2000)] public string? Summary { get; set; }
    [Required, StringLength(40000)] public string ContentHtml { get; set; } = string.Empty;
    [DataType(DataType.Date)] public DateTime? PublishedOnUtc { get; set; }
    public string? ExistingHeroImagePath { get; set; }
    public IFormFile? HeroImage { get; set; }
    public string? ExistingThumbnailImagePath { get; set; }
    public IFormFile? ThumbnailImage { get; set; }
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; } = true;
}


public sealed class AboutUsHighlightInput
{
    public int? Id { get; set; }
    [StringLength(500)] public string? Text { get; set; }
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public bool Remove { get; set; }
}

public sealed class AboutUsFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(180)] public string Subtitle { get; set; } = "About Our Company";
    [Required, StringLength(280)] public string Title { get; set; } = string.Empty;
    [StringLength(4000)] public string? Description { get; set; }
    [StringLength(50000)] public string? ContentHtml { get; set; }
    [StringLength(120)] public string? BadgeText { get; set; }
    [StringLength(60)] public string? ContactPhone { get; set; }
    [StringLength(80)] public string? ButtonText { get; set; }
    [StringLength(400)] public string? ButtonUrl { get; set; }
    public bool IsPublished { get; set; } = true;

    public string? ExistingPrimaryImagePath { get; set; }
    public string? ExistingSecondaryImagePath { get; set; }
    public IFormFile? PrimaryImage { get; set; }
    public IFormFile? SecondaryImage { get; set; }
    public bool RemovePrimaryImage { get; set; }
    public bool RemoveSecondaryImage { get; set; }

    public List<AboutUsHighlightInput> Highlights { get; set; } = [];
}

public sealed class PrivacyPolicySectionFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(280)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(50000)] public string ContentHtml { get; set; } = string.Empty;
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsContactBlock { get; set; }
    public bool IsPublished { get; set; } = true;
}

public sealed class MasterFaqFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(500)] public string Question { get; set; } = string.Empty;
    [Required, StringLength(4000)] public string Answer { get; set; } = string.Empty;
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
}

public sealed class ServiceTypeFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(250)] public string Name { get; set; } = string.Empty;
    [StringLength(2000)] public string? Description { get; set; }
}


public sealed class ServiceRegionBannerImageInput
{
    public int? ExistingFileDetailId { get; set; }
    public string? ExistingPath { get; set; }
    [StringLength(500)] public string? ShortDescription { get; set; }
    [StringLength(2000)] public string? Description { get; set; }
    public IFormFile? File { get; set; }
    public bool Remove { get; set; }
}

public sealed class ServiceRegionFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(250)] public string Name { get; set; } = string.Empty;
    [StringLength(1000)] public string? Description { get; set; }
    [Range(1, int.MaxValue)] public int ServiceTypeId { get; set; }
    [Required, StringLength(100)] public string Reason { get; set; } = string.Empty;
    [StringLength(100)] public string? SlugURL { get; set; }
    [Range(0, int.MaxValue)] public int Ordering { get; set; }
    public IFormFile? BannerImage { get; set; }
    [StringLength(500)] public string? PrimaryBannerShortDescription { get; set; }
    [StringLength(2000)] public string? PrimaryBannerDescription { get; set; }
    public List<ServiceRegionBannerImageInput> BannerImages { get; set; } = [];
    public IFormFile? DashboardImage { get; set; }
    public string? ExistingBannerImagePath { get; set; }
    public string? ExistingDashboardImagePath { get; set; }
}

public sealed class BannerImageInput
{
    public int? Id { get; set; }
    [StringLength(1000)] public string? SubDescription { get; set; }
    public string? Description { get; set; }
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public string? ExistingImagePath { get; set; }
    public IFormFile? Image { get; set; }
    public bool Remove { get; set; }
}

public sealed class BannerFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(220)] public string Title { get; set; } = string.Empty;
    [StringLength(1000)] public string? SubDescription { get; set; }
    public string? Description { get; set; }
    [Range(0, 999)] public int Ordering { get; set; }
    public bool IsPublished { get; set; } = true;
    public List<BannerImageInput> Images { get; set; } = [];
}
