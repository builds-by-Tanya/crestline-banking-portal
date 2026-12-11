namespace Crestline.Core.Options;

public sealed class EmailPolicyOptions
{
    public const string SectionName = "Auth:EmailPolicy";

    public string[] StaffAllowedDomains { get; set; } = ["crestlinebank.in"];

    public string[] CustomerAllowedDomains { get; set; } = [];

    public bool VerifyDomainDns { get; set; } = true;

    public string[] BlockedDisposableAndFakeDomains { get; set; } =
    [
        "example.com", "example.org", "example.net", "test.com", "test.in",
        "fake.com", "invalid.com", "localhost", "domain.com",
        "mailinator.com", "yopmail.com", "tempmail.com", "temp-mail.org",
        "10minutemail.com", "guerrillamail.com", "guerrillamailblock.com",
        "sharklasers.com", "trashmail.com", "dispostable.com",
        "fakeinbox.com", "getnada.com", "throwawaymail.com", "mohmal.com"
    ];
}
