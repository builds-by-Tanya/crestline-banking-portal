namespace Crestline.Core.DTOs.Profile;

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string AddressLine1,
    string City,
    string State,
    string PostalCode,
    string EmploymentStatus,
    decimal AnnualIncome
);
