using Crestline.Core.DTOs.Auth;

namespace Crestline.Core.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
