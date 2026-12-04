# Crestline Banking Portal

Full-stack retail banking customer portal and internal support workbench built with ASP.NET Core (.NET 10), React, TypeScript, and AWS managed services.

## Planned Scope

1. **Customer Portal**
   - Customer registration, profile management, and JWT authentication
   - Retail banking product applications and status tracking
   - KYC document upload backed by Amazon S3
   - Application decision notifications via Amazon SES and Amazon SNS

2. **Internal Support Desk**
   - Support ticket summarization via Amazon Bedrock
   - Customer sentiment scoring via Amazon Comprehend
   - Drafted agent responses and next-best action recommendations

## Repository Structure

```text
CrestlineBanking.sln
Crestline.Api/              ASP.NET Core Web API host, middleware, endpoints
Crestline.Core/             Domain entities, DTOs, options, service interfaces
Crestline.Infrastructure/   EF Core persistence (RDS PostgreSQL) and AWS clients
client/                     React + TypeScript (Vite) frontend application
docs/                       Architecture and design notes
```

## Prerequisites

- .NET 10 SDK (`dotnet --version`)
- Node.js 20+ and npm (`node -v`, `npm -v`)
- PostgreSQL instance (local for development, Amazon RDS for deployment)
- AWS credentials configured for S3, SES/SNS, Bedrock, and Comprehend when integrating cloud services

## Local Setup

### 1. Backend Configuration

Copy the configuration template and provide local database, JWT, and AWS values:

```bash
cp Crestline.Api/appsettings.example.json Crestline.Api/appsettings.Development.json
```

`Crestline.Api/appsettings.Development.json` is gitignored and should never be committed with real secrets.

### 2. Run the API

```bash
dotnet restore
dotnet run --project Crestline.Api
```

The API listens on `http://localhost:5021` by default and exposes `GET /api/health`.

### 3. Run the Frontend

```bash
cd client
npm install
npm run dev
```

The Vite dev server runs on `http://localhost:5173`. Override the API base URL if needed via `VITE_API_URL` in `client/.env.local`.

## Build Verification

```bash
dotnet build CrestlineBanking.sln
cd client && npm run build
```
