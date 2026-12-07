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

    public static async Task SeedBankingProductsAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var catalog = new[]
        {
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "SAV-CORE",
                Name = "Core Savings Account",
                Category = ProductCategory.SavingsAccount,
                Description = "FDIC-insured high-yield retail savings account with no monthly maintenance fee.",
                InterestRateApr = 4.15m,
                MinAnnualIncome = 0m,
                EligibilityNotes = "Open to verified retail customers aged 18 and older with no minimum balance.",
                RequiresRequestedAmount = false,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "CHK-STD",
                Name = "Everyday Checking Account",
                Category = ProductCategory.CheckingAccount,
                Description = "Primary transaction checking account with ACH transfers, debit access, and direct deposit.",
                InterestRateApr = 0.25m,
                MinAnnualIncome = 0m,
                EligibilityNotes = "Open to verified retail customers aged 18 and older.",
                RequiresRequestedAmount = false,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "CC-CASH",
                Name = "Crestline Cashback Card",
                Category = ProductCategory.CreditCard,
                Description = "Unsecured revolving credit card earning flat cashback on everyday retail purchases.",
                InterestRateApr = 18.99m,
                MinAnnualIncome = 30000m,
                EligibilityNotes = "Requires documented annual income of at least $30,000 and completed KYC review.",
                RequiresRequestedAmount = true,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "LN-PERS",
                Name = "Fixed-Rate Personal Loan",
                Category = ProductCategory.PersonalLoan,
                Description = "Unsecured installment loan with fixed monthly payments and 24 to 60 month terms.",
                InterestRateApr = 10.49m,
                MinAnnualIncome = 35000m,
                EligibilityNotes = "Requires documented annual income of at least $35,000 and income verification.",
                RequiresRequestedAmount = true,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "TD-12M",
                Name = "12-Month Fixed Deposit",
                Category = ProductCategory.TermDeposit,
                Description = "Guaranteed fixed-rate certificate of deposit locked for a 12-month term.",
                InterestRateApr = 5.40m,
                MinAnnualIncome = 0m,
                EligibilityNotes = "Minimum opening deposit of $1,000 from verified retail customers.",
                RequiresRequestedAmount = true,
                IsActive = true
            }
        };

        var existingCodes = await dbContext.BankingProducts
            .AsNoTracking()
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        var codeSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
        var toInsert = catalog.Where(p => !codeSet.Contains(p.Code)).ToList();

        if (toInsert.Count > 0)
        {
            dbContext.BankingProducts.AddRange(toInsert);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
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
