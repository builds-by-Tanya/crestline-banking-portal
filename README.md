<div align="center">
  <h1>
    <img src="client/public/favicon.svg" width="22" height="22" alt="Crestline Mark" />
    Crestline Banking Portal
  </h1>
  <p>
    A full-stack retail banking customer onboarding portal and internal support workbench built with ASP.NET Core 8, React, TypeScript, PostgreSQL, and AWS.
  </p>
  <p>
    <a href="https://main.duii2yibypopu.amplifyapp.com">Live Portal</a>
    &middot;
    <a href="docs/architecture.md">System Architecture</a>
    &middot;
    <a href="docs/aws-deployment.md">AWS Deployment Guide</a>
  </p>
</div>

---

## Table of Contents

- [Features](#features)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
- [Environment Configuration](#environment-configuration)
- [Running Tests & Builds](#running-tests--builds)
- [Cloud & Deployment Overview](#cloud--deployment-overview)
- [Contributing](#contributing)

---

## Features

- **Customer Onboarding & Profiles:** JWT Bearer authentication, customer registration with domain/DNS email verification (`Auth:EmailPolicy`), and Indian profile validation (`+91` mobile numbers, 6-digit PIN codes, INR income, 18+ age check).
- **Banking Product Catalog & Applications:** Browse retail banking products (`SavingsAccount`, `CheckingAccount`, `CreditCard`, `PersonalLoan`, `TermDeposit`) in INR (`₹`), submit applications, and track chronological progress (`Submitted -> UnderReview -> Approved / Rejected`).
- **Private KYC Document Management:** Upload `.pdf`, `.jpg`, and `.png` documents up to `5 MB` with server-side magic-byte inspection, stored privately in Amazon S3 (`AES256`) with short-lived pre-signed download URLs.
- **Underwriting Review & Notifications:** Role-gated internal review queue for verifying KYC documents and issuing approval/rejection decisions with in-app notification tracking and Amazon SES/SNS delivery.
- **Customer Support & Agent Workbench:** Ticketing linked to product applications with internal notes, status/priority management, in-process VADER NLP customer sentiment scoring, and free-tier LLM ticket summarization, tone-controlled reply drafting (`Standard`, `Concise`, `DeEscalation`), and next-best actions.

---

## Tech Stack

- **Backend:** ASP.NET Core Web API (.NET 8), Entity Framework Core 8, Npgsql (PostgreSQL), JWT Bearer auth, ASP.NET Core rate limiting
- **Frontend:** React 19, TypeScript, Vite, React Router, `@tabler/icons-react`
- **NLP & AI Assistant:** `VaderSharp2` (in-process VADER sentiment analysis), Groq / Google Gemini free-tier REST client with deterministic local fallback
- **Cloud Services (AWS):** Amazon EC2, Amazon RDS (PostgreSQL), Amazon S3, Amazon SES, Amazon SNS, AWS Amplify Hosting
- **Testing:** xUnit, EF Core InMemory (`Crestline.Tests`)

---

## Project Structure

```text
CrestlineBanking.sln
Crestline.Api/              ASP.NET Core Web API host, middleware, controllers
Crestline.Core/             Domain entities, enums, DTOs, options, service interfaces
Crestline.Infrastructure/   EF Core AppDbContext, migrations, AWS SDK services, NLP/LLM clients
Crestline.Tests/            xUnit tests for KYC validation, review transitions, email policy, and AI/NLP
client/                     React + TypeScript (Vite) single-page application
aws/                        Least-privilege IAM policy template
deploy/                     EC2 bootstrap and reverse-proxy configuration scripts
docs/                       Architecture and AWS Free-Plan deployment guides
Dockerfile                  Multi-stage production API container
amplify.yml                 AWS Amplify build specification
docker-compose.yml          Local PostgreSQL 16 and optional containerized API stack
```

---

## Getting Started

### Prerequisites

- .NET 8 SDK (`dotnet --version`)
- Node.js 20+ and npm (`node -v`, `npm -v`)
- Docker Desktop (for local PostgreSQL 16)

### 1. Clone the repository

```bash
git clone https://github.com/builds-by-Tanya/crestline-banking-portal.git
cd crestline-banking-portal
```

### 2. Start PostgreSQL

```bash
docker compose up -d
```

### 3. Configure the backend

Copy `Crestline.Api/appsettings.example.json` to `Crestline.Api/appsettings.Development.json` (gitignored) and supply local development values:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=crestline;Username=crestline_app;Password=crestline_dev_password"
  },
  "Jwt": {
    "Issuer": "Crestline.Api",
    "Audience": "Crestline.Client",
    "SigningKey": "REPLACE_WITH_32_PLUS_CHAR_SECRET_KEY",
    "AccessTokenMinutes": 60
  },
  "Seed": {
    "EnableOnStartup": true,
    "DefaultPassword": "REPLACE_WITH_LOCAL_DEV_PASSWORD"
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

### 4. Apply migrations and run the API

```bash
dotnet ef database update --project Crestline.Infrastructure --startup-project Crestline.Api
dotnet run --project Crestline.Api
```

The API listens on `http://localhost:5021`, exposes Swagger UI at `/swagger` in Development, and reports health at `GET /api/health`.

### 5. Install dependencies and run the frontend

```bash
cd client
cp .env.example .env.local
# Update VITE_API_BASE_URL=http://localhost:5021 if needed
npm install
npm run dev
```

Open [http://localhost:5173](http://localhost:5173) in your browser to view the application.

---

## Environment Configuration

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string (`SSL Mode=Require` for Amazon RDS) |
| `Database__AutoMigrate` | Set `"true"` to run `Database.MigrateAsync()` on container startup (default `"false"`) |
| `Jwt__Issuer` | JWT issuer claim |
| `Jwt__Audience` | JWT audience claim |
| `Jwt__SigningKey` | Symmetric HMAC-SHA256 key (minimum 32 characters) |
| `Cors__AllowedOrigins__0` | Allowed frontend origin |
| `AWS__Region` | AWS region (e.g., `us-east-1`) |
| `AWS__S3BucketName` | Private Amazon S3 bucket for KYC documents |
| `AWS__SesSenderEmail` | Verified Amazon SES sender address |
| `AWS__SnsTopicArn` | Optional Amazon SNS topic ARN for decision events |
| `AWS__UseLocalStorageFallback` | `false` in production; `true` stores KYC files under `local-kyc-storage/` |
| `AWS__UseLocalNotificationFallback` | `false` in production; `true` logs decision emails locally |
| `AiAssistant__Provider` | `Groq`, `Gemini`, or `Local` (in-process VADER + local rule drafts) |
| `AiAssistant__ApiKey` | Free-tier API key for Groq or Google Gemini (set via server environment variables) |
| `AiAssistant__Model` | Optional model override (e.g., `llama-3.3-70b-versatile` or `gemini-3.5-flash-lite`) |
| `AiAssistant__FallbackToLocalOnError` | `true` to degrade gracefully to local drafts if upstream LLM calls fail |
| `Seed__EnableOnStartup` | Set `"true"` only when initial demo seed accounts should be created on startup |
| `VITE_API_BASE_URL` | Frontend build/runtime API base URL |

---

## Running Tests & Builds

```bash
dotnet build CrestlineBanking.sln -c Release
dotnet test CrestlineBanking.sln
cd client && npm run build
```

---

## Cloud & Deployment Overview

Production deployment uses AWS Free-Plan services: `Crestline.Api` containerized via [Dockerfile](Dockerfile) on Amazon EC2 (`t3.micro`) behind Caddy HTTPS, Amazon RDS (`db.t4g.micro`) for PostgreSQL, Amazon S3/SES/SNS with scoped IAM permissions from [aws/iam-policy-example.json](aws/iam-policy-example.json), and `client/` hosted on AWS Amplify Hosting. See [docs/architecture.md](docs/architecture.md) and [docs/aws-deployment.md](docs/aws-deployment.md) for architecture and deployment details.

---

## Contributing

Contributions and issue reports are welcome. Please avoid committing local `.env*` files, `appsettings.Development.json`, or credentials in pull requests.
