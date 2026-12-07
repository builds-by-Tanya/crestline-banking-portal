namespace Crestline.Core.DTOs.Auth;

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserSummaryDto User
);
