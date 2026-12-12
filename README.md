# Crestline Banking Portal

Full-stack retail banking customer portal and internal support workbench built with ASP.NET Core (.NET 8), React, TypeScript, PostgreSQL, and AWS managed services.

## Capabilities

### Customer Portal
- Registration, sign-in, and JWT Bearer session management with email verification policy (valid personal & corporate emails allowed; disposable/placeholder/unresolvable domains blocked)
- Customer profile management with server-side validation (age 18+, Indian `+91` 10-digit mobile format, 6-digit PIN code, INR income)
- Retail banking product catalog (`SavingsAccount`, `CheckingAccount`, `CreditCard`, `PersonalLoan`, `TermDeposit`) in INR (`₹`)
- Product application intake and chronological status tracking (`Submitted` -> `UnderReview` -> `Approved` / `Rejected`)
- KYC document upload (`.pdf`, `.jpg`, `.jpeg`, `.png` up to 5 MB with magic-byte validation) stored privately in Amazon S3 with short-lived pre-signed GET URLs
- In-app notification center and transactional decision emails
- Customer support ticketing linked optionally to product applications

### Internal Underwriting & Support Workbench
- Underwriting queue (`/review`) with status/search filtering, KYC document verification, and decision controls backed by Amazon SES/SNS
- Support ticket queue (`/support-desk`) with internal notes, status/priority controls, and public replies
- Case Insights assistant powered by in-process VADER NLP (`VaderSharp2` customer sentiment scoring) and free-tier LLM reasoning via Groq or Google Gemini (ticket summarization, tone-controlled reply drafting, and next-best actions)

## Tech Stack

- **Backend**: ASP.NET Core Web API (.NET 8), Entity Framework Core 8, Npgsql (PostgreSQL), `VaderSharp2`, JWT Bearer auth, built-in rate limiting
- **Frontend**: React 19, TypeScript, Vite, React Router, `@tabler/icons-react`
- **Tests**: xUnit, EF Core InMemory (`Crestline.Tests`)
- **AWS Free-Plan Services & AI**: Amazon EC2 (`t3.micro`), Amazon RDS (PostgreSQL `db.t4g.micro`), Amazon S3, Amazon CloudFront, Amazon SES, Amazon SNS, Amazon ECR, plus Groq / Google Gemini free-tier LLM API and VADER NLP

## Project Structure

```text
CrestlineBanking.sln
Crestline.Api/              ASP.NET Core Web API host, middleware, controllers
Crestline.Core/             Domain entities, enums, DTOs, options, service contracts
Crestline.Infrastructure/   EF Core AppDbContext, migrations, AWS SDK services, dev fallbacks
Crestline.Tests/            xUnit unit tests for KYC, review workflow, and AI parsing
client/                     React + TypeScript (Vite) single-page application
aws/                        Least-privilege IAM policy template
docs/                       Architecture and AWS deployment documentation
Dockerfile                  Multi-stage production API container
amplify.yml                 AWS Amplify build specification
docker-compose.yml          Local PostgreSQL and optional containerized API stack
```

## Local Development Setup

### Prerequisites
- .NET 8 SDK (`dotnet --version`)
- Node.js 20+ and npm (`node -v`, `npm -v`)
- Docker Desktop (for local PostgreSQL 16)

### 1. Start PostgreSQL

```bash
docker compose up -d
```

### 2. Configure Backend Settings

Copy `Crestline.Api/appsettings.example.json` to `Crestline.Api/appsettings.Development.json` (gitignored) and set local values:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=crestline;Username=crestline_app;Password=crestline_dev_password"
  },
  "Jwt": {
    "Issuer": "Crestline.Api",
    "Audience": "Crestline.Client",
    "SigningKey": "replace-with-a-32-char-minimum-development-secret",
    "AccessTokenMinutes": 60
  },
  "Seed": {
    "DefaultPassword": "CrestlineDev!2026"
  },
  "AWS": {
    "Region": "us-east-1",
    "S3BucketName": "crestline-kyc-documents-dev",
    "SesSenderEmail": "notifications@crestlinebank.in",
    "UseLocalStorageFallback": true,
    "UseLocalNotificationFallback": true
  },
  "AiAssistant": {
    "Provider": "Local",
    "ApiKey": "",
    "Model": "llama-3.3-70b-versatile",
    "FallbackToLocalOnError": true
  }
}
```

### 3. Apply Migrations & Run the API

```bash
dotnet ef database update --project Crestline.Infrastructure --startup-project Crestline.Api
dotnet run --project Crestline.Api
```

The API listens on `http://localhost:5021`, exposes Swagger UI at `/swagger` in Development, and reports health at `GET /api/health`.

### 4. Configure & Run the Frontend

