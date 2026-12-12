using Crestline.Core.Options;

namespace Crestline.Infrastructure.Aws;

// Placeholder container for AWS SDK options (S3, SES, SNS).
public sealed class AwsServiceRegistry(AwsOptions options)
{
    public AwsOptions Options { get; } = options;
}
