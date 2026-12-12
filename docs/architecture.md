# System Architecture

Crestline Banking Portal separates the customer-facing onboarding flow from the internal support workbench while sharing a single ASP.NET Core backend and an AWS Free-Plan compatible cloud footprint.

## Solution Layers

- **Crestline.Api**: HTTP transport layer, request validation, JWT authentication middleware, CORS configuration, and endpoint routing.
- **Crestline.Core**: Domain entities, application DTOs, configuration models (`AwsOptions`, `AiAssistantOptions`), and infrastructure service interfaces.
- **Crestline.Infrastructure**: Entity Framework Core `DbContext` targeting PostgreSQL, AWS SDK clients (S3, SES, SNS), VADER NLP sentiment analysis, and free-tier LLM reasoning client.
- **client/**: React + TypeScript single-page application bundled with Vite (`client/src/styles/tokens.css`).

## Cloud & AI Services

| Capability | Provider / Service | Usage |
| --- | --- | --- |
| Primary Database | Amazon RDS (PostgreSQL `db.t4g.micro`) | Customer profiles, product applications, KYC metadata, and support tickets |
| Document Storage | Amazon S3 | Encrypted storage (`AES256`) and pre-signed download URLs for KYC verification files |
| Notifications | Amazon SES & Amazon SNS | Transactional approval/rejection emails and internal decision event fan-out |
| Compute & Reverse Proxy | Amazon EC2 (`t3.micro`) + Docker + Nginx | Runs `Crestline.Api` container behind Nginx + CloudFront HTTPS |
| Frontend Hosting | Amazon S3 + CloudFront (or AWS Amplify) | Serves the static React/Vite SPA with HTTPS and SPA routing |
| Sentiment Analysis | `VaderSharp2` (In-Process NLP) | Zero-cost local VADER sentiment scoring (`Positive`, `Negative`, `Neutral`, `Mixed`) |
| Ticket Summarization & Drafting | Groq or Google Gemini Free Tier (`FreeTierLlmReasoningClient`) | Structured ticket summaries, tone-aware drafts, and next-best actions with local rule fallback |

## Modules

### Customer Portal

1. **Identity & Profiles**: Registration, login, and JWT issuance.
2. **Product Applications**: Checking, savings, credit card, loan, and term deposit intake with deterministic state transitions.
3. **KYC Document Intake**: Validated `.pdf`/`.jpg`/`.png` uploads stored privately in Amazon S3 with short-lived pre-signed download URLs.
4. **Status & Alerts**: Real-time application status timeline paired with SES/SNS outbound notifications on state changes.

### Support Desk

1. **Case Queue**: Triage view sorted by priority, status, and VADER NLP sentiment score.
2. **Agent Assist**: On-demand summary, policy-grounded INR reply draft, and next-best action checklist via Groq/Gemini free tier or local deterministic fallback.
