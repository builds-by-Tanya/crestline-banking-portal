namespace Crestline.Core.DTOs.Support;

public sealed record NextBestActionDto(
    string Title,
    string Rationale,
    string ActionType,
    string Priority
);
