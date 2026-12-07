namespace Crestline.Core.DTOs.Profile;

public sealed record CustomerProfileDto(
    Guid Id,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string PhoneNumber,
    DateOnly? DateOfBirth,
    string AddressLine1,
    string City,
    string State,
    string PostalCode,
    string EmploymentStatus,
    decimal AnnualIncome,
    string KycStatus,
    DateTimeOffset UpdatedAt
);
