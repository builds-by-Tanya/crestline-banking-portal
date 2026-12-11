namespace Crestline.Core.Interfaces;

public sealed record EmailValidationResult(
    bool IsValid,
    string NormalizedEmail,
    string? ErrorMessage
);

public interface IEmailDomainValidator
{
    Task<EmailValidationResult> ValidateCustomerEmailAsync(
        string? email,
        CancellationToken cancellationToken = default);

    EmailValidationResult ValidateStaffEmail(string? email);
}
