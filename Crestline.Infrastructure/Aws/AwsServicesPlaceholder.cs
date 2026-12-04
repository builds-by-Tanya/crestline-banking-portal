using Crestline.Core.Options;

namespace Crestline.Infrastructure.Aws;

// Placeholder container for AWS SDK wrappers (S3, SES/SNS, Bedrock, Comprehend).
public sealed class AwsServiceRegistry(AwsOptions options)
{
    public AwsOptions Options { get; } = options;
}
