# AWS Deployment Guide

This guide covers deploying Crestline Banking Portal exclusively on AWS managed services.

## 1. Amazon RDS (PostgreSQL)

1. Provision a PostgreSQL 16 instance in Amazon RDS inside your target VPC.
2. Create a database named `crestline` and a dedicated least-privilege application user (for example, `crestline_app`).
3. Ensure security group rules allow inbound TCP port `5432` from the AWS App Runner VPC connector security group.
4. Construct the SSL-enforced connection string:

```text
Host=<rds-endpoint>.rds.amazonaws.com;Port=5432;Database=crestline;Username=crestline_app;Password=<db-password>;SSL Mode=Require;Trust Server Certificate=true
```

## 2. Amazon S3 (Private KYC Bucket)

1. Create a private S3 bucket (for example, `crestline-kyc-documents-prod`).
2. Keep **Block all public access** enabled.
3. Enable default server-side encryption (**SSE-S3 / AES-256**).
4. Configure CORS on the bucket only if direct browser pre-signed PUT is added later; current downloads use pre-signed GET URLs opened directly in a new tab.

## 3. Amazon SES & Amazon SNS

1. In **Amazon SES**, verify your sender email address or domain (`AWS__SesSenderEmail`, e.g., `notifications@crestlinebank.example.com`).
2. Move your SES account out of the sandbox before sending to unverified customer email addresses.
3. (Optional) Create an **Amazon SNS** standard topic (for example, `crestline-application-decisions`) and capture its ARN for `AWS__SnsTopicArn`. Decisions publish with an `eventType` message attribute (`ApplicationApproved` or `ApplicationRejected`).

## 4. Amazon Bedrock & Amazon Comprehend

1. In **Amazon Bedrock**, enable model access in your target region for `amazon.nova-lite-v1:0` (or update `AWS__BedrockModelId` to an enabled Converse-compatible model).
2. Attach the least-privilege IAM policy from `aws/iam-policy-example.json` to your App Runner instance role, replacing placeholder bucket, account ID, and topic ARNs.

## 5. Deploy `Crestline.Api` on AWS App Runner

1. Build and push the container image from the repository root `Dockerfile` to Amazon ECR:

```bash
aws ecr get-login-password --region us-east-1 | docker login --username AWS --password-stdin <account-id>.dkr.ecr.us-east-1.amazonaws.com
docker build -t crestline-api:latest .
docker tag crestline-api:latest <account-id>.dkr.ecr.us-east-1.amazonaws.com/crestline-api:latest
docker push <account-id>.dkr.ecr.us-east-1.amazonaws.com/crestline-api:latest
```

2. Create an App Runner service pointing to the ECR image:
   - Port: `8080`
   - Health check path: `/api/health`
   - Instance role: IAM role carrying `aws/iam-policy-example.json`
   - VPC connector: linked to the RDS PostgreSQL VPC
3. Configure runtime environment variables in App Runner:
   - `ASPNETCORE_ENVIRONMENT=Production`
   - `Database__AutoMigrate=true` (or run `dotnet ef database update` from a controlled migration job and keep `false`)
   - `ConnectionStrings__DefaultConnection=<rds-connection-string>`
   - `Jwt__Issuer=Crestline.Api`
   - `Jwt__Audience=Crestline.Client`
   - `Jwt__SigningKey=<strong-32+-char-secret>`
   - `Cors__AllowedOrigins__0=https://<your-amplify-domain>`
   - `AWS__Region=us-east-1`
   - `AWS__S3BucketName=crestline-kyc-documents-prod`
   - `AWS__SesSenderEmail=<verified-ses-sender>`
   - `AWS__SnsTopicArn=<sns-topic-arn>`
   - `AWS__BedrockModelId=amazon.nova-lite-v1:0`
   - `AWS__UseLocalStorageFallback=false`
   - `AWS__UseLocalNotificationFallback=false`
   - `AWS__UseLocalAiFallback=false`

## 6. Deploy `client/` on AWS Amplify Hosting

1. Connect the GitHub repository in **AWS Amplify Hosting** (`main` branch).
2. Amplify detects `amplify.yml` at the repo root (`appRoot: client`, output `dist/`).
3. Set the build environment variable in Amplify:
   - `VITE_API_BASE_URL=https://<your-app-runner-domain>`
4. Add a SPA fallback rewrite rule in Amplify (**Rewrites and redirects**) so client-side routes like `/applications/123` and `/support-desk/123` resolve cleanly:
   - Source address: `/<*>`
   - Target address: `/index.html`
   - Type: `200 (Rewrite)`
5. Once Amplify provisions the domain, confirm it matches `Cors__AllowedOrigins__0` on App Runner.
