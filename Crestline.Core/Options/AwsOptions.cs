namespace Crestline.Core.Options;

public sealed class AwsOptions
{
    public const string SectionName = "AWS";

    public string Region { get; set; } = "us-east-1";
    public string S3BucketName { get; set; } = string.Empty;
    public string SesSenderEmail { get; set; } = string.Empty;
    public string SnsTopicArn { get; set; } = string.Empty;
    public string BedrockModelId { get; set; } = string.Empty;
    public bool UseLocalStorageFallback { get; set; }
    public bool UseLocalNotificationFallback { get; set; }
    public bool UseLocalAiFallback { get; set; }
}
