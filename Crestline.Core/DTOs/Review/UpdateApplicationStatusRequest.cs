namespace Crestline.Core.DTOs.Review;

public sealed record UpdateApplicationStatusRequest(
    string Status,
    string? Notes
);
