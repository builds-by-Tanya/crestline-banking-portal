namespace Crestline.Core.Interfaces;

public sealed record EmailValidationResult(
    bool IsValid,
    string NormalizedEmail,
    string? ErrorMessage
);

public interface IEmailDomainValidator
{
    EmailValidationResult ValidateCustomerEmail(string? email);
    EmailValidationResult ValidateStaffEmail(string? email);
}
