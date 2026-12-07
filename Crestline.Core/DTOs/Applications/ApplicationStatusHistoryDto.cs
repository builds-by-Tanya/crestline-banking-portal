namespace Crestline.Core.DTOs.Applications;

public sealed record ApplicationStatusHistoryDto(
    Guid Id,
    string? FromStatus,
    string ToStatus,
    Guid ChangedByUserId,
    string ChangedByRole,
    string? Notes,
    DateTime ChangedAt
);
