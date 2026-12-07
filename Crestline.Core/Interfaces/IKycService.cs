using Crestline.Core.DTOs.Kyc;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface IKycService
{
    Task<KycDocumentDto> UploadDocumentAsync(
        Guid userId,
        KycUploadCommand command,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KycDocumentDto>> GetUserDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<KycDownloadUrlDto> GetDocumentDownloadUrlAsync(
        Guid documentId,
        Guid requesterUserId,
        UserRole requesterRole,
        string apiBaseUrl,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(
        Guid documentId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<(Stream Content, string ContentType, string FileName)> OpenLocalDocumentAsync(
        Guid documentId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default);
}
