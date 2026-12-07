namespace Crestline.Core.Exceptions;

public abstract class DomainException(string message) : Exception(message);

public sealed class ConflictException(string message) : DomainException(message);

public sealed class UnauthorizedException(string message) : DomainException(message);

public sealed class ForbiddenException(string message) : DomainException(message);

public sealed class NotFoundException(string message) : DomainException(message);

public sealed class DomainValidationException : DomainException
{
    public IDictionary<string, string[]> Errors { get; }

    public DomainValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }
}
