namespace Crestline.Core.DTOs.Auth;

public sealed record LoginRequest(
    string Email,
    string Password,
    bool RequireStaffDomain = false
);
