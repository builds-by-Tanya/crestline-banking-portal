using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class BankingProduct
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ProductCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal InterestRateApr { get; set; }
    public decimal MinAnnualIncome { get; set; }
    public string EligibilityNotes { get; set; } = string.Empty;
    public bool RequiresRequestedAmount { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProductApplication> Applications { get; set; } = new List<ProductApplication>();
}
