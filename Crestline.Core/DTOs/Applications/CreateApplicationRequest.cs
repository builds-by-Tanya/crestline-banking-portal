namespace Crestline.Core.DTOs.Applications;

public sealed record CreateApplicationRequest(
    Guid BankingProductId,
    decimal? RequestedAmount,
    string? Purpose
);
