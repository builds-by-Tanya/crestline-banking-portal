namespace Crestline.Core.DTOs.Products;

public sealed record BankingProductDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    string Description,
    decimal InterestRateApr,
    decimal MinAnnualIncome,
    string EligibilityNotes,
    bool RequiresRequestedAmount,
    bool IsActive
);
