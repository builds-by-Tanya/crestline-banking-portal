using Crestline.Core.DTOs.Auth;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Core.Validation;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class AuthService(
    AppDbContext dbContext,
    ITokenService tokenService,
    IEmailDomainValidator emailDomainValidator) : IAuthService
{

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        var firstName = (request.FirstName ?? string.Empty).Trim();
        var lastName = (request.LastName ?? string.Empty).Trim();
        var phone = (request.PhoneNumber ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(firstName))
            errors["FirstName"] = ["First name is required."];

        if (string.IsNullOrWhiteSpace(lastName))
            errors["LastName"] = ["Last name is required."];

        var emailCheck = await emailDomainValidator.ValidateCustomerEmailAsync(
            request.Email,
            cancellationToken);
        var email = emailCheck.NormalizedEmail;
        if (!emailCheck.IsValid)
            errors["Email"] = [emailCheck.ErrorMessage ?? "Enter a valid personal or official email address."];

        if (!IndianContactValidator.TryNormalizeMobile(phone, out var normalizedPhone))
            errors["PhoneNumber"] = [IndianContactValidator.MobileErrorMessage];

        if (!IsStrongPassword(password))
            errors["Password"] = ["Password must be at least 8 characters and include uppercase, lowercase, and a number."];

        if (errors.Count > 0)
            throw new DomainValidationException("Registration validation failed.", errors);

        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == email, cancellationToken);

        if (exists)
            throw new ConflictException("An account with this email address already exists.");

        var now = DateTimeOffset.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = UserRole.Customer,
            IsActive = true,
            CreatedAt = now,
            Profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = normalizedPhone,
                KycStatus = KycStatus.NotSubmitted,
                AnnualIncome = 0m,
                UpdatedAt = now
            }
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = tokenService.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToUserSummary(user));
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var password = request.Password ?? string.Empty;

        if (request.RequireStaffDomain)
        {
            var staffDomainCheck = emailDomainValidator.ValidateStaffEmail(email);
            if (!staffDomainCheck.IsValid)
            {
                throw new ForbiddenException(
                    staffDomainCheck.ErrorMessage ?? EmailDomainValidator.StaffEmailPolicyError);
            }
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new UnauthorizedException("Email and password are required.");

        var user = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        if (user.Role is UserRole.Admin or UserRole.SupportAgent)
        {
            var staffCheck = emailDomainValidator.ValidateStaffEmail(user.Email);
            if (!staffCheck.IsValid)
            {
                throw new ForbiddenException(
                    staffCheck.ErrorMessage ?? EmailDomainValidator.StaffEmailPolicyError);
            }
        }
        else if (request.RequireStaffDomain)
        {
            throw new ForbiddenException(
                "This portal is restricted to internal staff. Please sign in through the Customer Portal.");
        }

        var (token, expiresAt) = tokenService.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToUserSummary(user));
    }

    public async Task<UserSummaryDto> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            throw new NotFoundException("Authenticated user record was not found.");

        return ToUserSummary(user);
    }

    private static UserSummaryDto ToUserSummary(User user) =>
        new(
            user.Id,
            user.Email,
            user.Role.ToString(),
            user.Profile?.FirstName ?? string.Empty,
            user.Profile?.LastName ?? string.Empty,
            user.IsActive,
            user.CreatedAt);

    private static bool IsStrongPassword(string password) =>
        password.Length >= 8 &&
        password.Any(char.IsUpper) &&
        password.Any(char.IsLower) &&
        password.Any(char.IsDigit);
}
