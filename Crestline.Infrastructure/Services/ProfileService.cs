using System.Text.RegularExpressions;
using Crestline.Core.DTOs.Profile;
using Crestline.Core.Entities;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed partial class ProfileService(AppDbContext dbContext) : IProfileService
{
    [GeneratedRegex(@"^\+?[0-9\s\-\(\)]{10,20}$")]
    private static partial Regex PhonePattern();

    public async Task<CustomerProfileDto> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.CustomerProfiles
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
            throw new NotFoundException("Customer profile was not found.");

        return ToDto(profile);
    }

    public async Task<CustomerProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        var firstName = (request.FirstName ?? string.Empty).Trim();
        var lastName = (request.LastName ?? string.Empty).Trim();
        var phone = (request.PhoneNumber ?? string.Empty).Trim();
        var addressLine1 = (request.AddressLine1 ?? string.Empty).Trim();
        var city = (request.City ?? string.Empty).Trim();
        var state = (request.State ?? string.Empty).Trim();
        var postalCode = (request.PostalCode ?? string.Empty).Trim();
        var employmentStatus = (request.EmploymentStatus ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(firstName))
            errors["FirstName"] = ["First name is required."];

        if (string.IsNullOrWhiteSpace(lastName))
            errors["LastName"] = ["Last name is required."];

        if (!PhonePattern().IsMatch(phone) || phone.Count(char.IsDigit) is < 10 or > 15)
            errors["PhoneNumber"] = ["Enter a valid phone number with 10 to 15 digits."];

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.DateOfBirth > today.AddYears(-18))
            errors["DateOfBirth"] = ["Applicant must be at least 18 years old."];

        if (string.IsNullOrWhiteSpace(addressLine1))
            errors["AddressLine1"] = ["Street address is required."];

        if (string.IsNullOrWhiteSpace(city))
            errors["City"] = ["City is required."];

        if (string.IsNullOrWhiteSpace(state))
            errors["State"] = ["State or province is required."];

        if (string.IsNullOrWhiteSpace(postalCode))
            errors["PostalCode"] = ["Postal code is required."];

        if (string.IsNullOrWhiteSpace(employmentStatus))
            errors["EmploymentStatus"] = ["Employment status is required."];

        if (request.AnnualIncome < 0)
            errors["AnnualIncome"] = ["Annual income (INR) cannot be negative."];
        else if (request.AnnualIncome > 1_000_000_000m)
            errors["AnnualIncome"] = ["Annual income exceeds the supported INR threshold."];

        if (errors.Count > 0)
            throw new DomainValidationException("Profile validation failed.", errors);

        var profile = await dbContext.CustomerProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
            throw new NotFoundException("Customer profile was not found.");

        profile.FirstName = firstName;
        profile.LastName = lastName;
        profile.PhoneNumber = phone;
        profile.DateOfBirth = request.DateOfBirth;
        profile.AddressLine1 = addressLine1;
        profile.City = city;
        profile.State = state;
        profile.PostalCode = postalCode;
        profile.EmploymentStatus = employmentStatus;
        profile.AnnualIncome = decimal.Round(request.AnnualIncome, 2);
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(profile);
    }

    private static CustomerProfileDto ToDto(CustomerProfile profile) =>
        new(
            profile.Id,
            profile.UserId,
            profile.User.Email,
            profile.FirstName,
            profile.LastName,
            profile.PhoneNumber,
            profile.DateOfBirth,
            profile.AddressLine1,
            profile.City,
            profile.State,
            profile.PostalCode,
            profile.EmploymentStatus,
            profile.AnnualIncome,
            profile.KycStatus.ToString(),
            profile.UpdatedAt);
}
