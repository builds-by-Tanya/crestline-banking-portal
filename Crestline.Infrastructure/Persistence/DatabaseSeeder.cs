using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedDemoUsersAsync(
        AppDbContext dbContext,
        string defaultPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(defaultPassword))
            return;

        await EnsureInternalUserAsync(
            dbContext,
            "support@crestlinebank.example.com",
            "Crestline",
            "Support",
            UserRole.SupportAgent,
            defaultPassword,
            cancellationToken);

        await EnsureInternalUserAsync(
            dbContext,
            "admin@crestlinebank.example.com",
            "System",
            "Admin",
            UserRole.Admin,
            defaultPassword,
            cancellationToken);
    }

    private static async Task EnsureInternalUserAsync(
        AppDbContext dbContext,
        string email,
        string firstName,
        string lastName,
        UserRole role,
        string password,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == email, cancellationToken);

        if (exists)
            return;

        var now = DateTimeOffset.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            IsActive = true,
            CreatedAt = now,
            Profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = "+10000000000",
                KycStatus = KycStatus.NotSubmitted,
                AnnualIncome = 0m,
                UpdatedAt = now
            }
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
