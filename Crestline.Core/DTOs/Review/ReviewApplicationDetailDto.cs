using Crestline.Core.DTOs.Applications;
using Crestline.Core.DTOs.Kyc;
using Crestline.Core.DTOs.Profile;

namespace Crestline.Core.DTOs.Review;

public sealed record ReviewApplicationDetailDto(
    ProductApplicationDetailDto Application,
    CustomerProfileDto CustomerProfile,
    IReadOnlyList<KycDocumentDto> CustomerKycDocuments
);
