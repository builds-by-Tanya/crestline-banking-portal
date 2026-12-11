using System.Net;
using System.Net.Sockets;
using Crestline.Core.Interfaces;

namespace Crestline.Infrastructure.Services;

public sealed class DnsDomainChecker : IDomainDnsChecker
{
    private static readonly TimeSpan LookupTimeout = TimeSpan.FromSeconds(2);

    public async Task<bool> DomainResolvesAsync(
        string domain,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(LookupTimeout);

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(domain, timeoutCts.Token);
            return addresses.Length > 0;
        }
        catch (SocketException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
