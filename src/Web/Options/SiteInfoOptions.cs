namespace TravelCleanArch.Web.Options;

/// <summary>
/// Company contact details shown in the header, footer, contact page and WhatsApp button.
/// Configured in appsettings under "SiteInfo" so they can be changed without touching views.
/// </summary>
public sealed class SiteInfoOptions
{
    public const string SectionName = "SiteInfo";

    public string CompanyName { get; set; } = "Visit Kailash Treks Pvt. Ltd.";
    public string Address { get; set; } = "Kathmandu-26, Nepal";
    public string? Landline { get; set; }
    public List<ContactPhone> Mobiles { get; set; } = [];

    /// <summary>Address that receives inquiries and is shown publicly.</summary>
    public string InquiryEmail { get; set; } = string.Empty;

    /// <summary>WhatsApp number in international format without "+" (used for wa.me links).</summary>
    public string? WhatsAppNumber { get; set; }

    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TwitterUrl { get; set; }
    public string? YouTubeUrl { get; set; }

    public ContactPhone? PrimaryMobile => Mobiles.FirstOrDefault();

    public static string TelHref(string? number) =>
        "tel:" + new string((number ?? string.Empty).Where(c => char.IsDigit(c) || c == '+').ToArray());

    public string WhatsAppHref => $"https://wa.me/{WhatsAppNumber}";
}

public sealed class ContactPhone
{
    public string? Name { get; set; }
    public string Number { get; set; } = string.Empty;
}
