namespace Crestline.Core.DTOs.Auth;

public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string Role,
    string FirstName,
    string LastName,
    bool IsActive,
    DateTimeOffset CreatedAt
);
