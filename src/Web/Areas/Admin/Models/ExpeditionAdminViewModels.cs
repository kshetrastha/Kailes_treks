using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using TravelCleanArch.Domain.Constants;
using TravelCleanArch.Domain.Entities;
using TravelCleanArch.Domain.Enumerations;

namespace TravelCleanArch.Web.Areas.Admin.Models;

public sealed class CostItemInput
{
    public int Id { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public bool IsActive { get; set; } = true;
    [Required] public string Type { get; set; } = "Inclusion";
    public int SortOrder { get; set; }
}

public sealed class FixedDepartureInput
{
    public int Id { get; set; }
    [DataType(DataType.Date)] public DateTime StartDate { get; set; }
    [DataType(DataType.Date)] public DateTime EndDate { get; set; }
    public int ForDays { get; set; }
    public DepartureStatus Status { get; set; } = DepartureStatus.BookingOpen;
    public int? GroupSize { get; set; }
}

public sealed class GearListInput
{
    public int Id { get; set; }
    public string? ExistingPath { get; set; }
    public IFormFile? UploadFile { get; set; }
    public string? ExistingImagePath { get; set; }
    public IFormFile? UploadImage { get; set; }
    public string? ShortDescription { get; set; }
}

public sealed class MapInput
{
    public int Id { get; set; }
    public string? ExistingPath { get; set; }
    public IFormFile? UploadFile { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
}

public sealed class MediaInput
{
    public int Id { get; set; }
    public string? ExistingPath { get; set; }
    public IFormFile? PhotoFile { get; set; }
    public string? VideoUrl { get; set; }
    public string? Caption { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ReviewInput
{
    public int Id { get; set; }
    [Required] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string EmailAddress { get; set; } = string.Empty;
    public string? ExistingPhotoPath { get; set; }
    public IFormFile? UserPhoto { get; set; }
    public string? VideoUrl { get; set; }
    [Range(1, 5)] public int Rating { get; set; } = 5;
    [Required] public string ReviewText { get; set; } = string.Empty;
    public string ModerationStatus { get; set; } = "Pending";
}

public sealed class HighlightInput
{
    public int Id { get; set; }
    [Required] public string Text { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
