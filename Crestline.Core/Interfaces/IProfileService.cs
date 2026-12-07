using Crestline.Core.DTOs.Profile;

namespace Crestline.Core.Interfaces;

public interface IProfileService
{
    Task<CustomerProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CustomerProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
