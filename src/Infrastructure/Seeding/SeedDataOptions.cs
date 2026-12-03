namespace TravelCleanArch.Infrastructure.Seeding;

/// <summary>
/// Controls the static content import from <c>SeedData/visitkailashtreks.json</c>
/// (generated from the v1 website by <c>tools/site-import/build_seed.py</c>).
/// Every flag is "add if missing": when a flag is true, rows that do not exist yet are inserted;
/// existing rows (matched by slug / name / title) are never modified, so admin edits are kept.
/// When a flag is false that section is skipped entirely.
/// </summary>
public sealed class SeedDataOptions
{
    public const string SectionName = "SeedData";

    /// <summary>Master switch. When false nothing is imported.</summary>
    public bool Enabled { get; set; }

    /// <summary>JSON file, absolute or relative to the web project's content root.</summary>
    public string FilePath { get; set; } = "SeedData/visitkailashtreks.json";

    /// <summary>Filled in at start-up from the host environment.</summary>
    public string? ContentRootPath { get; set; }

    public bool TrekkingTypes { get; set; } = true;
    public bool Packages { get; set; } = true;
    public bool Destinations { get; set; } = true;
    public bool KailashYatraPackages { get; set; } = true;
    public bool Reviews { get; set; } = true;
    public bool Team { get; set; } = true;
    public bool BlogPosts { get; set; } = true;
    public bool WhyWithUs { get; set; } = true;
    public bool WhoWeAre { get; set; } = true;
    public bool Certificates { get; set; } = true;
    public bool Banners { get; set; } = true;
}
