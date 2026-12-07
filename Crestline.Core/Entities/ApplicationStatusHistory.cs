using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class ApplicationStatusHistory
{
    public Guid Id { get; set; }
    public Guid ProductApplicationId { get; set; }
    public ApplicationStatus? FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; }
    public Guid ChangedByUserId { get; set; }
    public string ChangedByRole { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime ChangedAt { get; set; }

    public ProductApplication ProductApplication { get; set; } = null!;
}
