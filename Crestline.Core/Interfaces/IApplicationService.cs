using Crestline.Core.DTOs.Applications;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface IApplicationService
{
    Task<ProductApplicationDto> CreateApplicationAsync(
        Guid userId,
        CreateApplicationRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductApplicationDto>> GetUserApplicationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ProductApplicationDetailDto> GetApplicationByIdAsync(
        Guid applicationId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default);
}
