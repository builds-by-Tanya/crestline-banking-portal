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
            "support@crestlinebank.in",
            "support@crestlinebank.example.com",
            "Crestline",
            "Support",
            UserRole.SupportAgent,
            "+919810000001",
            "12 MG Road",
            "Bengaluru",
            "Karnataka",
            "560001",
            defaultPassword,
            cancellationToken);

        await EnsureInternalUserAsync(
            dbContext,
            "admin@crestlinebank.in",
            "admin@crestlinebank.example.com",
            "System",
            "Admin",
            UserRole.Admin,
            "+919810000002",
            "14 Connaught Place, Block B",
            "New Delhi",
            "Delhi",
            "110001",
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
                Description = "DICGC-insured high-yield retail savings account with zero monthly maintenance fee.",
                InterestRateApr = 4.15m,
                MinAnnualIncome = 0m,
                EligibilityNotes = "Open to verified retail customers aged 18 and older with zero minimum balance.",
                RequiresRequestedAmount = false,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "CHK-STD",
                Name = "Everyday Checking Account",
                Category = ProductCategory.CheckingAccount,
                Description = "Primary transaction account with IMPS/NEFT/UPI transfers, debit card access, and salary credit.",
                InterestRateApr = 0.25m,
                MinAnnualIncome = 180000m,
                EligibilityNotes = "Requires documented annual income of at least ₹1,80,000 and completed KYC review.",
                RequiresRequestedAmount = false,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "CC-CASH",
                Name = "Crestline Cashback Card",
                Category = ProductCategory.CreditCard,
                Description = "Unsecured revolving credit card earning flat cashback on everyday retail and UPI merchant spends.",
                InterestRateApr = 18.99m,
                MinAnnualIncome = 360000m,
                EligibilityNotes = "Requires documented annual income of at least ₹3,60,000 and completed KYC review.",
                RequiresRequestedAmount = true,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "LN-PERS",
                Name = "Fixed-Rate Personal Loan",
                Category = ProductCategory.PersonalLoan,
                Description = "Unsecured installment loan with fixed monthly EMIs and 12 to 60 month repayment tenures.",
                InterestRateApr = 10.49m,
                MinAnnualIncome = 420000m,
                EligibilityNotes = "Requires documented annual income of at least ₹4,20,000 and income verification.",
                RequiresRequestedAmount = true,
                IsActive = true
            },
            new BankingProduct
            {
                Id = Guid.NewGuid(),
                Code = "TD-12M",
                Name = "12-Month Fixed Deposit",
                Category = ProductCategory.TermDeposit,
                Description = "Guaranteed fixed-rate term deposit locked for a 12-month tenure with DICGC coverage.",
                InterestRateApr = 7.10m,
                MinAnnualIncome = 0m,
                EligibilityNotes = "Minimum opening deposit of ₹10,000 from verified retail customers.",
                RequiresRequestedAmount = true,
                IsActive = true
            }
        };

        var existingProducts = await dbContext.BankingProducts
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var hasChanges = false;
        foreach (var item in catalog)
        {
            if (existingProducts.TryGetValue(item.Code, out var existing))
            {
                if (existing.Name != item.Name ||
                    existing.Description != item.Description ||
                    existing.InterestRateApr != item.InterestRateApr ||
                    existing.MinAnnualIncome != item.MinAnnualIncome ||
                    existing.EligibilityNotes != item.EligibilityNotes ||
                    existing.RequiresRequestedAmount != item.RequiresRequestedAmount ||
                    existing.IsActive != item.IsActive)
                {
                    existing.Name = item.Name;
                    existing.Description = item.Description;
                    existing.InterestRateApr = item.InterestRateApr;
                    existing.MinAnnualIncome = item.MinAnnualIncome;
                    existing.EligibilityNotes = item.EligibilityNotes;
                    existing.RequiresRequestedAmount = item.RequiresRequestedAmount;
                    existing.IsActive = item.IsActive;
                    hasChanges = true;
                }
            }
            else
            {
                dbContext.BankingProducts.Add(item);
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureInternalUserAsync(
        AppDbContext dbContext,
        string email,
        string legacyEmail,
        string firstName,
        string lastName,
        UserRole role,
        string phoneNumber,
        string addressLine1,
        string city,
        string state,
        string postalCode,
        string password,
        CancellationToken cancellationToken)
    {
        var existingUser = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == email || u.Email == legacyEmail, cancellationToken);

        if (existingUser is not null)
        {
            var changed = false;
            if (!string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                existingUser.Email = email;
                changed = true;
            }
            if (existingUser.Profile is not null &&
                (existingUser.Profile.PhoneNumber is "+10000000000" or "+910000000000" ||
                 string.IsNullOrWhiteSpace(existingUser.Profile.PostalCode)))
            {
                existingUser.Profile.PhoneNumber = phoneNumber;
                existingUser.Profile.AddressLine1 = addressLine1;
                existingUser.Profile.City = city;
                existingUser.Profile.State = state;
                existingUser.Profile.PostalCode = postalCode;
                existingUser.Profile.UpdatedAt = DateTimeOffset.UtcNow;
                changed = true;
            }
            if (changed)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            return;
        }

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
                PhoneNumber = phoneNumber,
                AddressLine1 = addressLine1,
                City = city,
                State = state,
                PostalCode = postalCode,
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

        var demoEmail = "rohan.verma@meridianlogistics.in";
        var legacyDemoEmail = "maya.patel@crestlinebank.example.com";
        var customer = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == demoEmail || u.Email == legacyDemoEmail, cancellationToken);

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
                    FirstName = "Rohan",
                    LastName = "Verma",
                    PhoneNumber = "+919876543210",
                    DateOfBirth = new DateOnly(1992, 8, 14),
                    AddressLine1 = "42 Residency Road, Ashok Nagar",
                    City = "Bengaluru",
                    State = "Karnataka",
                    PostalCode = "560025",
                    EmploymentStatus = "Employed Full-Time",
                    AnnualIncome = 1250000m,
                    KycStatus = KycStatus.Pending,
                    UpdatedAt = now
                }
            };
            dbContext.Users.Add(customer);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var updatedCustomer = false;
            if (!string.Equals(customer.Email, demoEmail, StringComparison.OrdinalIgnoreCase))
            {
                customer.Email = demoEmail;
                updatedCustomer = true;
            }
            if (customer.Profile is not null &&
                (customer.Profile.AnnualIncome == 82000m ||
                 string.Equals(customer.Profile.FirstName, "Maya", StringComparison.OrdinalIgnoreCase)))
            {
                customer.Profile.FirstName = "Rohan";
                customer.Profile.LastName = "Verma";
                customer.Profile.PhoneNumber = "+919876543210";
                customer.Profile.AddressLine1 = "42 Residency Road, Ashok Nagar";
                customer.Profile.City = "Bengaluru";
                customer.Profile.State = "Karnataka";
                customer.Profile.PostalCode = "560025";
                customer.Profile.AnnualIncome = 1250000m;
                customer.Profile.UpdatedAt = DateTimeOffset.UtcNow;
                updatedCustomer = true;
            }
            if (updatedCustomer)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        var existingNumbers = await dbContext.SupportTickets
            .AsNoTracking()
            .Select(t => t.TicketNumber)
            .ToListAsync(cancellationToken);

        var numberSet = new HashSet<string>(existingNumbers, StringComparer.OrdinalIgnoreCase);

        var loanApp = await dbContext.ProductApplications
            .OrderByDescending(a => a.SubmittedAt)
            .FirstOrDefaultAsync(a => a.UserId == customer.Id && a.ReferenceNumber == "CRB-2026-DEMO1", cancellationToken);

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
                    RequestedAmount = 250000m,
                    Purpose = "Home electrical panel and inverter upgrade",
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
        else if (loanApp.RequestedAmount == 12000m)
        {
            loanApp.RequestedAmount = 250000m;
            loanApp.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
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
                        Body = "I uploaded my passport 5 business days ago and my KYC status is still Pending. Nothing has moved and I need this verified before Friday so my ₹2,50,000 loan application does not stall. Can someone check what is holding it up?",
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
                        Body = "Hello, I submitted a Fixed-Rate Personal Loan application for ₹2,50,000 toward home electrical work. Could you share how many business days NEFT/RTGS disbursement typically takes once underwriting finishes?",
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
                Subject = "Clarification on Core Savings Account 4.15% p.a. interest",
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
                        Body = "Hi team, I am considering opening a Core Savings Account alongside a ₹50,000 12-Month Fixed Deposit. Does the 4.15% p.a. rate apply to the entire savings balance from day one with zero minimum balance?",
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
