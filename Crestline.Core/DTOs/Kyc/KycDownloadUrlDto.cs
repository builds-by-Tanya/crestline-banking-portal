namespace Crestline.Core.DTOs.Kyc;

public sealed record KycDownloadUrlDto(
    string Url,
    DateTimeOffset ExpiresAt
);
