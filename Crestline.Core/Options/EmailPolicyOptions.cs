namespace Crestline.Core.Options;

public sealed class EmailPolicyOptions
{
    public const string SectionName = "Auth:EmailPolicy";

    public string[] StaffAllowedDomains { get; set; } = ["crestlinebank.in"];

    public string[] CustomerAllowedDomains { get; set; } = [];

    public string[] BlockedFreeAndDisposableDomains { get; set; } =
    [
        "gmail.com", "googlemail.com", "yahoo.com", "yahoo.in", "yahoo.co.in",
        "outlook.com", "hotmail.com", "hotmail.co.in", "live.com", "live.in", "msn.com",
        "icloud.com", "me.com", "mac.com", "aol.com", "rediffmail.com",
        "proton.me", "protonmail.com", "zoho.com", "zohomail.in", "gmx.com",
        "yandex.com", "mail.com", "fastmail.com",
        "mailinator.com", "yopmail.com", "tempmail.com", "10minutemail.com",
        "guerrillamail.com", "sharklasers.com", "trashmail.com", "dispostable.com", "fakeinbox.com"
    ];
}
