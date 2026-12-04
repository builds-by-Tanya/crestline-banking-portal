# System Architecture

Crestline Banking Portal separates the customer-facing onboarding flow from the internal support workbench while sharing a single ASP.NET Core backend and AWS cloud footprint.

## Solution Layers

- **Crestline.Api**: HTTP transport layer, request validation, JWT authentication middleware, CORS configuration, and endpoint routing.
- **Crestline.Core**: Domain entities, application DTOs, configuration models (`AwsOptions`), and infrastructure service interfaces.
- **Crestline.Infrastructure**: Entity Framework Core `DbContext` targeting PostgreSQL and typed wrappers over AWS SDK clients.
- **client/**: React + TypeScript single-page application bundled with Vite, organized around utilitarian design tokens (`client/src/styles/tokens.css`).

## AWS Services

All cloud dependencies run exclusively on AWS:

| Capability | AWS Service | Planned Usage |
| --- | --- | --- |
| Primary Database | Amazon RDS (PostgreSQL) | Customer profiles, product applications, KYC metadata, and support tickets |
| Document Storage | Amazon S3 | Encrypted storage and pre-signed upload/download URLs for KYC verification files |
| Notifications | Amazon SES & Amazon SNS | Transactional approval/rejection emails and internal event fan-out |
| AI Summarization & Drafting | Amazon Bedrock | Ticket summarization, suggested agent replies, and next-best action prompts |
| Sentiment Analysis | Amazon Comprehend | Customer message sentiment classification for queue prioritization |

## Planned Modules

### Customer Portal

1. **Identity & Profiles**: Registration, login, and JWT issuance.
2. **Product Applications**: Checking, savings, and credit product intake with deterministic state transitions.
3. **KYC Document Intake**: Client-side file submission via short-lived S3 pre-signed URLs so binary documents do not transit the API server.
4. **Status & Alerts**: Real-time application status view paired with SES/SNS outbound notifications on state changes.

### Support Desk

1. **Case Queue**: Triage view sorted by SLA and Comprehend sentiment score.
2. **Agent Assist**: On-demand Bedrock summary, policy-grounded reply draft, and next-best action checklist.
