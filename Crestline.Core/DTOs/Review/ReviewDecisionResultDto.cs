using Crestline.Core.DTOs.Applications;

namespace Crestline.Core.DTOs.Review;

public sealed record ReviewDecisionResultDto(
    ProductApplicationDetailDto Application,
    string EmailDeliveryStatus
);
