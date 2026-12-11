using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Crestline.Infrastructure.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace Crestline.Tests;

public sealed class EmailDomainValidatorTests
{
    private sealed class StubDomainDnsChecker(Func<string, bool> predicate) : IDomainDnsChecker
    {
        public Task<bool> DomainResolvesAsync(string domain, CancellationToken cancellationToken = default) =>
            Task.FromResult(predicate(domain));
    }

    private static EmailDomainValidator CreateValidator(
        string[]? staffAllowed = null,
        string[]? customerAllowed = null,
        bool verifyDns = true,
        Func<string, bool>? dnsPredicate = null)
    {
        var opts = new EmailPolicyOptions
        {
            VerifyDomainDns = verifyDns
        };
        if (staffAllowed is not null)
        {
            opts.StaffAllowedDomains = staffAllowed;
        }
        if (customerAllowed is not null)
        {
            opts.CustomerAllowedDomains = customerAllowed;
        }

        var checker = new StubDomainDnsChecker(dnsPredicate ?? (_ => true));
        return new EmailDomainValidator(Options.Create(opts), checker);
    }

    [Theory]
    [InlineData("user@gmail.com", "user@gmail.com")]
    [InlineData("name@yahoo.co.in", "name@yahoo.co.in")]
    [InlineData("person@outlook.com", "person@outlook.com")]
    [InlineData("dev@icloud.com", "dev@icloud.com")]
    [InlineData("aman@rediffmail.com", "aman@rediffmail.com")]
    [InlineData("rohan@meridianlogistics.in", "rohan@meridianlogistics.in")]
    [InlineData("PRIYA@INFOSYS.COM", "priya@infosys.com")]
    [InlineData("  director@nic.in  ", "director@nic.in")]
    public async Task ValidateCustomerEmail_PersonalAndOfficialDomains_SucceedAndNormalize(
        string input,
        string expectedNormalized)
    {
        var validator = CreateValidator();

        var result = await validator.ValidateCustomerEmailAsync(input);

        Assert.True(result.IsValid);
        Assert.Equal(expectedNormalized, result.NormalizedEmail);
        Assert.Null(result.ErrorMessage);
    }

    [Theory]
    [InlineData("abc@mailinator.com")]
    [InlineData("temp@yopmail.com")]
    [InlineData("x@sub.tempmail.com")]
    [InlineData("probe@mail.mailinator.com")]
    [InlineData("user@example.com")]
    [InlineData("a@test.com")]
    [InlineData("qa@fake.com")]
    [InlineData("nobody@invalid.com")]
    public async Task ValidateCustomerEmail_DisposableAndPlaceholderDomains_Rejected(string input)
    {
        var validator = CreateValidator();

        var result = await validator.ValidateCustomerEmailAsync(input);

        Assert.False(result.IsValid);
        Assert.Equal(EmailDomainValidator.DisposableOrFakeDomainError, result.ErrorMessage);
    }

    [Theory]
    [InlineData("user@notarealdomain999.xyz")]
    [InlineData("john@asdkjhasd.com")]
    [InlineData("user@notarealbank123.in")]
    public async Task ValidateCustomerEmail_UnresolvableDnsDomain_Rejected(string input)
    {
        var validator = CreateValidator(dnsPredicate: domain =>
            domain is "gmail.com" or "meridianlogistics.in");

        var result = await validator.ValidateCustomerEmailAsync(input);

        Assert.False(result.IsValid);
        Assert.Equal(EmailDomainValidator.UnverifiedDomainError, result.ErrorMessage);
    }

    [Fact]
    public void ValidateStaffEmail_AllowsOnlyCrestlineBankIn()
    {
        var validator = CreateValidator();

        var valid = validator.ValidateStaffEmail("admin@crestlinebank.in");
        var wrongCorp = validator.ValidateStaffEmail("admin@meridianlogistics.in");
        var wrongPersonal = validator.ValidateStaffEmail("admin@gmail.com");

        Assert.True(valid.IsValid);
        Assert.False(wrongCorp.IsValid);
        Assert.Equal(EmailDomainValidator.StaffEmailPolicyError, wrongCorp.ErrorMessage);
        Assert.False(wrongPersonal.IsValid);
        Assert.Equal(EmailDomainValidator.StaffEmailPolicyError, wrongPersonal.ErrorMessage);
    }

    [Fact]
    public async Task ValidateCustomerEmail_WhenAllowlistPopulated_AllowsOnlyConfiguredDomains()
    {
        var validator = CreateValidator(customerAllowed: ["meridianlogistics.in", "kaveriinfra.in"]);

        Assert.True((await validator.ValidateCustomerEmailAsync("rohan@meridianlogistics.in")).IsValid);
        Assert.True((await validator.ValidateCustomerEmailAsync("ananya@kaveriinfra.in")).IsValid);
        Assert.False((await validator.ValidateCustomerEmailAsync("priya@infosys.com")).IsValid);
        Assert.False((await validator.ValidateCustomerEmailAsync("user@gmail.com")).IsValid);
    }
}
