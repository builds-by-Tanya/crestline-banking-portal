namespace Crestline.Core.Interfaces;

public interface IDomainDnsChecker
{
    Task<bool> DomainResolvesAsync(string domain, CancellationToken cancellationToken = default);
}
