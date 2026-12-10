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

    public static async Task SeedSampleTicketsAsync(
        AppDbContext dbContext,
        string defaultPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(defaultPassword))
            return;

        var demoEmail = "maya.patel@crestlinebank.example.com";
        var customer = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == demoEmail, cancellationToken);

        if (customer is null)
        {
            var now = DateTimeOffset.UtcNow;
            customer = new User
            {
                Id = Guid.NewGuid(),
                Email = demoEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword),
                Role = UserRole.Customer,
                IsActive = true,
                CreatedAt = now,
                Profile = new CustomerProfile
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Maya",
                    LastName = "Patel",
                    PhoneNumber = "+15557778899",
                    DateOfBirth = new DateOnly(1992, 8, 14),
                    AddressLine1 = "742 Evergreen Ave",
                    City = "Austin",
                    State = "TX",
                    PostalCode = "78701",
                    EmploymentStatus = "Employed Full-Time",
                    AnnualIncome = 82000m,
                    KycStatus = KycStatus.Pending,
                    UpdatedAt = now
                }
            };
            dbContext.Users.Add(customer);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var existingNumbers = await dbContext.SupportTickets
            .AsNoTracking()
            .Select(t => t.TicketNumber)
            .ToListAsync(cancellationToken);

        var numberSet = new HashSet<string>(existingNumbers, StringComparer.OrdinalIgnoreCase);

        var loanApp = await dbContext.ProductApplications
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt)
            .FirstOrDefaultAsync(a => a.UserId == customer.Id, cancellationToken);

        if (loanApp is null)
        {
            var loanProduct = await dbContext.BankingProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code == "LN-PERS", cancellationToken);

            if (loanProduct is not null)
            {
                var createdAppAt = DateTime.UtcNow.AddDays(-2);
                loanApp = new ProductApplication
                {
                    Id = Guid.NewGuid(),
                    ReferenceNumber = "CRB-2026-DEMO1",
                    UserId = customer.Id,
                    BankingProductId = loanProduct.Id,
                    RequestedAmount = 12000m,
                    Purpose = "Home electrical panel upgrade",
                    Status = ApplicationStatus.UnderReview,
                    SubmittedAt = createdAppAt,
                    UpdatedAt = createdAppAt
                };

                var refExists = await dbContext.ProductApplications
                    .AsNoTracking()
                    .AnyAsync(a => a.ReferenceNumber == loanApp.ReferenceNumber, cancellationToken);

                if (!refExists)
                {
                    dbContext.ProductApplications.Add(loanApp);
                    dbContext.ApplicationStatusHistory.Add(new ApplicationStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        ProductApplicationId = loanApp.Id,
                        FromStatus = null,
                        ToStatus = ApplicationStatus.Submitted,
                        ChangedByUserId = customer.Id,
                        ChangedByRole = UserRole.Customer.ToString(),
                        Notes = "Application submitted by customer.",
                        ChangedAt = createdAppAt
                    });
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
            }
        }

        var baseTime = DateTime.UtcNow;
        var sampleTickets = new[]
        {
            new SupportTicket
            {
                Id = Guid.NewGuid(),
                TicketNumber = "SUP-2026-10001",
                CustomerUserId = customer.Id,
                ProductApplicationId = loanApp?.Id,
                Subject = "KYC passport document still pending after 5 business days",
                Category = TicketCategory.KycVerification,
                Priority = TicketPriority.High,
                Status = TicketStatus.Open,
                CreatedAt = baseTime.AddHours(-18),
                UpdatedAt = baseTime.AddHours(-18),
                Messages =
                [
                    new TicketMessage
                    {
                        Id = Guid.NewGuid(),
                        SenderUserId = customer.Id,
                        SenderRole = UserRole.Customer.ToString(),
                        Body = "I uploaded my passport 5 business days ago and my KYC status is still Pending. Nothing has moved and I need this verified before Friday so my application does not stall. Can someone check what is holding it up?",
                        IsInternalNote = false,
                        CreatedAt = baseTime.AddHours(-18)
                    }
                ]
            },
            new SupportTicket
            {
                Id = Guid.NewGuid(),
                TicketNumber = "SUP-2026-10002",
                CustomerUserId = customer.Id,
                ProductApplicationId = loanApp?.Id,
                Subject = "Personal loan disbursement timeline after approval",
                Category = TicketCategory.ApplicationStatus,
                Priority = TicketPriority.Normal,
                Status = TicketStatus.InProgress,
                CreatedAt = baseTime.AddHours(-10),
                UpdatedAt = baseTime.AddHours(-10),
                Messages =
                [
                    new TicketMessage
                    {
                        Id = Guid.NewGuid(),
                        SenderUserId = customer.Id,
                        SenderRole = UserRole.Customer.ToString(),
                        Body = "Hello, I submitted a Fixed-Rate Personal Loan application for home electrical work. Could you share how many business days disbursement typically takes once underwriting finishes?",
                        IsInternalNote = false,
                        CreatedAt = baseTime.AddHours(-10)
                    }
                ]
            },
            new SupportTicket
            {
                Id = Guid.NewGuid(),
                TicketNumber = "SUP-2026-10003",
                CustomerUserId = customer.Id,
                ProductApplicationId = null,
                Subject = "Clarification on Core Savings Account 4.15% APR",
                Category = TicketCategory.ProductInquiry,
                Priority = TicketPriority.Low,
                Status = TicketStatus.Open,
                CreatedAt = baseTime.AddHours(-4),
                UpdatedAt = baseTime.AddHours(-4),
                Messages =
                [
                    new TicketMessage
                    {
                        Id = Guid.NewGuid(),
                        SenderUserId = customer.Id,
                        SenderRole = UserRole.Customer.ToString(),
                        Body = "Hi team, I am considering opening a Core Savings Account. Does the 4.15% APR apply to the entire balance from day one, or is there a minimum monthly balance threshold?",
                        IsInternalNote = false,
                        CreatedAt = baseTime.AddHours(-4)
                    }
                ]
            }
        };

        var newTickets = sampleTickets.Where(t => !numberSet.Contains(t.TicketNumber)).ToList();
        if (newTickets.Count > 0)
        {
            dbContext.SupportTickets.AddRange(newTickets);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
