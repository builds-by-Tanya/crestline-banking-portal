using System.Net.Mail;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.Extensions.Options;

namespace Crestline.Infrastructure.Services;

public sealed class EmailDomainValidator(
    IOptions<EmailPolicyOptions> options,
    IDomainDnsChecker dnsChecker) : IEmailDomainValidator
{
    public const string DisposableOrFakeDomainError =
        "Disposable, temporary, or placeholder email addresses are not allowed. Please use a valid personal or official email.";

    public const string UnverifiedDomainError =
        "This email domain could not be verified. Please enter a valid personal or official email address.";

    public const string StaffEmailPolicyError =
        "Staff portal access requires an official @crestlinebank.in email address.";

    private readonly EmailPolicyOptions _options = options.Value;

    public async Task<EmailValidationResult> ValidateCustomerEmailAsync(
        string? email,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeAndExtractDomain(email, out var normalizedEmail, out var domain))
        {
            return new EmailValidationResult(false, normalizedEmail, "Enter a valid personal or official email address.");
        }

        if (IsBlockedDomain(domain))
        {
            return new EmailValidationResult(false, normalizedEmail, DisposableOrFakeDomainError);
        }

        var allowedCustomers = NormalizeDomainList(_options.CustomerAllowedDomains);
        if (allowedCustomers.Count > 0 && !MatchesAnyDomain(domain, allowedCustomers))
        {
            return new EmailValidationResult(false, normalizedEmail, DisposableOrFakeDomainError);
        }

        if (_options.VerifyDomainDns)
        {
            var resolves = await dnsChecker.DomainResolvesAsync(domain, cancellationToken);
            if (!resolves)
            {
                return new EmailValidationResult(false, normalizedEmail, UnverifiedDomainError);
            }
        }

        return new EmailValidationResult(true, normalizedEmail, null);
    }

    public EmailValidationResult ValidateStaffEmail(string? email)
    {
        if (!TryNormalizeAndExtractDomain(email, out var normalizedEmail, out var domain))
        {
            return new EmailValidationResult(false, normalizedEmail, StaffEmailPolicyError);
        }

        var allowedStaff = NormalizeDomainList(_options.StaffAllowedDomains);
        if (allowedStaff.Count == 0)
        {
            allowedStaff.Add("crestlinebank.in");
        }

        var isAllowed = allowedStaff.Any(allowed =>
            string.Equals(domain, allowed, StringComparison.OrdinalIgnoreCase));

        return isAllowed
            ? new EmailValidationResult(true, normalizedEmail, null)
            : new EmailValidationResult(false, normalizedEmail, StaffEmailPolicyError);
    }

    private bool IsBlockedDomain(string domain)
    {
        var blocked = NormalizeDomainList(_options.BlockedDisposableAndFakeDomains);
        return MatchesAnyDomain(domain, blocked);
    }

    private static List<string> NormalizeDomainList(IEnumerable<string>? domains) =>
        (domains ?? [])
            .Select(d => (d ?? string.Empty).Trim().TrimStart('.').ToLowerInvariant())
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static bool MatchesAnyDomain(string domain, IReadOnlyCollection<string> targets) =>
        targets.Any(target =>
            string.Equals(domain, target, StringComparison.OrdinalIgnoreCase) ||
            domain.EndsWith($".{target}", StringComparison.OrdinalIgnoreCase));

    private static bool TryNormalizeAndExtractDomain(
        string? rawEmail,
        out string normalizedEmail,
        out string domain)
    {
        normalizedEmail = (rawEmail ?? string.Empty).Trim().ToLowerInvariant();
        domain = string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedEmail) || normalizedEmail.Contains(' '))
            return false;

        var atIndex = normalizedEmail.IndexOf('@');
        if (atIndex <= 0 || atIndex != normalizedEmail.LastIndexOf('@'))
            return false;

        try
        {
            var addr = new MailAddress(normalizedEmail);
            if (!string.Equals(addr.Address, normalizedEmail, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        catch
        {
            return false;
        }

        domain = normalizedEmail[(atIndex + 1)..];
        if (string.IsNullOrWhiteSpace(domain) ||
            domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        var labels = domain.Split('.');
        if (labels.Length < 2 || labels.Any(l => l.Length == 0))
            return false;

        var tld = labels[^1];
        if (tld.Length < 2 || !tld.All(char.IsLetter))
            return false;

        return true;
    }
}
