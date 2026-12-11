using Crestline.Core.Options;
using Crestline.Infrastructure.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace Crestline.Tests;

public sealed class EmailDomainValidatorTests
{
    private static EmailDomainValidator CreateValidator(
        string[]? staffAllowed = null,
        string[]? customerAllowed = null)
    {
        var opts = new EmailPolicyOptions();
        if (staffAllowed is not null)
        {
            opts.StaffAllowedDomains = staffAllowed;
        }
        if (customerAllowed is not null)
        {
            opts.CustomerAllowedDomains = customerAllowed;
        }
        return new EmailDomainValidator(Options.Create(opts));
    }

    [Theory]
    [InlineData("rohan@meridianlogistics.in", "rohan@meridianlogistics.in")]
    [InlineData("PRIYA@INFOSYS.COM", "priya@infosys.com")]
    [InlineData("  director@nic.in  ", "director@nic.in")]
    public void ValidateCustomerEmail_OfficialDomain_SucceedsAndNormalizes(
        string input,
        string expectedNormalized)
    {
        var validator = CreateValidator();

        var result = validator.ValidateCustomerEmail(input);

        Assert.True(result.IsValid);
        Assert.Equal(expectedNormalized, result.NormalizedEmail);
        Assert.Null(result.ErrorMessage);
    }

    [Theory]
    [InlineData("user@gmail.com")]
    [InlineData("user@GMAIL.COM")]
    [InlineData("test@yahoo.co.in")]
    [InlineData("name@outlook.com")]
    [InlineData("person@rediffmail.com")]
    [InlineData("dev@icloud.com")]
    public void ValidateCustomerEmail_PersonalProviders_Rejected(string input)
    {
        var validator = CreateValidator();

        var result = validator.ValidateCustomerEmail(input);

        Assert.False(result.IsValid);
        Assert.Equal(EmailDomainValidator.CustomerEmailPolicyError, result.ErrorMessage);
    }

    [Theory]
    [InlineData("abc@mailinator.com")]
    [InlineData("temp@yopmail.com")]
    [InlineData("x@sub.tempmail.com")]
    [InlineData("probe@mail.mailinator.com")]
    public void ValidateCustomerEmail_DisposableDomainsAndSubdomains_Rejected(string input)
    {
        var validator = CreateValidator();

        var result = validator.ValidateCustomerEmail(input);

        Assert.False(result.IsValid);
        Assert.Equal(EmailDomainValidator.CustomerEmailPolicyError, result.ErrorMessage);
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
    public void ValidateCustomerEmail_WhenAllowlistPopulated_AllowsOnlyConfiguredDomains()
    {
        var validator = CreateValidator(customerAllowed: ["meridianlogistics.in", "kaveriinfra.in"]);

        Assert.True(validator.ValidateCustomerEmail("rohan@meridianlogistics.in").IsValid);
        Assert.True(validator.ValidateCustomerEmail("ananya@kaveriinfra.in").IsValid);
        Assert.False(validator.ValidateCustomerEmail("priya@infosys.com").IsValid);
        Assert.False(validator.ValidateCustomerEmail("user@gmail.com").IsValid);
    }
}
