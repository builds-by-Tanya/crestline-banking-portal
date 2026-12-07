using System.Net.Mail;
using System.Text.RegularExpressions;
using Crestline.Core.DTOs.Auth;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed partial class AuthService(AppDbContext dbContext, ITokenService tokenService) : IAuthService
{
    [GeneratedRegex(@"^\+?[0-9\s\-\(\)]{10,20}$")]
    private static partial Regex PhonePattern();

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        var firstName = (request.FirstName ?? string.Empty).Trim();
        var lastName = (request.LastName ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var phone = (request.PhoneNumber ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(firstName))
            errors["FirstName"] = ["First name is required."];

        if (string.IsNullOrWhiteSpace(lastName))
            errors["LastName"] = ["Last name is required."];

        if (!IsValidEmail(email))
            errors["Email"] = ["Enter a valid email address."];

        if (!IsValidPhone(phone))
            errors["PhoneNumber"] = ["Enter a valid phone number with at least 10 digits."];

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
                PhoneNumber = phone,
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

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new UnauthorizedException("Email and password are required.");

        var user = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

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

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            var addr = new MailAddress(email);
            return string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPhone(string phone)
    {
        if (!PhonePattern().IsMatch(phone)) return false;
        var digitCount = phone.Count(char.IsDigit);
        return digitCount is >= 10 and <= 15;
    }

    private static bool IsStrongPassword(string password) =>
        password.Length >= 8 &&
        password.Any(char.IsUpper) &&
        password.Any(char.IsLower) &&
        password.Any(char.IsDigit);
}