```bash
cd client
cp .env.example .env.local
# Update VITE_API_BASE_URL=http://localhost:5021 to match Crestline.Api launchSettings
npm install
npm run dev
```

The Vite dev server runs on `http://localhost:5173`.

### Portal Entry Routes & Seeded Development Accounts

- **Customer Login:** `http://localhost:5173/login`
- **Staff & Underwriting Login (`Admin` & `SupportAgent`):** `http://localhost:5173/admin/login`

When `Seed:DefaultPassword` is set in Development (`Crestline.Api/appsettings.Development.json` or `docker-compose.yml`), startup seeding creates these test accounts:

| Role | Email | Local Dev Password (`Seed:DefaultPassword`) | Purpose |
| --- | --- | --- | --- |
| `Admin` | `admin@crestlinebank.in` | `CrestlineDev!2026` | Underwriting decisions (`/review`), KYC verification, and Support Desk |
| `SupportAgent` | `support@crestlinebank.in` | `CrestlineDev!2026` | Review queue and Support Desk AI workbench (`/support-desk`) |
| `Customer` | `rohan.verma@meridianlogistics.in` | `CrestlineDev!2026` | Sample customer linked to seeded support tickets (`SUP-2026-10001..10003`) |

### Email Validation Policy (`Auth:EmailPolicy`)

- **Customer Portal (`/register`):** Accepts valid personal (Gmail, Outlook, Yahoo, iCloud, Proton, etc.) and corporate email addresses. Rejects disposable/temporary and placeholder domains listed under `Auth:EmailPolicy:BlockedDisposableAndFakeDomains` (including subdomains), and verifies domain DNS resolution when `Auth:EmailPolicy:VerifyDomainDns` is `true` so non-existent/random domains fail immediately. When `Auth:EmailPolicy:CustomerAllowedDomains` is populated, only explicitly listed domains are accepted.
- **Staff Portal (`/admin/login`):** Strictly requires an official `@crestlinebank.in` email (`Auth:EmailPolicy:StaffAllowedDomains`) for `Admin` and `SupportAgent` accounts.

## Environment Variables Reference

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string (`SSL Mode=Require` for Amazon RDS) |
| `Database__AutoMigrate` | Set `"true"` to run `Database.MigrateAsync()` on container startup (default `"false"`) |
| `Jwt__Issuer` | JWT issuer claim |
| `Jwt__Audience` | JWT audience claim |
| `Jwt__SigningKey` | Symmetric HMAC-SHA256 key (minimum 32 characters) |
| `Cors__AllowedOrigins__0` | Allowed frontend origin (e.g., Amplify app URL) |
| `AWS__Region` | AWS region (e.g., `us-east-1`) |
| `AWS__S3BucketName` | Private Amazon S3 bucket for KYC documents |
| `AWS__SesSenderEmail` | Verified Amazon SES sender address |
| `AWS__SnsTopicArn` | Optional Amazon SNS topic ARN for application decision events |
| `AWS__UseLocalStorageFallback` | `false` in production; `true` stores KYC files under `local-kyc-storage/` |
| `AWS__UseLocalNotificationFallback` | `false` in production; `true` logs decision emails locally |
| `AiAssistant__Provider` | `Groq`, `Gemini`, or `Local` (in-process VADER + local rule drafts) |
| `AiAssistant__ApiKey` | Free-tier API key for Groq or Google Gemini (set on server via env var, never committed) |
| `AiAssistant__Model` | Optional model override (defaults: `llama-3.3-70b-versatile` for Groq, `gemini-2.5-flash` for Gemini) |
| `AiAssistant__FallbackToLocalOnError` | `true` to degrade gracefully to local drafts if an upstream API key is missing or rate-limited |
| `Seed__EnableOnStartup` | Set `"true"` only if initial admin/agent demo accounts should be seeded on production startup |
| `VITE_API_BASE_URL` | Frontend build/runtime API base URL |

## Running Tests & Builds

```bash
dotnet build CrestlineBanking.sln -c Release
dotnet test CrestlineBanking.sln
cd client && npm run build
```

## Deployment Overview

Production deployment runs on the AWS Free Plan: `Crestline.Api` containerized via [Dockerfile](Dockerfile) on Amazon EC2 (`t3.micro`) behind Nginx + Amazon CloudFront HTTPS, Amazon RDS (`db.t4g.micro`) for PostgreSQL, Amazon S3/SES/SNS with IAM permissions from [aws/iam-policy-example.json](aws/iam-policy-example.json), and `client/` served from Amazon S3 + CloudFront (or AWS Amplify via [amplify.yml](amplify.yml)). See [docs/aws-deployment.md](docs/aws-deployment.md) for step-by-step instructions.
