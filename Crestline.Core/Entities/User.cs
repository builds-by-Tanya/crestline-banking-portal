using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public CustomerProfile? Profile { get; set; }
    public ICollection<ProductApplication> Applications { get; set; } = new List<ProductApplication>();
    public ICollection<KycDocument> KycDocuments { get; set; } = new List<KycDocument>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
