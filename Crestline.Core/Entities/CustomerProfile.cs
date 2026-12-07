using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class CustomerProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string AddressLine1 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string EmploymentStatus { get; set; } = string.Empty;
    public decimal AnnualIncome { get; set; }
    public KycStatus KycStatus { get; set; } = KycStatus.NotSubmitted;
    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
