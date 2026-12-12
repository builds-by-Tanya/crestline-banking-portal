# AWS Free-Plan Deployment Guide

This guide deploys Crestline Banking Portal at zero additional cost on the AWS Free Plan (using EC2 `t3.micro`, RDS `db.t4g.micro`, S3, CloudFront, SES, and SNS) paired with in-process VADER NLP and Groq/Google Gemini free-tier LLM reasoning.

## 1. Amazon RDS (PostgreSQL Single-AZ)

1. Provision a Single-AZ `db.t4g.micro` PostgreSQL 16 instance in your default VPC with `20 GB` `gp2` storage (no Multi-AZ, no Provisioned IOPS).
2. Create a database named `crestline`.
3. Restrict its VPC security group inbound TCP port `5432` to the EC2 backend security group only.
4. Construct the SSL-enforced connection string:

```text
Host=<rds-endpoint>.rds.amazonaws.com;Port=5432;Database=crestline;Username=crestline_app;Password=<db-password>;SSL Mode=Require;Trust Server Certificate=true
```

## 2. Amazon S3 (Private KYC Bucket & Frontend Hosting)

1. Create a private KYC bucket with **Block all public access** enabled and **SSE-S3 (`AES256`)** default encryption.
2. Create a static web bucket with **Block all public access** enabled and serve it exclusively through **Amazon CloudFront Origin Access Control (OAC)** (with custom `403`/`404` -> `/index.html` `200` SPA rewrites), or connect `client/` to AWS Amplify Hosting via `amplify.yml`.

## 3. Amazon SES & Amazon SNS

1. In **Amazon SES**, verify your sender email identity (`AWS__SesSenderEmail`). Note: while SES is in sandbox mode, verify recipient addresses you want to test live email delivery to; failed external emails are logged gracefully without breaking application approval/rejection transactions.
2. Create an **Amazon SNS** standard topic (`crestline-application-decisions`) and capture its ARN for `AWS__SnsTopicArn`.

## 4. AI & NLP Support Assistant ($0 Free Tier)

- **Sentiment Analysis:** Runs locally in-process via `VaderSharp2` (`VaderSentimentAnalyzer`) with zero external API keys or paid cloud NLP calls.
- **Ticket Summarization, Drafts & Next-Best Actions:** Uses `FreeTierLlmReasoningClient` over HTTPS with either:
  - **Groq Free Tier:** `AiAssistant__Provider=Groq`, `AiAssistant__Model=llama-3.3-70b-versatile`
  - **Google Gemini Free Tier:** `AiAssistant__Provider=Gemini`, `AiAssistant__Model=gemini-2.5-flash`
  - Set `AiAssistant__ApiKey` in a root-owned `.env` file on the EC2 server (never commit keys to Git).
  - Leave `AiAssistant__FallbackToLocalOnError=true` so transient rate limits degrade gracefully to `LocalSupportAiFallbackService`.

## 5. Deploy `Crestline.Api` on EC2 `t3.micro` + CloudFront HTTPS

1. Provision an EC2 `t3.micro` instance with a **2 GB swap file** (`/swapfile`), Docker, and Nginx reverse-proxying port `80` -> `127.0.0.1:8080`.
2. Attach an IAM instance profile carrying `aws/iam-policy-example.json` (S3, SES, SNS access — zero long-lived AWS keys needed on the server).
3. Pull or build the `Crestline.Api` image from `Dockerfile` and run it with `.env`:
   - `ASPNETCORE_ENVIRONMENT=Production`
   - `Database__AutoMigrate=true`
   - `Seed__EnableOnStartup=true` (optional for initial admin/agent demo seed)
   - `Cors__AllowedOrigins__0=https://<your-frontend-cloudfront-domain>`
   - `AWS__Region=us-east-1`, `AWS__S3BucketName=<kyc-bucket>`, `AWS__SesSenderEmail=<verified-email>`, `AWS__SnsTopicArn=<sns-arn>`
   - `AWS__UseLocalStorageFallback=false`, `AWS__UseLocalNotificationFallback=false`
   - `AiAssistant__Provider=Groq` (or `Gemini`), `AiAssistant__ApiKey=<secret>`, `AiAssistant__FallbackToLocalOnError=true`
4. Place an **Amazon CloudFront** distribution (CachingDisabled + AllViewerExceptHostHeader + all HTTP methods) in front of the EC2 origin so the frontend reaches `Crestline.Api` over HTTPS (`https://<api-cloudfront-domain>`) with zero mixed-content issues and zero ALB cost.
