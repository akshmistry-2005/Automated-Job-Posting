# Automated Job Posting & Recruitment Platform — Complete Project Handover

**Project Repository:** `Automated_Job_Posting` (Solution: `JobPlatform.slnx`)  
**Companion Public Career Website:** `Pravion technologies/apps/web` (`https://pravion-web.akshmistry00.workers.dev`)  
**Document Generated:** 2026-12-09  
**Target Audience:** Incoming Engineering, QA, and DevOps Team Members

---

## Table of Contents

- [PART 0: PROJECT OVERVIEW](#part-0-project-overview)
  - [0.1 What This Project Is & What Problem It Solves](#01-what-this-project-is--what-problem-it-solves)
  - [0.2 Who Uses It](#02-who-uses-it)
  - [0.3 Core Features & End-to-End User Flows](#03-core-features--end-to-end-user-flows)
  - [0.4 High-Level Architecture Diagram](#04-high-level-architecture-diagram)
- [PART 1: COMPLETE FOLDER AND FILE STRUCTURE](#part-1-complete-folder-and-file-structure)
  - [Section 1A: Full Tree View](#section-1a-full-tree-view)
  - [Section 1B: Folder-Wise Summary](#section-1b-folder-wise-summary)
  - [Section 1C: Detailed File-by-File Explanation](#section-1c-detailed-file-by-file-explanation)
- [PART 2: CONNECTIVITY AND DATA FLOW](#part-2-connectivity-and-data-flow)
  - [2.1 How the Whole System Connects](#21-how-the-whole-system-connects)
  - [2.2 Complete Table of All Built APIs](#22-complete-table-of-all-built-apis)
  - [2.3 External & Third-Party APIs and Services](#23-external--third-party-apis-and-services)
  - [2.4 Step-by-Step User Journeys & Sequence Diagrams](#24-step-by-step-user-journeys--sequence-diagrams)
  - [2.5 Database Schema, Relationships & ER Diagram](#25-database-schema-relationships--er-diagram)
  - [2.6 Authentication, Authorization, Multi-Tenancy & Security](#26-authentication-authorization-multi-tenancy--security)
  - [2.7 Environment Variables & Configuration Keys](#27-environment-variables--configuration-keys)
- [PART 3: TECH STACK](#part-3-tech-stack)
  - [3.1 Complete Technology Inventory with Versions](#31-complete-technology-inventory-with-versions)
  - [3.2 Detailed Explanation of Every Technology](#32-detailed-explanation-of-every-technology)
  - [3.3 Tech Stack Summary Table](#33-tech-stack-summary-table)
- [PART 4: ADDITIONS AND INTEGRATIONS](#part-4-additions-and-integrations)
  - [4.1 LinkedIn OAuth, PNG Job Card Template Engine & Auto-Posting](#41-linkedin-oauth-png-job-card-template-engine--auto-posting)
  - [4.2 Google Calendar & Google Meet Integration](#42-google-calendar--google-meet-integration)
  - [4.3 Transactional Email Outbox & Branded Template Engine](#43-transactional-email-outbox--branded-template-engine)
  - [4.4 Companion Career Website (`Pravion technologies`), Cloudflare Workers & Quick Tunnel](#44-companion-career-website-pravion-technologies-cloudflare-workers--quick-tunnel)
- [PART 5: SETUP, RUN AND DEPLOYMENT GUIDE](#part-5-setup-run-and-deployment-guide)
  - [5.1 Prerequisites & Local Environment Setup](#51-prerequisites--local-environment-setup)
  - [5.2 Running the Full Stack Locally](#52-running-the-full-stack-locally)
  - [5.3 Running All Automated Tests](#53-running-all-automated-tests)
  - [5.4 Building & Deploying to Cloudflare Workers + Tunnel](#54-building--deploying-to-cloudflare-workers--tunnel)
  - [5.5 Database Backup & Restore](#55-database-backup--restore)
- [PART 6: HANDOVER NOTES](#part-6-handover-notes)
  - [6.1 Known Limitations, Pending Improvements & Risky Areas](#61-known-limitations-pending-improvements--risky-areas)
  - [6.2 Team Handover FAQ](#62-team-handover-faq)
  - [6.3 Glossary of Technical Terms](#63-glossary-of-technical-terms)
  - [6.4 Completeness Verification Summary](#64-completeness-verification-summary)

---

## PART 0: PROJECT OVERVIEW

### 0.1 What This Project Is & What Problem It Solves

The **Automated Job Posting & Recruitment Platform** is a multi-tenant Applicant Tracking System (ATS) and recruitment automation suite. Think of an **ATS** like an organized digital hiring pipeline—similar to an assembly line for hiring—that replaces scattered spreadsheets, manual LinkedIn posts, manual Google Meet link creation, and copy-pasted emails.

Before this platform, an HR team had to manually write job posts on their company website, separately create a graphic and caption for LinkedIn, track applicants in spreadsheets, manually email candidates one by one, create Google Meet links by hand, and chase joining documents over email. This platform unifies the entire hiring lifecycle in one place:

1. **Create & Publish Jobs Once:** Draft a job, preview it, and confirm it. The job immediately appears on the public **Pravion Career Website**, receives tracked links for external portals, and—when LinkedIn is connected—automatically generates a branded PNG job card image + caption and posts it to LinkedIn.
2. **Track Application Sources:** Links generated for LinkedIn include `src=linkedin&utm_source=linkedin`, and Naukri links include `utm_source=naukri`, so HR can filter candidates by where they found the opening.
3. **Screen, Email & Interview:** Shortlist or reject candidates with audit history, send personalized bulk emails from reusable templates, and schedule **Online** (auto-creating Google Meet links) or **Offline** (office address) interviews in **IST (Indian Standard Time)**.
4. **Evaluate, Hire & Onboard:** Rate interviewed candidates, send offer letters with a joining date, and run a 3-document HR verification checklist (`ID_PROOF`, `EDUCATION`, `PREV_EMPLOYMENT`) before marking onboarding complete.

### 0.2 Who Uses It

| User Role | Application Used | What They Do |
| :--- | :--- | :--- |
| **HR / Recruiter (Admin)** | **HR Portal** (`web/hr-portal`, Angular SPA) | Logs in, configures company settings/SMTP/Google/LinkedIn/CORS, creates & confirms jobs, filters & shortlists applicants, sends emails, schedules interviews, hires candidates, and verifies onboarding documents. |
| **Job Applicant (Public Candidate)** | **Pravion Career Website** (`Pravion technologies/apps/web`, Angular SSR) | Browses open positions, searches/filters by department and location, opens job descriptions, and submits an application form with a PDF resume and PDF cover letter. |
| **External Systems (Automated)** | **Platform API** (`src/Platform.Api`, .NET 10) | Background email worker sends queued emails via SMTP; OAuth callbacks receive tokens from Google and LinkedIn; LinkedIn REST API publishes job posts. |

### 0.3 Core Features & End-to-End User Flows

Think of the platform like a busy restaurant:
- The **HR Portal** and **Career Website** are the **menus and order pads** the staff and customers look at.
- The **API (Application Programming Interface)** is the **waiter** carrying requests back and forth between the browser and the server.
- The **Platform Backend (.NET 10)** is the **kitchen**, enforcing business rules, encrypting secrets, generating PNG images, and saving records.
- **MySQL 8.0** is the **pantry and ledger**, storing every job, candidate, email queue row, and audit record.

Main end-to-end flows:
1. **Setup Flow:** HR logs in -> configures **Company Profile & Logo**, **SMTP Email**, **Google Calendar/Meet (OAuth)**, **LinkedIn Account (OAuth)**, **LinkedIn Post & Image Template**, **Email Templates**, and **Allowed Website Origins (CORS)**.
2. **Job Posting & LinkedIn Automation Flow:** HR creates a draft job (`JOB0001`, auto-numbered atomically) -> previews -> clicks **Confirm and Post** -> `CAREER_PAGE` goes `LIVE` immediately; if `LINKEDIN` is selected and connected, the backend renders a `1200x627` PNG card + caption with `?src=linkedin` apply link and publishes it directly to LinkedIn.
3. **Candidate Application Flow:** Candidate clicks the LinkedIn post link -> lands on `/careers/JOB0001/apply?src=linkedin&utm_source=linkedin` -> Career Website saves attribution in `sessionStorage` -> candidate uploads PDF resume + cover letter -> `POST /api/v1/public/jobs/JOB0001/applications` stores PDFs safely, creates `APP-2026-0001` labeled `LinkedIn`, and queues a confirmation email.
4. **Shortlist & Interview Flow:** HR filters applicants by `LinkedIn` -> shortlists candidates -> sends bulk shortlist email -> schedules Online/Offline interview (auto-creating a single Google Meet link per batch) -> candidates transition to `InterviewScheduled` and receive IST invite emails.
5. **Evaluation, Hire & Onboarding Flow:** HR saves interview rating (1–5) and notes -> clicks **Hire** -> enters joining date -> offer email is queued and an **Onboarding Case** with 3 required document slots is created -> HR uploads/verifies PDFs/images and marks onboarding complete.

### 0.4 High-Level Architecture Diagram

```mermaid
flowchart TB
    subgraph Users["Users & Browsers"]
        HR["HR Admin Browser\n(http://localhost:4300)"]
        Cand["Public Candidate Browser\n(https://pravion-web.akshmistry00.workers.dev\nor http://localhost:4000)"]
    end

    subgraph Frontends["Frontend Applications"]
        HRApp["HR Portal SPA\nAngular 21 + Tailwind v4\n(Automated_Job_Posting/web/hr-portal)"]
        CareerApp["Pravion Career Website SSR\nAngular 21 + @angular/ssr\nCloudflare Worker: pravion-web"]
    end

    subgraph Tunnel["Network Bridge (Remote Access)"]
        CF["Cloudflare Quick Tunnel\n(cloudflared -> localhost:3100)"]
    end

    subgraph Backend["Backend (.NET 10 Modular Clean Architecture)"]
        API["Platform.Api\nControllers, Auth Cookies, CSRF,\nCORS, Middleware, Outbox Worker\n(http://localhost:3100)"]
        App["Platform.Application\nServices, Validators, Template Renderers,\nLinkedIn Auto-Post & DTOs"]
        Domain["Platform.Domain\n23 Entities, 10 Enums,\nIST Helper, State Machines"]
        Infra["Platform.Infrastructure\nEF Core (Pomelo MySQL), Repositories,\nAES-GCM, Svg.Skia, MailKit, OAuth Clients"]
    end

    subgraph Storage["Data & Local Storage"]
        DB[("MySQL 8.0\njob_platform\n(127.0.0.1:3308)")]
        FS[("Local File Store\n./storage/tenant-N/")]
    end

    subgraph External["External Services"]
        Mail["SMTP Server / Mailpit\n(127.0.0.1:1025 | UI :8025)"]
        Google["Google OAuth 2.0 &\nCalendar v3 (Meet)"]
        LinkedIn["LinkedIn OAuth 2.0 &\nREST Images/Posts API"]
    end

    HR --> HRApp
    Cand --> CareerApp
    HRApp -- "Cookie + x-csrf-token\n/api/v1/admin/* & /auth/*" --> API
    CareerApp -- "HTTPS + x-tenant-slug: pravion\n/api/v1/public/*" --> CF
    CF --> API
    API --> App
    App --> Domain
    API --> Infra
    App --> Infra
    Infra --> DB
    Infra --> FS
    Infra -- "MailKit SMTP" --> Mail
    Infra -- "OAuth + Calendar API" --> Google
    Infra -- "OAuth + /rest/images + /rest/posts" --> LinkedIn
```

---

## PART 1: COMPLETE FOLDER AND FILE STRUCTURE

> **Skipped Auto-Generated / Dependency Folders:** The following generated or dependency directories are intentionally excluded from the tree and file-by-file sections: `node_modules/`, `bin/`, `obj/`, `dist/`, `.angular/`, `.git/`, `storage/`, `TestResults/`, `playwright-report/`, `blob-report/`, and `.vs/`. All **317** source, configuration, migration, documentation, asset, and test files in `Automated_Job_Posting` are listed below.

### Section 1A: Full Tree View

```text
Automated_Job_Posting/                                     [Config] Root repository for the .NET 10 ATS backend, HR Portal frontend, E2E tests, and Docker stack
├── .env                                                   [Config] Local gitignored environment variables (DB, encryption key, OAuth, seed credentials)
├── .env.example                                           [Config] Safe template listing required environment variables for local setup
├── .gitignore                                             [Config] Git ignore rules excluding build outputs, .env secrets, storage, and node_modules
├── Directory.Build.props                                  [Config] Shared MSBuild settings enforcing .NET 10, nullable types, and warnings-as-errors across all C# projects
├── docker-compose.yml                                     [DevOps/Deployment] Local Docker Compose stack defining MySQL 8.0 and Mailpit email-testing containers
├── dotnet-tools.json                                      [Config] Local .NET CLI tool manifest pinning dotnet-ef v9.0.0 for EF Core migrations
├── global.json                                            [Config] Pins the .NET 10.0.100 SDK version for builds and CLI commands
├── JobPlatform.slnx                                       [Config] Visual Studio / dotnet solution file grouping src/ and tests/ projects
│
├── docs/                                                  [Documentation] Operational guides and JSON API contract schemas
│   ├── runbook.md                                         [Documentation] Local startup order, OAuth setup notes, test commands, demo flow, and DB backup/restore guide
│   └── contracts/                                         [Documentation] JSON Schema (Draft 2020-12) files defining public REST API contracts
│       ├── application-result.schema.json                 [Documentation] Schema for 201 public job application response
│       ├── error-response.schema.json                     [Documentation] Schema for standard ApiErrorResponse envelope
│       ├── job-detail.schema.json                         [Documentation] Schema for public job detail endpoint response
│       ├── job-list-response.schema.json                  [Documentation] Schema for paginated public job list with department/location filters
│       ├── job-summary.schema.json                        [Documentation] Schema for individual job summary object in public lists
│       └── sitemap-data.schema.json                       [Documentation] Schema for public sitemap-data endpoint returning open job IDs and timestamps
│
├── e2e/                                                   [Testing] End-to-end browser test suite powered by Playwright
│   ├── package.json                                       [Testing] E2E npm manifest defining @playwright/test dependency and test:e2e script
│   ├── playwright.config.ts                               [Testing] Playwright configuration targeting HR Portal URL with trace-on-retry
│   └── tests/                                             [Testing] Browser E2E test specifications
│       └── recruitment-flow.spec.ts                       [Testing] End-to-end UI, Career Website, API health, and Mailpit smoke tests
│
├── src/                                                   [Backend] Production .NET 10 backend source code organized into 4 Clean Architecture projects
│   ├── Platform.Api/                                      [Backend / API] ASP.NET Core Web API host, controllers, middleware, CORS, and background worker
│   │   ├── appsettings.Development.json                   [Config] Development logging/DB/URL overrides for http://localhost:3100
│   │   ├── appsettings.json                               [Config] Base ASP.NET Core logging, AllowedHosts, and default Cors:PortalOrigin settings
│   │   ├── Platform.Api.csproj                            [Config] Web API project file referencing Application, Infrastructure, OpenAPI, EF Design, and Serilog
│   │   ├── Program.cs                                     [Backend / API] Application bootstrapper: .env loader, Serilog, auth cookies, CORS, DI, seeding CLI, and HTTP pipeline
│   │   ├── Controllers/                                   [API] HTTP REST controllers exposing admin, auth, health, and public endpoints
│   │   │   ├── AdminApplicationsController.cs             [API] Admin endpoints for posted jobs, candidate lists, detail, resume/cover downloads, shortlist, reject, delete
│   │   │   ├── AdminEmailAndTemplatesController.cs        [API] Admin endpoints for SMTP setup, checklist, placeholders, email templates, shortlist emails, and email log
│   │   │   ├── AdminEvaluationAndOnboardingController.cs  [API] Admin endpoints for interview evaluation, hiring/offers, and onboarding document verification
│   │   │   ├── AdminGoogleController.cs                   [API / Integration] Admin endpoints for Google OAuth status, connect URL, anonymous callback, and disconnect
│   │   │   ├── AdminInterviewsController.cs               [API] Admin endpoints for interview email preview, batch scheduling (Meet/Offline), and interview schedule list
│   │   │   ├── AdminJobsController.cs                     [API] Admin endpoints for next job ID, CRUD drafts, preview, confirm/post, and close job
│   │   │   ├── AdminLinkedInController.cs                 [API / Integration] Admin endpoints for LinkedIn OAuth, post/image template CRUD, preview, job PNG, and publish
│   │   │   ├── AdminPlatformPostingController.cs          [API] Admin endpoints for platform posting cards, manual mark-posted, and tenant audit logs
│   │   │   ├── AdminSettingsController.cs                 [API / Config] Admin endpoints for company profile, company logo upload/download, and allowed CORS origins
│   │   │   ├── AuthController.cs                          [API / Authentication] Auth endpoints for login, logout, current user (/me), and change-password with CSRF cookie issuance
│   │   │   ├── HealthController.cs                        [API] Anonymous /health endpoint verifying MySQL connectivity and email outbox queue metrics
│   │   │   ├── PublicApplyController.cs                   [API] Public multipart/form-data endpoint for submitting candidate job applications with PDF uploads
│   │   │   └── PublicJobsController.cs                    [API] Public cached endpoints for listing open jobs, viewing job details, and fetching sitemap data
│   │   ├── Cors/                                          [Backend / API] Dynamic CORS policy providers
│   │   │   └── PublicTenantCorsPolicyProvider.cs          [Backend / API] Dynamically validates public API Origin headers against tenant_origins in MySQL
│   │   ├── HostedServices/                                [Backend / Integration] Long-running background workers
│   │   │   └── OutboxEmailBackgroundService.cs            [Backend / Integration] Polls email_outbox every 3s and dispatches queued emails via OutboxEmailProcessor
│   │   ├── Middleware/                                    [Backend / API] Cross-cutting HTTP request pipeline components
│   │   │   ├── CorrelationIdMiddleware.cs                 [Backend / Utilities] Reads or generates X-Correlation-Id header and enriches Serilog LogContext
│   │   │   ├── ExceptionHandlingMiddleware.cs             [Backend / API] Catches DomainException and unhandled errors to return standard JSON ApiErrorResponse
│   │   │   └── TenantAndCsrfMiddleware.cs                 [Backend / Authentication] Resolves tenant context from x-tenant-slug or auth claims and enforces double-submit CSRF
│   │   └── Properties/                                    [Config] Local IDE/dotnet run launch profiles
│   │       └── launchSettings.json                        [Config] Defines Development profile listening on http://localhost:3100
│   │
│   ├── Platform.Application/                              [Backend] Business logic layer: services, DTOs, FluentValidation rules, template renderers, and interfaces
│   │   ├── DependencyInjection.cs                         [Backend / Config] Registers all application services, FluentValidation validators, renderers, and adapters
│   │   ├── Platform.Application.csproj                    [Config] Application layer project file referencing Platform.Domain and FluentValidation
│   │   ├── Common/                                        [Backend] Shared application contracts and models
│   │   │   ├── Interfaces/                                [Backend] Abstraction interfaces implemented by Infrastructure
│   │   │   │   ├── IApplyRateLimiter.cs                   [Backend] Interface for public apply IP rate limiting
│   │   │   │   ├── IAuditLogger.cs                        [Backend] Interface for recording tenant audit log events
│   │   │   │   ├── IClock.cs                              [Utilities] Testable UTC clock interface
│   │   │   │   ├── IEmailContracts.cs                     [Integration] Interfaces for secret encryption and SMTP email sending
│   │   │   │   ├── IFileStore.cs                          [Backend] Interface for tenant-scoped binary file storage
│   │   │   │   ├── IGoogleContracts.cs                    [Integration] Interfaces and DTOs for Google OAuth and Google Calendar Meet creation
│   │   │   │   ├── IHtmlSanitizerService.cs               [Utilities] Interface for HTML XSS sanitization and plain-text conversion
│   │   │   │   ├── ILinkedInContracts.cs                  [Integration] Interfaces and DTOs for LinkedIn OAuth, REST post client, and SVG-to-PNG renderer
│   │   │   │   ├── ILoginThrottleService.cs               [Authentication] Interface for brute-force login throttling
│   │   │   │   ├── IPasswordHashService.cs                [Authentication] Interface for password hashing and verification
│   │   │   │   ├── IRepositories.cs                       [Database] Interfaces for auth, tenant, and atomic counter repositories
│   │   │   │   └── ITenantContext.cs                      [Authentication] Scoped holder interface for current TenantId and TenantSlug
│   │   │   └── Models/                                    [Backend] Shared application response models
│   │   │       └── ErrorResponse.cs                       [API] Standard ApiErrorResponse and ApiErrorDetail records
│   │   └── Features/                                      [Backend] Vertical feature slices containing services, DTOs, and validators
│   │       ├── Applications/                              [Backend] Applicant review, shortlisting, rejection, and deletion logic
│   │       │   ├── AdminApplicationsDtos.cs               [Backend] DTOs and IAdminApplicationsRepository/Service interfaces
│   │       │   └── AdminApplicationsService.cs            [Backend] Lists posted jobs/applications, manages shortlist/reject transitions, downloads & deletes files
│   │       ├── Auth/                                      [Authentication] Login, current user, and password change logic
│   │       │   ├── AuthDtos.cs                            [Authentication] LoginRequest, ChangePasswordRequest, and CurrentUserDto records
│   │       │   ├── AuthService.cs                         [Authentication] Validates credentials, checks login throttle, updates last login, audits auth events
│   │       │   ├── AuthValidators.cs                      [Authentication] FluentValidation rules for login and password change
│   │       │   └── IAuthService.cs                        [Authentication] Service interface for authentication operations
│   │       ├── Emails/                                    [Integration] SMTP settings, email templates, shortlist bulk send, and outbox retry
│   │       │   ├── EmailDtos.cs                           [Integration] Email DTOs, ITemplateRenderer, IEmailRepository, and IEmailService interfaces
│   │       │   ├── EmailService.cs                        [Integration] Encrypts SMTP secrets, tests SMTP, seeds/renders templates, queues outbox emails
│   │       │   ├── EmailValidators.cs                     [Integration] FluentValidation rules for SMTP connection, email templates, and shortlist bulk email
│   │       │   └── TemplateRenderer.cs                    [Integration] Token validator/renderer for 16 placeholders plus branded HTML email wrapper
│   │       ├── EvaluationAndOnboarding/                   [Backend] Post-interview evaluation, hiring/offer letters, and document verification
│   │       │   ├── EvalAndOnboardingDtos.cs               [Backend] DTOs and repository/service interfaces for evaluation, offers, and onboarding
│   │       │   ├── EvaluationService.cs                   [Backend] Saves 1-5 ratings/notes, previews offers, hires candidates, creates onboarding cases
│   │       │   └── OnboardingService.cs                   [Backend] Uploads/validates up to 5 files per doc, verifies/rejects docs, completes onboarding
│   │       ├── Interviews/                                [Integration] Google OAuth and interview scheduling (Online Meet / Offline)
│   │       │   ├── GoogleConnectionService.cs             [Integration] Manages Google OAuth state encryption, token exchange, status, and disconnect
│   │       │   ├── InterviewDtos.cs                       [Integration] DTOs and repository/service interfaces for Google connection and interviews
│   │       │   └── InterviewService.cs                    [Integration] Previews & schedules batch interviews in IST, creates Google Meet links, queues invites
│   │       ├── Jobs/                                      [Backend] Job posting CRUD, confirmation, and closing logic
│   │       │   ├── JobDtos.cs                             [Backend] DTOs and IJobRepository/IJobService interfaces
│   │       │   ├── JobService.cs                          [Backend] Creates drafts with atomic codes, parses experience, confirms jobs, triggers LinkedIn auto-post
│   │       │   └── JobValidators.cs                       [Backend] FluentValidation rules for job creation and updates
│   │       ├── LinkedIn/                                  [Integration] LinkedIn OAuth, customizable PNG/caption templates, and auto-posting
│   │       │   ├── LinkedInAutoPostService.cs             [Integration] Publishes PNG job card + caption on confirm/retry, refreshes tokens, logs failures
│   │       │   ├── LinkedInConnectionService.cs           [Integration] Manages LinkedIn OAuth state encryption, code exchange, status, and disconnect
│   │       │   ├── LinkedInDtos.cs                        [Integration] DTOs and repository/service interfaces for LinkedIn connection, templates, and publishing
│   │       │   ├── LinkedInTemplateRenderer.cs            [Integration] Generates default 1200x627 SVG cards, validates 10 placeholders, renders XML-safe SVG & captions
│   │       │   └── LinkedInTemplateService.cs             [Integration] Saves/previews LinkedIn templates and renders job-specific PNG images and captions
│   │       ├── PlatformPosting/                           [Integration] Multi-platform distribution previews, tracked links, and audit log viewer
│   │       │   ├── ManualPlatformAdapter.cs               [Integration] Adapter generating tracked apply URLs and plain-text copy for Career Page, LinkedIn, Naukri
│   │       │   ├── PlatformPostingDtos.cs                 [Integration] DTOs, IPlatformAdapter/Service/Repo interfaces, and ApplyLinkBuilder (?src=linkedin)
│   │       │   └── PlatformPostingService.cs              [Integration] Backfills platform post rows, returns LinkedIn template captions, marks manual URLs posted
│   │       ├── Public/                                    [Backend / API] Public career site job queries and application ingestion
│   │       │   ├── PublicApplyDtos.cs                     [Backend] DTOs and interfaces for public multipart job application submission
│   │       │   ├── PublicApplyService.cs                  [Backend] Enforces rate limit, honeypot, PDF magic bytes, duplicate check, stores files, queues confirmation
│   │       │   ├── PublicJobsDtos.cs                      [Backend] DTOs and interfaces for public job list, detail, and sitemap responses
│   │       │   └── PublicJobsService.cs                   [Backend] Queries open career-page jobs with search/filter/pagination and generates sitemap data
│   │       └── Setup/                                     [Backend / Config] Company profile, logo upload, CORS origins, and file signature validation
│   │           ├── FileSignatureChecker.cs                [Utilities] Validates PDF, PNG, and JPEG magic-byte headers against file extensions and MIME types
│   │           ├── ISetupService.cs                       [Backend] Service interface for company profile, logo, and CORS origin settings
│   │           ├── SetupDtos.cs                           [Backend] DTOs and ISetupRepository interface
│   │           ├── SetupService.cs                        [Backend] Updates company profile/pad-width, replaces logos safely, normalizes CORS origins
│   │           └── SetupValidators.cs                     [Backend] FluentValidation rules for company profile and allowed origin URLs
│   │
│   ├── Platform.Domain/                                   [Backend] Pure domain entities, enums, state machines, IST helper, and exceptions
│   │   ├── Platform.Domain.csproj                         [Config] Dependency-free domain project file
│   │   ├── Common/                                        [Backend] Shared domain base classes and helpers
│   │   │   ├── EntityBase.cs                              [Backend] Abstract base class providing long Id primary key
│   │   │   ├── IstTimeHelper.cs                           [Utilities] Converts IST dates/times to UTC, rejects past dates, formats IST display strings
│   │   │   └── ITenantOwned.cs                            [Backend] Marker interface enforcing TenantId on multi-tenant entities
│   │   ├── Entities/                                      [Database / Backend] 23 domain entity classes mapped to MySQL tables
│   │   │   ├── Application.cs                             [Database / Backend] Candidate application entity with code formatting, source derivation, and status state machine
│   │   │   ├── ApplicationStatusHistory.cs                [Database] Tracks every status change on an application with actor, note, and timestamp
│   │   │   ├── AuditLog.cs                                [Database] Immutable tenant audit log entry with actor, action, entity, JSON details, and IP
│   │   │   ├── Counter.cs                                 [Database] Per-tenant atomic sequence counter (JOB, APP-YYYY)
│   │   │   ├── EmailConnection.cs                         [Database / Integration] Per-tenant SMTP host, port, security mode, username, encrypted password, and test status
│   │   │   ├── EmailOutbox.cs                             [Database / Integration] Outbound email queue row with retry count, backoff schedule, and idempotency key
│   │   │   ├── EmailTemplate.cs                           [Database] Customizable email subject and HTML body per template type and tenant
│   │   │   ├── FileRecord.cs                              [Database] Metadata, SHA-256 hash, MIME type, and storage key for uploaded files
│   │   │   ├── GoogleConnection.cs                        [Database / Integration] Connected Google account email and encrypted OAuth refresh token
│   │   │   ├── Interview.cs                               [Database] Scheduled interview slot (Online/Offline), UTC timestamps, address/Meet link, Google event ID
│   │   │   ├── InterviewCandidate.cs                      [Database] Join entity linking an Interview to participating Applications and outbox email IDs
│   │   │   ├── Job.cs                                     [Database / Backend] Job posting entity with code formatting and DRAFT->OPEN->CLOSED state transitions
│   │   │   ├── JobPlatformPost.cs                         [Database / Integration] Per-platform status, external URL, last error, and posted timestamp for a job
│   │   │   ├── LinkedInConnection.cs                      [Database / Integration] Connected LinkedIn member ID, name, email, and encrypted access/refresh tokens
│   │   │   ├── LinkedInPostTemplate.cs                    [Database / Integration] Per-tenant LinkedIn caption template, SVG card template, and visual config JSON
│   │   │   ├── Offer.cs                                   [Database] Job offer record with joining date, rendered subject/body, and outbox link
│   │   │   ├── OnboardingEntities.cs                      [Database / Backend] OnboardingCase, OnboardingDocument, and OnboardingDocumentFile with verification rules
│   │   │   ├── Tenant.cs                                  [Database] Root tenant entity with slug, name, active flag, and JobIdPadWidth
│   │   │   ├── TenantOrigin.cs                            [Database / Config] Allowed CORS origin URL per tenant
│   │   │   ├── TenantSetting.cs                           [Database / Config] Company profile, HR contact info, logo file ID, and CareerSiteBaseUrl
│   │   │   └── User.cs                                    [Database / Authentication] HR portal user account with normalized email, password hash, and active status
│   │   ├── Enums/                                         [Backend] Domain enumerations stored as strings in MySQL
│   │   │   ├── ApplicationStatus.cs                       [Backend] Applied, Shortlisted, InterviewScheduled, Hired, Rejected
│   │   │   ├── EmailOutboxStatus.cs                       [Integration] Queued, Sending, Sent, Failed
│   │   │   ├── EmailTemplateType.cs                       [Integration] ApplicantConfirmation, Shortlist, Interview, OfferLetter
│   │   │   ├── FilePurpose.cs                             [Backend] RESUME, COVER_LETTER, ONBOARDING_DOC, LOGO
│   │   │   ├── InterviewMode.cs                           [Backend] Offline, Online
│   │   │   ├── JobPlatform.cs                             [Integration] CAREER_PAGE, LINKEDIN, NAUKRI
│   │   │   ├── JobStatus.cs                               [Backend] DRAFT, OPEN, CLOSED
│   │   │   ├── OnboardingEnums.cs                         [Backend] OnboardingCaseStatus, OnboardingDocType, OnboardingDocStatus
│   │   │   ├── PlatformPostStatus.cs                      [Integration] LIVE, READY_TO_POST, POSTED, FAILED
│   │   │   └── SmtpSecurityMode.cs                        [Integration] STARTTLS, SSL, NONE
│   │   └── Exceptions/                                    [Backend] Structured domain error types
│   │       └── DomainException.cs                         [Backend] Exception carrying machine Code, HttpStatus, Message, and optional Fields map
│   │
│   └── Platform.Infrastructure/                           [Backend / Database / Integration] EF Core persistence, MySQL migrations, crypto, storage, and external API clients
│       ├── DependencyInjection.cs                         [Backend / Config] Registers DbContext, encryption, MailKit, Google, LinkedIn, Svg.Skia, storage, security, and repos
│       ├── Platform.Infrastructure.csproj                 [Config] Infrastructure project referencing MySQL Pomelo, MailKit, HtmlSanitizer, Svg.Skia, Identity
│       ├── Email/                                         [Integration] SMTP sending and transactional outbox worker logic
│       │   ├── MailKitEmailSender.cs                      [Integration] Sends MIME HTML emails over SMTP using MailKit with STARTTLS/SSL/NONE
│       │   └── OutboxEmailProcessor.cs                    [Integration / Database] Claims due outbox rows with SKIP LOCKED, enforces idempotency and 3-attempt backoff
│       ├── Google/                                        [Integration] Google OAuth 2.0 and Calendar API clients
│       │   ├── GoogleCalendarService.cs                   [Integration] Creates Google Calendar events with auto-generated Google Meet links
│       │   └── GoogleOAuthClient.cs                       [Integration / Authentication] Builds Google auth URL, exchanges OAuth codes, refreshes tokens, fetches email
│       ├── LinkedIn/                                      [Integration] LinkedIn OAuth 2.0, REST API client, and PNG renderer
│       │   ├── LinkedInOAuthClient.cs                     [Integration / Authentication] Builds LinkedIn auth URL, exchanges codes, refreshes tokens, reads OpenID userinfo
│       │   ├── LinkedInPostClient.cs                      [Integration] 3-step LinkedIn REST image upload + post creation with Little Text escaping
│       │   └── SvgImageRenderer.cs                        [Integration / Utilities] Converts rendered SVG XML into 1200x627 PNG bytes using Svg.Skia and SkiaSharp
│       ├── Persistence/                                   [Database] EF Core DbContext, design-time factory, seeder, migrations, and repositories
│       │   ├── DatabaseSeeder.cs                          [Database / Config] Applies pending migrations and seeds initial tenant, settings, origins, and HR user
│       │   ├── PlatformDbContext.cs                       [Database] EF Core context mapping 23 tables, global tenant query filters, and TenantId auto-stamping
│       │   ├── PlatformDbContextFactory.cs                [Database / Config] Design-time factory enabling dotnet ef migrations commands
│       │   ├── Migrations/                                [Database] EF Core code-first MySQL schema migration history
│       │   │   ├── 20261204112730_InitialFoundation.cs    [Database] Creates tenants, audit_logs, counters, tenant_origins, tenant_settings, users
│       │   │   ├── 20261204112730_InitialFoundation.Designer.cs [Database] EF Core metadata snapshot for InitialFoundation
│       │   │   ├── 20261204113830_AddFilesTable.cs        [Database] Creates files table for binary uploads
│       │   │   ├── 20261204113830_AddFilesTable.Designer.cs [Database] EF Core metadata snapshot for AddFilesTable
│       │   │   ├── 20261204115109_AddJobsTables.cs        [Database] Creates jobs and job_platform_posts tables
│       │   │   ├── 20261204115109_AddJobsTables.Designer.cs [Database] EF Core metadata snapshot for AddJobsTables
│       │   │   ├── 20261204120405_AddApplicationsTables.cs [Database] Creates applications and application_status_history tables
│       │   │   ├── 20261204120405_AddApplicationsTables.Designer.cs [Database] EF Core metadata snapshot for AddApplicationsTables
│       │   │   ├── 20261208152925_AddEmailTables.cs       [Database] Creates email_connections, email_outbox, and email_templates tables
│       │   │   ├── 20261208152925_AddEmailTables.Designer.cs [Database] EF Core metadata snapshot for AddEmailTables
│       │   │   ├── 20261208173005_AddGoogleAndInterviewTables.cs [Database] Creates google_connections, interviews, and interview_candidates tables
│       │   │   ├── 20261208173005_AddGoogleAndInterviewTables.Designer.cs [Database] EF Core metadata snapshot for AddGoogleAndInterviewTables
│       │   │   ├── 20261208174142_AddEvaluationAndOnboardingTables.cs [Database] Adds evaluation columns and creates offers + onboarding tables
│       │   │   ├── 20261208174142_AddEvaluationAndOnboardingTables.Designer.cs [Database] EF Core metadata snapshot for AddEvaluationAndOnboardingTables
│       │   │   ├── 20261209141028_AddLinkedInIntegration.cs [Database] Adds last_error to job_platform_posts and creates linkedin_connections/post_templates
│       │   │   ├── 20261209141028_AddLinkedInIntegration.Designer.cs [Database] EF Core metadata snapshot for AddLinkedInIntegration
│       │   │   └── PlatformDbContextModelSnapshot.cs      [Database] Current EF Core full model snapshot across all 23 entities
│       │   └── Repositories/                              [Database] Concrete EF Core / SQL data-access implementations
│       │       ├── AdminApplicationsRepository.cs         [Database] Queries/updates jobs, applications, counts, files, and cascade deletions
│       │       ├── ApplicationRepository.cs               [Database] Checks duplicates and persists new public applications and files
│       │       ├── AuditLogger.cs                         [Database] Persists structured tenant audit events to audit_logs
│       │       ├── AuthRepository.cs                      [Database / Authentication] Looks up users across tenants on login and updates hashes/timestamps
│       │       ├── CounterService.cs                      [Database] Generates atomic gap-free per-tenant sequences using SELECT ... FOR UPDATE
│       │       ├── EmailRepository.cs                     [Database / Integration] Persists email connections, templates, outbox rows, and checklist checks
│       │       ├── EvaluationAndOnboardingRepository.cs   [Database] Queries/persists evaluation ratings, offers, onboarding cases, documents, and files
│       │       ├── GoogleAndInterviewRepository.cs        [Database / Integration] Persists Google connections, interviews, candidates, and IST schedules
│       │       ├── JobRepository.cs                       [Database] Queries/persists tenant jobs, counter peeks, and platform post records
│       │       ├── LinkedInRepository.cs                  [Database / Integration] Persists LinkedIn connections, post templates, and platform post records
│       │       ├── PlatformPostingRepository.cs           [Database] Queries/updates job platform posts and recent tenant audit logs
│       │       ├── PublicJobsRepository.cs                [Database] Queries non-draft jobs for public career endpoints
│       │       ├── SetupRepository.cs                     [Database / Config] Updates tenant settings, logo file records, and allowed CORS origins
│       │       └── TenantRepository.cs                    [Database / Config] Resolves active tenants by slug and active CORS origins
│       ├── Security/                                      [Authentication / Utilities] Cryptography, throttling, sanitization, and tenant context
│       │   ├── AesGcmEncryptionService.cs                 [Authentication / Utilities] AES-256-GCM encryption/decryption for stored SMTP and OAuth secrets
│       │   ├── ApplyRateLimiter.cs                        [Utilities] In-memory IP rate limiter (20 requests / 15 min) for public apply
│       │   ├── HtmlSanitizerService.cs                    [Utilities] Allowlist HTML XSS sanitizer and AngleSharp plain-text extractor
│       │   ├── LoginThrottleService.cs                    [Authentication] In-memory brute-force protector (5 failed attempts -> 15 min lock)
│       │   ├── PasswordHashService.cs                     [Authentication] PBKDF2 password hashing via ASP.NET Core Identity PasswordHasher
│       │   └── TenantContext.cs                           [Authentication] Scoped per-request TenantId/TenantSlug holder
│       ├── Services/                                      [Utilities] Infrastructure system services
│       │   └── SystemClock.cs                             [Utilities] System UTC clock implementation of IClock
│       └── Storage/                                       [Backend] Binary file persistence
│           └── LocalFileStore.cs                          [Backend] Saves, reads, and deletes files on disk with path-traversal protection and SHA-256
│
├── tests/                                                 [Testing] Automated .NET unit, contract, and MySQL Testcontainers integration suites
│   ├── Platform.Api.IntegrationTests/                     [Testing] End-to-end HTTP integration tests and infrastructure unit tests
│   │   ├── Platform.Api.IntegrationTests.csproj           [Testing] Test project referencing Testcontainers.MySql, Respawn, Mvc.Testing, xUnit
│   │   ├── Applications/                                  [Testing] Pipeline integration tests
│   │   │   └── ApplicationsPipelineEndpointsTests.cs      [Testing] Tests resume download security, shortlisting, counts, and hard delete
│   │   ├── Auth/                                          [Testing] Authentication & CSRF integration tests
│   │   │   └── AuthEndpointsTests.cs                      [Testing] Tests login cookies, throttling, CSRF 403, /me 401, password change, logout
│   │   ├── Emails/                                        [Testing] Email outbox integration tests
│   │   │   └── EmailOutboxIntegrationTests.cs             [Testing] Tests confirmation enqueueing, 3x retry failure, requeue, and idempotency
│   │   ├── Evaluation/                                    [Testing] Evaluation & onboarding integration tests
│   │   │   └── EvaluationAndOnboardingIntegrationTests.cs [Testing] Tests hire -> onboarding creation, reject remark rule, doc upload, and completion
│   │   ├── Infrastructure/                                [Testing] Shared Testcontainers web factory
│   │   │   └── PlatformWebApplicationFactory.cs           [Testing] Boots MySQL 8 Testcontainer, runs migrations, resets DB with Respawn
│   │   ├── Interviews/                                    [Testing] Interview scheduling integration tests
│   │   │   └── InterviewsIntegrationTests.cs              [Testing] Tests batch Google Meet interview scheduling with fake Google clients
│   │   ├── Jobs/                                          [Testing] Job endpoints integration tests
│   │   │   └── JobEndpointsTests.cs                       [Testing] Tests 20-way parallel gap-free job IDs, HTML sanitization, lifecycle, and tenancy
│   │   ├── PlatformPosting/                               [Testing] Platform posting & health integration tests
│   │   │   └── PlatformPostingIntegrationTests.cs         [Testing] Tests platform post previews, mark-posted, and /health endpoint
│   │   ├── Public/                                        [Testing] Public API integration tests
│   │   │   ├── PublicApplyEndpointTests.cs                [Testing] Tests multipart PDF apply, duplicate 409, and closed job 409
│   │   │   └── PublicJobsEndpointsTests.cs                [Testing] Tests public listing filters, Cache-Control, closed detail, and dynamic CORS
│   │   ├── Setup/                                         [Testing] Setup endpoints integration tests
│   │   │   └── SetupEndpointsTests.cs                     [Testing] Tests company profile update, logo upload/download, and CORS origin updates
│   │   ├── Tenancy/                                       [Testing] Multi-tenancy isolation tests
│   │   │   └── TenancyIsolationTests.cs                   [Testing] Tests EF query filter isolation, unknown tenant 404, cross-tenant 404, correlation ID
│   │   ├── TestDoubles/                                   [Testing] Deterministic test doubles
│   │   │   └── FakeClock.cs                               [Testing] Controllable IClock implementation for time-based tests
│   │   └── Unit/                                          [Testing] Infrastructure component unit tests (Level=Unit)
│   │       ├── AesGcmEncryptionTests.cs                   [Testing] Verifies AES-GCM round-trip and unique nonces
│   │       ├── ApplyRateLimiterTests.cs                   [Testing] Verifies 20-request limit and 15-minute window reset
│   │       ├── GoogleClientsTests.cs                      [Testing] Verifies Google OAuth and Calendar Meet HTTP requests using stub handler
│   │       ├── HtmlSanitizerServiceTests.cs               [Testing] Verifies script/onerror/javascript stripping and plain text extraction
│   │       ├── LinkedInClientsTests.cs                    [Testing] Verifies Svg.Skia PNG output, LinkedIn OAuth, REST post upload, and Little Text escaping
│   │       ├── LocalFileStoreTests.cs                     [Testing] Verifies file save, SHA-256, read, and delete under tenant/purpose path
│   │       ├── LoginThrottleServiceTests.cs               [Testing] Verifies 5-attempt lockout and 15-minute expiry
│   │       ├── OutboxEmailProcessorTests.cs               [Testing] Verifies exponential backoff math and invalid key/tamper rejection
│   │       ├── PasswordHashServiceTests.cs                [Testing] Verifies salted password hashing and verification
│   │       └── TenantQueryFilterReflectionTests.cs        [Testing] Reflects over DbContext to prove every ITenantOwned entity has a query filter
│   ├── Platform.Application.Tests/                        [Testing] Unit tests for all Application services, validators, and renderers
│   │   ├── Platform.Application.Tests.csproj              [Testing] Application unit test project file
│   │   ├── Applications/
│   │   │   └── AdminApplicationsServiceTests.cs           [Testing] Tests counts, source filter, shortlist/reject history, and file deletion
│   │   ├── Auth/
│   │   │   ├── AuthServiceTests.cs                        [Testing] Tests login, throttle, anti-enumeration, password change, DI registration
│   │   │   └── AuthValidatorTests.cs                      [Testing] Tests login and password-change validators
│   │   ├── Emails/
│   │   │   ├── EmailServiceTests.cs                       [Testing] Tests SMTP encryption/test, templates, shortlist bulk send, retry, confirmations
│   │   │   └── TemplateRendererTests.cs                   [Testing] Tests placeholder replacement, HTML encoding, unknown/missing token errors
│   │   ├── Evaluation/
│   │   │   └── EvaluationServiceTests.cs                  [Testing] Tests evaluation notes, offer preview, hire transition, and vacancy warning
│   │   ├── Interviews/
│   │   │   ├── GoogleConnectionServiceTests.cs            [Testing] Tests Google OAuth state encryption, token storage, expiry, and disconnect
│   │   │   └── InterviewServiceTests.cs                   [Testing] Tests Online/Offline scheduling, rescheduling, manual links, and validations
│   │   ├── Jobs/
│   │   │   └── JobServiceAndValidatorTests.cs             [Testing] Tests job validation, sequential code generation, confirm/close lifecycle
│   │   ├── LinkedIn/
│   │   │   └── LinkedInFeatureTests.cs                    [Testing] Tests LinkedIn template rendering, src=linkedin URL, auto-post success/failure
│   │   ├── Onboarding/
│   │   │   └── OnboardingServiceTests.cs                  [Testing] Tests magic-byte checks, 5-file cap, reject-reset, and completion rules
│   │   ├── PlatformPosting/
│   │   │   ├── PlatformAdapterContractTestsBase.cs        [Testing] Contract tests for tracked apply URLs and initial platform statuses
│   │   │   └── PlatformPostingServiceTests.cs             [Testing] Tests previews, mark-posted URL validation, draft guard, and audit logs
│   │   ├── Public/
│   │   │   ├── PublicApplyServiceTests.cs                 [Testing] Tests PDF validation, duplicate/closed 409, honeypot, rate limit, confirmation enqueue
│   │   │   └── PublicJobsServiceTests.cs                  [Testing] Tests open career job filtering, summary truncation, closed detail, and sitemap
│   │   └── Setup/
│   │       └── SetupServiceAndValidatorTests.cs           [Testing] Tests company profile, pad width, origin normalization, logo magic bytes/replacement
│   ├── Platform.Contract.Tests/                           [Testing] JSON Schema contract verification against docs/contracts/
│   │   ├── Platform.Contract.Tests.csproj                 [Testing] Contract test project referencing NJsonSchema
│   │   └── PublicApiContractTests.cs                      [Testing] Validates serialized public API DTOs and website mock shapes against JSON schemas
│   └── Platform.Domain.Tests/                             [Testing] Pure domain model, helper, and state-machine unit tests
│       ├── Platform.Domain.Tests.csproj                   [Testing] Domain unit test project file
│       ├── ApplicationDomainTests.cs                      [Testing] Tests application codes, source derivation, and status transitions
│       ├── DomainModelTests.cs                            [Testing] Tests Tenant defaults, DomainException, ITenantOwned entities, FileRecord
│       ├── EmailEntityDomainTests.cs                      [Testing] Tests EmailConnection, EmailTemplate, and EmailOutbox entity models
│       ├── EvaluationAndOnboardingDomainTests.cs          [Testing] Tests IST future-date check, onboarding doc remarks, and completion rules
│       ├── InterviewDomainTests.cs                        [Testing] Tests IST slot conversion, past/inverted validation, and interview entities
│       └── JobDomainTests.cs                              [Testing] Tests job code padding and DRAFT->OPEN->CLOSED transitions
│
└── web/                                                   [Frontend] Frontend applications container
    └── hr-portal/                                         [Frontend] Angular 21 HR Admin Portal single-page application
        ├── .editorconfig                                  [Config] Editor formatting rules for Angular/TypeScript files
        ├── .gitignore                                     [Config] Git ignore rules for Angular build/cache/node_modules
        ├── .postcssrc.json                                [Config] PostCSS plugin configuration enabling Tailwind CSS v4
        ├── .prettierrc                                    [Config] Prettier formatting rules with Angular HTML parser
        ├── angular.json                                   [Config] Angular CLI workspace build, dev-server, and Vitest unit-test configuration
        ├── package.json                                   [Config] HR Portal npm scripts (start on port 4300, build, test) and package versions
        ├── package-lock.json                              [Config] Exact npm dependency lockfile for HR Portal
        ├── README.md                                      [Documentation] Default Angular CLI project commands README
        ├── tsconfig.app.json                              [Config] TypeScript compiler config for application source files
        ├── tsconfig.json                                  [Config] Strict base TypeScript & Angular compiler options
        ├── tsconfig.spec.json                             [Testing] TypeScript compiler config for Vitest unit tests
        ├── .vscode/                                       [Config] VS Code workspace settings for HR Portal
        │   ├── extensions.json                            [Config] Recommends Angular Language Service extension
        │   ├── launch.json                                [Config] Chrome debug launch configurations for ng serve and ng test
        │   ├── mcp.json                                   [Config] Registers Angular CLI MCP server for AI tooling
        │   └── tasks.json                                 [Config] VS Code background npm start and test task definitions
        ├── public/                                        [Assets] Static public assets served at root
        │   └── favicon.ico                                [Assets] HR Portal browser tab icon
        └── src/                                           [Frontend] HR Portal application source code
            ├── index.html                                 [Frontend] Root HTML5 document hosting <app-root>
            ├── main.ts                                    [Frontend] Angular standalone bootstrap entry point
            ├── styles.css                                 [Frontend] Tailwind v4 import plus custom design tokens, buttons, badges, inputs, and panels
            ├── test-setup.ts                              [Testing] Global Vitest timeout setup (20000ms)
            ├── environments/                              [Config] Environment configuration files
            │   ├── environment.development.ts             [Config] Development API base URL (http://localhost:3100) and app version
            │   └── environment.ts                         [Config] Default API base URL (http://localhost:3100) and app version
            └── app/                                       [Frontend] Angular application modules, core services, layout, shared UI, and feature pages
                ├── app.config.ts                          [Frontend] Root ApplicationConfig wiring router, HttpClient, and apiInterceptor
                ├── app.css                                [Frontend] Unused placeholder CSS file from Angular scaffolding
                ├── app.html                               [Frontend] Unused placeholder HTML template from Angular scaffolding
                ├── app.routes.ts                          [Frontend] Complete client-side routing table with authGuard and guestGuard
                ├── app.spec.ts                            [Testing] Smoke test verifying root App component mounts
                ├── app.ts                                 [Frontend] Root App component rendering <router-outlet />
                ├── core/                                  [Frontend / Authentication] Global auth state, guards, HTTP interceptor, and error extractor
                │   ├── auth/                              [Authentication] Session management and models
                │   │   ├── auth.models.ts                 [Authentication] TypeScript interfaces for CurrentUser, LoginPayload, ChangePasswordPayload
                │   │   └── auth.service.ts                [Authentication] Signal-based session state calling /api/v1/auth/* endpoints
                │   ├── guards/                            [Authentication] Route protection guards
                │   │   └── auth.guard.ts                  [Authentication] authGuard and guestGuard protecting admin and login routes
                │   ├── interceptors/                      [Frontend / Authentication] HTTP cross-cutting interceptor
                │   │   ├── api.interceptor.spec.ts        [Testing] Verifies URL prefixing, withCredentials, and x-csrf-token header injection
                │   │   └── api.interceptor.ts             [Frontend / Authentication] Prepends apiBaseUrl, sets credentials, attaches CSRF header, handles 401
                │   └── models/                            [Frontend] Shared error normalization
                │       └── api-error.model.ts             [Frontend] Extracts structured API error codes/messages or network errors
                ├── layout/                                [Frontend] Persistent application shell
                │   └── shell/
                │       └── shell.component.ts             [Frontend] Collapsible sidebar navigation, top bar, breadcrumbs, footer, and toast container
                ├── shared/                                [Frontend] Reusable UI components, pipes, and toast notifications
                │   ├── data-table/
                │   │   ├── data-table.component.spec.ts   [Testing] Tests sorting, filtering, grouping, pagination, column chooser, and CSV export
                │   │   └── data-table.component.ts        [Frontend] Feature-rich data grid with CDK drag-drop, inline/operator filters, grouping, CSV
                │   ├── dialog/
                │   │   └── confirm-dialog.component.ts    [Frontend] Accessible focus-trapped confirmation modal
                │   ├── job-card/
                │   │   └── job-card.component.ts          [Frontend] Reusable posted-job summary card with applicant/shortlisted links
                │   ├── pipes/
                │   │   ├── ist-date.pipe.spec.ts          [Testing] Tests UTC-to-IST date rollover and 12-hour IST formatting
                │   │   └── ist-date.pipe.ts               [Utilities] IstDatePipe and IstTimePipe formatting dates in Asia/Kolkata
                │   ├── placeholder-palette/
                │   │   └── placeholder-palette.component.ts [Frontend] Click-to-insert {{token}} chip palette for email and LinkedIn templates
                │   └── toast/
                │       ├── toast-container.component.ts   [Frontend] Fixed bottom-right aria-live toast banner container
                │       └── toast.service.ts               [Frontend] Signal-based toast queue with auto-dismiss timers
                └── features/                              [Frontend] Feature pages and typed API services
                    ├── applications/
                    │   ├── applications-list.component.spec.ts [Testing] Tests source filter chips and table load
                    │   ├── applications-list.component.ts [Frontend] Per-job applicant list with Career Website/LinkedIn/Naukri source filters
                    │   ├── candidate-details.component.spec.ts [Testing] Tests candidate detail view and shortlist API call
                    │   └── candidate-details.component.ts [Frontend] Full candidate profile, resume/cover links, UTM info, shortlist/reject/delete actions
                    ├── auth/
                    │   ├── login.component.spec.ts        [Testing] Tests login form validation and redirect to /jobs
                    │   └── login.component.ts             [Frontend / Authentication] HR Portal Sign In page
                    ├── emails/
                    │   ├── compose-email.component.spec.ts [Testing] Tests 409 setup prompt and email retry call
                    │   ├── compose-email.component.ts     [Frontend] Bulk shortlist email composer with template loader, HTML preview, and email log
                    │   └── email-api.service.ts           [Frontend / Integration] Typed HTTP service for SMTP setup, templates, shortlist emails, and logs
                    ├── evaluation/
                    │   ├── evaluation-and-offer.component.spec.ts [Testing] Tests evaluation job cards and offer-letter hire submission
                    │   ├── evaluation-detail.component.ts [Frontend] Candidate rating (1-5), evaluation notes, reject, and Hire button
                    │   ├── evaluation-jobs.component.ts   [Frontend] Job overview cards for interview evaluation stage
                    │   ├── evaluation-onboarding-api.service.ts [Frontend] Typed HTTP service for evaluation, hiring, offers, and onboarding APIs
                    │   └── offer-letter.component.ts      [Frontend] Offer letter composer with joining date, placeholders, preview, and Hire action
                    ├── hr-verification/
                    │   ├── hr-verification.component.spec.ts [Testing] Tests onboarding case list progress and document verification flow
                    │   ├── hr-verification-detail.component.ts [Frontend] Upload/verify/reject 3 onboarding docs and mark onboarding complete
                    │   └── hr-verification-list.component.ts [Frontend] List of hired candidates' onboarding cases and verification progress
                    ├── interviews/
                    │   ├── interview-email.component.spec.ts [Testing] Tests 409 Google fallback and Offline address prefill
                    │   ├── interview-email.component.ts   [Frontend] Batch Online (Meet) / Offline interview scheduler with IST slots and email preview
                    │   ├── interview-schedule.component.spec.ts [Testing] Tests schedule table rendering and Join Meet links
                    │   ├── interview-schedule.component.ts [Frontend] Master list of scheduled interviews with IST times and Join Meet links
                    │   └── interviews-api.service.ts      [Frontend / Integration] Typed HTTP service for Google OAuth and interview scheduling APIs
                    ├── jobs/
                    │   ├── job-posting-list.component.spec.ts [Testing] Tests job list load and department filtering
                    │   ├── job-posting-list.component.ts  [Frontend] Job postings grid with row actions (Preview, Edit, Close, Platform Posting)
                    │   ├── job-preview.component.ts       [Frontend] Read-only job preview page with Confirm and Post action
                    │   ├── jobs-api.service.ts            [Frontend] Typed HTTP service for admin job CRUD, confirm, and close endpoints
                    │   ├── post-job.component.spec.ts     [Testing] Tests locked job code, IST default date, and draft creation
                    │   └── post-job.component.ts          [Frontend] Create/edit job form with HTML toolbar, skills input, and platform checkboxes
                    ├── linkedin/
                    │   ├── linkedin-api.service.ts        [Frontend / Integration] Typed HTTP service for LinkedIn OAuth, templates, preview, PNG, and publish
                    │   ├── linkedin-template.component.spec.ts [Testing] Tests LinkedIn template load, sample PNG preview, and save
                    │   └── linkedin-template.component.ts [Frontend / Integration] Visual Card Builder + SVG editor, caption editor, and live PNG preview
                    ├── platform-posting/
                    │   ├── platform-posting.component.spec.ts [Testing] Tests platform cards, LinkedIn PNG blob load, and mark-posted
                    │   ├── platform-posting.component.ts  [Frontend / Integration] Displays tracked apply URLs, copyable text, LinkedIn PNG card, and auto-post/retry
                    │   └── platform-posting-api.service.ts [Frontend] Typed HTTP service for platform-posts, mark-posted, and audit logs
                    ├── posted-jobs/
                    │   ├── posted-jobs.component.spec.ts  [Testing] Tests posted-jobs cards and View JD modal
                    │   ├── posted-jobs.component.ts       [Frontend] Grid of posted jobs with applicant/shortlist counters and JD viewer modal
                    │   └── posted-jobs-api.service.ts     [Frontend] Typed HTTP service for posted-jobs, applications, shortlist, and candidate actions
                    ├── setup/
                    │   ├── setup-api.service.ts           [Frontend / Config] Typed HTTP service for company profile, logo, and CORS origins
                    │   ├── setup-email.component.spec.ts  [Testing] Tests Setup Email tab load, SMTP save, and test email
                    │   ├── setup-google.component.spec.ts [Testing] Tests Setup Google tab connected banner and disconnect
                    │   ├── setup.component.spec.ts        [Testing] Tests Setup Company profile and CORS origin update
                    │   └── setup.component.ts             [Frontend / Config] Multi-tab settings page (Company, Email, Google, LinkedIn, Origins, Audit log)
                    ├── shortlist/
                    │   └── shortlisted-candidates.component.ts [Frontend] Multi-select shortlisted candidates table launching bulk email or interview scheduling
                    └── templates/
                        ├── email-templates.component.spec.ts [Testing] Tests token insertion, unknown token 400 error, and sample preview
                        └── email-templates.component.ts   [Frontend] Editor and live HTML previewer for 4 system email template types
```

---

### Section 1B: Folder-Wise Summary

| Folder | Domain | Responsibility | Files Contained |
| :--- | :--- | :--- | :--- |
| `/` (repo root) | Config / DevOps | Solution wiring, SDK/tool pinning, Docker stack, `.env` configuration | `.env`, `.env.example`, `.gitignore`, `Directory.Build.props`, `docker-compose.yml`, `dotnet-tools.json`, `global.json`, `JobPlatform.slnx` |
| `docs/` | Documentation | Operations runbook and demo guide | `runbook.md` |
| `docs/contracts/` | Documentation | JSON Schema contracts for Public API & error payloads | `application-result.schema.json`, `error-response.schema.json`, `job-detail.schema.json`, `job-list-response.schema.json`, `job-summary.schema.json`, `sitemap-data.schema.json` |
| `e2e/` & `e2e/tests/` | Testing | Playwright end-to-end tests spanning HR Portal, Career Site, API, and Mailpit | `package.json`, `playwright.config.ts`, `tests/recruitment-flow.spec.ts` |
| `src/Platform.Api/` | Backend / API | ASP.NET Core Web API composition root and config | `appsettings.Development.json`, `appsettings.json`, `Platform.Api.csproj`, `Program.cs` |
| `src/Platform.Api/Controllers/` | API | 13 REST controllers handling HTTP routing, validation, cookies, file downloads, and redirects | `AdminApplicationsController.cs`, `AdminEmailAndTemplatesController.cs`, `AdminEvaluationAndOnboardingController.cs`, `AdminGoogleController.cs`, `AdminInterviewsController.cs`, `AdminJobsController.cs`, `AdminLinkedInController.cs`, `AdminPlatformPostingController.cs`, `AdminSettingsController.cs`, `AuthController.cs`, `HealthController.cs`, `PublicApplyController.cs`, `PublicJobsController.cs` |
| `src/Platform.Api/Cors/` | Backend / API | Tenant-aware dynamic CORS origin verification for public career endpoints | `PublicTenantCorsPolicyProvider.cs` |
| `src/Platform.Api/HostedServices/` | Backend / Integration | Background polling loop dispatching queued emails | `OutboxEmailBackgroundService.cs` |
| `src/Platform.Api/Middleware/` | Backend / Auth / API | Request correlation IDs, global JSON exception handling, tenant context, and CSRF checks | `CorrelationIdMiddleware.cs`, `ExceptionHandlingMiddleware.cs`, `TenantAndCsrfMiddleware.cs` |
| `src/Platform.Api/Properties/` | Config | Local launch profile (`http://localhost:3100`) | `launchSettings.json` |
| `src/Platform.Application/` | Backend | Application DI setup and project manifest | `DependencyInjection.cs`, `Platform.Application.csproj` |
| `src/Platform.Application/Common/Interfaces/` | Backend | Dependency-inversion contracts for infrastructure services, repositories, and crypto | `IApplyRateLimiter.cs`, `IAuditLogger.cs`, `IClock.cs`, `IEmailContracts.cs`, `IFileStore.cs`, `IGoogleContracts.cs`, `IHtmlSanitizerService.cs`, `ILinkedInContracts.cs`, `ILoginThrottleService.cs`, `IPasswordHashService.cs`, `IRepositories.cs`, `ITenantContext.cs` |
| `src/Platform.Application/Common/Models/` | Backend / API | Standard error envelope DTOs | `ErrorResponse.cs` |
| `src/Platform.Application/Features/Applications/` | Backend | Admin applicant pipeline, shortlisting, rejection, and hard-deletion services | `AdminApplicationsDtos.cs`, `AdminApplicationsService.cs` |
| `src/Platform.Application/Features/Auth/` | Authentication | Login, password change, current-user resolution, and input validators | `AuthDtos.cs`, `AuthService.cs`, `AuthValidators.cs`, `IAuthService.cs` |
| `src/Platform.Application/Features/Emails/` | Integration | SMTP management, template rendering, shortlist emails, and email outbox log/retry | `EmailDtos.cs`, `EmailService.cs`, `EmailValidators.cs`, `TemplateRenderer.cs` |
| `src/Platform.Application/Features/EvaluationAndOnboarding/` | Backend | Candidate evaluation, hiring/offer letters, and 3-document onboarding verification | `EvalAndOnboardingDtos.cs`, `EvaluationService.cs`, `OnboardingService.cs` |
| `src/Platform.Application/Features/Interviews/` | Integration | Google OAuth connection and IST batch interview scheduling | `GoogleConnectionService.cs`, `InterviewDtos.cs`, `InterviewService.cs` |
| `src/Platform.Application/Features/Jobs/` | Backend | Job draft creation, updates, atomic job code generation, confirmation, closing | `JobDtos.cs`, `JobService.cs`, `JobValidators.cs` |
| `src/Platform.Application/Features/LinkedIn/` | Integration | LinkedIn OAuth, SVG/caption template engine, and automated job posting | `LinkedInAutoPostService.cs`, `LinkedInConnectionService.cs`, `LinkedInDtos.cs`, `LinkedInTemplateRenderer.cs`, `LinkedInTemplateService.cs` |
| `src/Platform.Application/Features/PlatformPosting/` | Integration | Multi-platform adapters, `src=linkedin` / UTM link builder, and audit log service | `ManualPlatformAdapter.cs`, `PlatformPostingDtos.cs`, `PlatformPostingService.cs` |
| `src/Platform.Application/Features/Public/` | Backend / API | Public career site job queries, sitemap data, and multipart application ingestion | `PublicApplyDtos.cs`, `PublicApplyService.cs`, `PublicJobsDtos.cs`, `PublicJobsService.cs` |
| `src/Platform.Application/Features/Setup/` | Backend / Config | Company profile, logo upload/magic-byte verification, and CORS origins | `FileSignatureChecker.cs`, `ISetupService.cs`, `SetupDtos.cs`, `SetupService.cs`, `SetupValidators.cs` |
| `src/Platform.Domain/` | Backend | Dependency-free core project manifest | `Platform.Domain.csproj` |
| `src/Platform.Domain/Common/` | Backend / Utilities | Entity base class, multi-tenant marker interface, and IST timezone helper | `EntityBase.cs`, `IstTimeHelper.cs`, `ITenantOwned.cs` |
| `src/Platform.Domain/Entities/` | Database / Backend | All 23 domain entities and core state-transition methods | `Application.cs`, `ApplicationStatusHistory.cs`, `AuditLog.cs`, `Counter.cs`, `EmailConnection.cs`, `EmailOutbox.cs`, `EmailTemplate.cs`, `FileRecord.cs`, `GoogleConnection.cs`, `Interview.cs`, `InterviewCandidate.cs`, `Job.cs`, `JobPlatformPost.cs`, `LinkedInConnection.cs`, `LinkedInPostTemplate.cs`, `Offer.cs`, `OnboardingEntities.cs`, `Tenant.cs`, `TenantOrigin.cs`, `TenantSetting.cs`, `User.cs` |
| `src/Platform.Domain/Enums/` | Backend | Strongly typed domain status and type enums | `ApplicationStatus.cs`, `EmailOutboxStatus.cs`, `EmailTemplateType.cs`, `FilePurpose.cs`, `InterviewMode.cs`, `JobPlatform.cs`, `JobStatus.cs`, `OnboardingEnums.cs`, `PlatformPostStatus.cs`, `SmtpSecurityMode.cs` |
| `src/Platform.Domain/Exceptions/` | Backend | Domain-level structured HTTP/code exception | `DomainException.cs` |
| `src/Platform.Infrastructure/` | Backend / Infra | Infrastructure DI composition and project manifest | `DependencyInjection.cs`, `Platform.Infrastructure.csproj` |
| `src/Platform.Infrastructure/Email/` | Integration | MailKit SMTP sender and resilient `SKIP LOCKED` outbox batch processor | `MailKitEmailSender.cs`, `OutboxEmailProcessor.cs` |
| `src/Platform.Infrastructure/Google/` | Integration | Google OAuth 2.0 and Calendar v3 REST clients | `GoogleCalendarService.cs`, `GoogleOAuthClient.cs` |
| `src/Platform.Infrastructure/LinkedIn/` | Integration | LinkedIn OAuth 2.0, `/rest/images` + `/rest/posts` client, and `Svg.Skia` PNG renderer | `LinkedInOAuthClient.cs`, `LinkedInPostClient.cs`, `SvgImageRenderer.cs` |
| `src/Platform.Infrastructure/Persistence/` | Database | EF Core DbContext, design-time factory, and initial tenant/admin seeder | `DatabaseSeeder.cs`, `PlatformDbContext.cs`, `PlatformDbContextFactory.cs` |
| `src/Platform.Infrastructure/Persistence/Migrations/` | Database | 8 incremental EF Core MySQL migrations (+ designer snapshots) and model snapshot | `20261204112730_InitialFoundation.*` through `20261209141028_AddLinkedInIntegration.*`, `PlatformDbContextModelSnapshot.cs` |
| `src/Platform.Infrastructure/Persistence/Repositories/` | Database | 14 repository/counter/audit implementations querying MySQL via EF Core & SQL | `AdminApplicationsRepository.cs`, `ApplicationRepository.cs`, `AuditLogger.cs`, `AuthRepository.cs`, `CounterService.cs`, `EmailRepository.cs`, `EvaluationAndOnboardingRepository.cs`, `GoogleAndInterviewRepository.cs`, `JobRepository.cs`, `LinkedInRepository.cs`, `PlatformPostingRepository.cs`, `PublicJobsRepository.cs`, `SetupRepository.cs`, `TenantRepository.cs` |
| `src/Platform.Infrastructure/Security/` | Auth / Utilities | AES-256-GCM secrets, PBKDF2 passwords, HTML sanitizer, rate limiters, tenant context | `AesGcmEncryptionService.cs`, `ApplyRateLimiter.cs`, `HtmlSanitizerService.cs`, `LoginThrottleService.cs`, `PasswordHashService.cs`, `TenantContext.cs` |
| `src/Platform.Infrastructure/Services/` | Utilities | UTC clock implementation | `SystemClock.cs` |
| `src/Platform.Infrastructure/Storage/` | Backend | Tenant-scoped local filesystem storage with SHA-256 hashing | `LocalFileStore.cs` |
| `tests/Platform.Api.IntegrationTests/` | Testing | MySQL Testcontainers integration suite + infrastructure unit tests (24 files) | `.csproj`, `Infrastructure/`, `TestDoubles/`, `Applications/`, `Auth/`, `Emails/`, `Evaluation/`, `Interviews/`, `Jobs/`, `PlatformPosting/`, `Public/`, `Setup/`, `Tenancy/`, `Unit/` (10 files) |
| `tests/Platform.Application.Tests/` | Testing | Fast mocked unit tests for all application services & validators (17 files) | `.csproj` + tests across 10 feature folders |
| `tests/Platform.Contract.Tests/` | Testing | JSON Schema validation tests (2 files) | `Platform.Contract.Tests.csproj`, `PublicApiContractTests.cs` |
| `tests/Platform.Domain.Tests/` | Testing | Pure domain model & IST helper unit tests (7 files) | `Platform.Domain.Tests.csproj` + 6 domain test files |
| `web/hr-portal/` | Config / Docs | Angular 21 workspace root configuration, npm manifests, TypeScript configs | `.editorconfig`, `.gitignore`, `.postcssrc.json`, `.prettierrc`, `angular.json`, `package.json`, `package-lock.json`, `README.md`, `tsconfig*.json` |
| `web/hr-portal/.vscode/` | Config | VS Code IDE launch, task, extension, and MCP configs | `extensions.json`, `launch.json`, `mcp.json`, `tasks.json` |
| `web/hr-portal/public/` | Assets | Static public files | `favicon.ico` |
| `web/hr-portal/src/` | Frontend / Config | HTML shell, Angular bootstrap, Tailwind styles, Vitest setup, environments | `index.html`, `main.ts`, `styles.css`, `test-setup.ts`, `environments/environment*.ts` |
| `web/hr-portal/src/app/` | Frontend | Root component, app config, and full client router | `app.config.ts`, `app.css`, `app.html`, `app.routes.ts`, `app.spec.ts`, `app.ts` |
| `web/hr-portal/src/app/core/` | Frontend / Auth | Auth state, route guards, HTTP interceptor (CSRF/baseUrl/401), error extractor | `auth/*`, `guards/*`, `interceptors/*`, `models/*` |
| `web/hr-portal/src/app/layout/shell/` | Frontend | Sidebar, top bar, breadcrumbs, footer, toast outlet | `shell.component.ts` |
| `web/hr-portal/src/app/shared/` | Frontend | Reusable grid, confirm modal, job card, IST pipes, token palette, toasts | `data-table/*`, `dialog/*`, `job-card/*`, `pipes/*`, `placeholder-palette/*`, `toast/*` |
| `web/hr-portal/src/app/features/` | Frontend | All 11 HR Portal feature slices, API services, and 18 Vitest spec files | `applications/*`, `auth/*`, `emails/*`, `evaluation/*`, `hr-verification/*`, `interviews/*`, `jobs/*`, `linkedin/*`, `platform-posting/*`, `posted-jobs/*`, `setup/*`, `shortlist/*`, `templates/*` |

---

### Section 1C: Detailed File-by-File Explanation

Every file in the repository is documented below in alphabetical order by folder, using the exact relative file path as its heading.

---

#### `.env`
1. **Domain:** Config
2. **Purpose:** Stores local runtime secrets and configuration values so developers do not hardcode passwords or OAuth keys inside source code.
3. **What it contains:** Key-value pairs for `ConnectionStrings__Default`, `Encryption__Key`, `Storage__Root`, `Cors__PortalOrigin`, `Email__PacingPerSecond`, `Google__ClientId`, `Google__ClientSecret`, `Google__RedirectUri`, `LinkedIn__ClientId`, `LinkedIn__ClientSecret`, `LinkedIn__RedirectUri`, `Seed__TenantSlug`, `Seed__HrEmail`, and `Seed__HrPassword`.
4. **How it works:** When `Platform.Api` runs in `Development` mode, `Program.cs` reads `.env`, replaces double underscores (`__`) with colons (`:`), and injects them into ASP.NET Core configuration unless an OS environment variable already overrides them.
5. **Connections:** Read by `src/Platform.Api/Program.cs`; ignored by `.gitignore`; values flow into `DependencyInjection.cs`, `GoogleOAuthClient.cs`, `LinkedInOAuthClient.cs`, `OutboxEmailBackgroundService.cs`, and `DatabaseSeeder.cs`.
6. **Important notes:** Never commit `.env` to Git. All secret values are omitted from this handover document—rotate keys before any shared production deployment.

#### `.env.example`
1. **Domain:** Config
2. **Purpose:** Serves as a safe, committed blueprint showing every environment variable a new team member needs to create `.env`.
3. **What it contains:** Placeholder entries for MySQL connection string, `Encryption__Key` placeholder (`REPLACE_WITH_BASE64_32_BYTE_KEY`), `Storage__Root`, `Cors__PortalOrigin`, `Email__PacingPerSecond`, Google OAuth keys, LinkedIn OAuth keys, and seed HR defaults.
4. **How it works:** Developers copy `.env.example` to `.env` and fill in real local or developer app credentials.
5. **Connections:** Referenced in `docs/runbook.md`.
6. **Important notes:** Keep `.env.example` synchronized whenever new configuration keys are added to `.env`.

#### `.gitignore`
1. **Domain:** Config
2. **Purpose:** Prevents compiled binaries, package caches, uploaded files, and secret files from accidentally being tracked in Git.
3. **What it contains:** Ignore patterns for .NET (`bin/`, `obj/`, `*.user`, `.vs/`, `TestResults/`, `coverage/`), secrets & local storage (`.env`, `.env.local`, `appsettings*.Local.json`, `storage/`), Node/Angular (`node_modules/`, `dist/`, `.angular/`), Playwright (`playwright-report/`, `test-results/`), and OS files (`.DS_Store`, `Thumbs.db`).
4. **How it works:** Git checks these rules before staging or committing files.
5. **Connections:** Protects `.env` and `src/Platform.Api/storage/` from source-control exposure.
6. **Important notes:** Uploaded candidate PDFs and company logos live in `storage/` locally and are intentionally excluded from Git.

#### `Directory.Build.props`
1. **Domain:** Config
2. **Purpose:** Centralizes shared MSBuild compiler rules so every `.csproj` in the solution follows identical quality standards without duplicating XML.
3. **What it contains:** `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<AnalysisLevel>latest</AnalysisLevel>`, `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`, and an automatic `<Using Include="Xunit" />` for test projects (`IsTestProject == true`).
4. **How it works:** MSBuild automatically imports `Directory.Build.props` for all projects in `src/` and `tests/`.
5. **Connections:** Applies to all 8 `.csproj` projects listed in `JobPlatform.slnx`.
6. **Important notes:** Because `TreatWarningsAsErrors` is enabled, any compiler or analyzer warning fails the build immediately.

#### `docker-compose.yml`
1. **Domain:** DevOps/Deployment
2. **Purpose:** Starts the local MySQL 8.0 database and Mailpit (a local fake email server with a web inbox UI) in isolated containers.
3. **What it contains:** Two Docker services (`mysql` using `mysql:8.0` mapped to `127.0.0.1:3308->3306` with UTF-8MB4 collation and a `mysqladmin ping` healthcheck; `mailpit` using `axllent/mailpit:latest` mapped to `127.0.0.1:1025` for SMTP and `127.0.0.1:8025` for Web UI) plus a persistent `mysql_data` volume.
4. **How it works:** Running `docker compose up -d` starts both containers and persists database tables across restarts in the `mysql_data` volume.
5. **Connections:** `Platform.Api` connects to MySQL on `127.0.0.1:3308` (`ConnectionStrings__Default`) and Mailpit SMTP on `127.0.0.1:1025`.
6. **Important notes:** MySQL uses host port `3308` (not default `3306`) to avoid colliding with any local MySQL installation; container credentials are defined via `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD`, and `MYSQL_ROOT_PASSWORD`.

#### `dotnet-tools.json`
1. **Domain:** Config
2. **Purpose:** Pins local .NET CLI tools so every developer runs the exact same Entity Framework Core migration CLI version.
3. **What it contains:** Tool manifest (`version: 1`, `isRoot: true`) pinning `dotnet-ef` version `9.0.0`.
4. **How it works:** Running `dotnet tool restore` then `dotnet ef ...` executes the pinned EF Core 9.0.0 tool compatible with Pomelo EF Core 9.0.0.
5. **Connections:** Used when adding or applying migrations in `src/Platform.Infrastructure/Persistence/Migrations/`.
6. **Important notes:** Do not upgrade `dotnet-ef` independently of `Pomelo.EntityFrameworkCore.MySql` (`9.0.0`).

#### `global.json`
1. **Domain:** Config
2. **Purpose:** Pins the .NET SDK version so builds use .NET 10 consistently across developer machines and CI.
3. **What it contains:** `{ "sdk": { "version": "10.0.100", "rollForward": "latestFeature" } }`.
4. **How it works:** Any `dotnet` command run inside the repo selects .NET 10.0.100 or newer feature bands within .NET 10.
5. **Connections:** Matches `net10.0` in `Directory.Build.props`.
6. **Important notes:** Requires .NET 10 SDK installed on the machine.

#### `JobPlatform.slnx`
1. **Domain:** Config
2. **Purpose:** Modern XML `.slnx` solution file grouping all backend application projects and automated test projects into one buildable solution.
3. **What it contains:** `/src/` folder (`Platform.Api`, `Platform.Application`, `Platform.Domain`, `Platform.Infrastructure`) and `/tests/` folder (`Platform.Api.IntegrationTests`, `Platform.Application.Tests`, `Platform.Contract.Tests`, `Platform.Domain.Tests`).
4. **How it works:** Running `dotnet build` or `dotnet test` at the repo root reads `JobPlatform.slnx` and builds/tests all 8 `.NET` projects.
5. **Connections:** Entry point for Visual Studio, Rider, VS Code C# Dev Kit, and `dotnet` CLI.
6. **Important notes:** Does not include Angular (`web/hr-portal`) or Playwright (`e2e`), which are managed by npm.

#### `docs/runbook.md`
1. **Domain:** Documentation
2. **Purpose:** Provides an actionable operations guide for starting the local stack, configuring OAuth, running tests, running a live demo, and backing up/restoring MySQL.
3. **What it contains:** Prerequisites, `.env` instructions (Google & LinkedIn Developer App steps), 6-step local startup order, backend/frontend/E2E test commands, 8-step demo script, and `mysqldump`/`mysql` backup/restore commands.
4. **How it works:** Serves as the operational onboarding reference for developers and demo operators.
5. **Connections:** References `.env`, `docker-compose.yml`, `src/Platform.Api`, `web/hr-portal`, `e2e`, and the companion `Pravion technologies` career site.
6. **Important notes:** Notes that Google OAuth apps in `Testing` mode expire refresh tokens after ~7 days.

#### `docs/contracts/application-result.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the formal JSON Schema (a machine-readable blueprint of expected JSON fields) for the public job application confirmation response (`201 Created`).
3. **What it contains:** JSON Schema Draft 2020-12 object (`additionalProperties: false`) requiring `applicationReference` (`^APP-\d{4}-\d{4,}$`) and `message` (non-empty string).
4. **How it works:** `PublicApiContractTests.cs` loads this file and validates `PublicApplyResultDto` against it.
5. **Connections:** Enforces contract compatibility between `PublicApplyController.cs` and the Career Website (`Pravion technologies`).
6. **Important notes:** Breaking this schema will break `Platform.Contract.Tests`.

#### `docs/contracts/error-response.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the standard JSON structure for every API error response across the entire backend.
3. **What it contains:** JSON Schema Draft 2020-12 requiring `error` object with `code` (string), `message` (string), and optional `fields` dictionary (`additionalProperties: true`).
4. **How it works:** Validated by `PublicApiContractTests.cs` against `ApiErrorResponse`.
5. **Connections:** Mirrors `ExceptionHandlingMiddleware.cs`, `ErrorResponse.cs`, and `web/hr-portal/src/app/core/models/api-error.model.ts`.
6. **Important notes:** Both HR Portal and the Career Website rely on `error.code` and `error.message` matching this shape.

#### `docs/contracts/job-detail.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the JSON contract for `GET /api/v1/public/jobs/{jobId}`.
3. **What it contains:** Draft 2020-12 object (`additionalProperties: false`) requiring `jobId`, `title`, `designation`, `department`, `location`, `yearsOfExperience`, `vacancies` (>=1), `postedDate` (`YYYY-MM-DD`), `skills` (string array), `summary` (`maxLength: 200`), `descriptionHtml`, `state` (`OPEN` or `CLOSED`), and `updatedAt` (`date-time`).
4. **How it works:** Verified by `PublicApiContractTests.cs` against `PublicJobDetailDto` and website mock fixtures.
5. **Connections:** Consumed by `Pravion technologies` `JobDetailPageComponent` and `ApplyPageComponent`.
6. **Important notes:** `summary` must stay <= 200 characters.

#### `docs/contracts/job-list-response.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the JSON contract for the paginated public job listing response (`GET /api/v1/public/jobs`).
3. **What it contains:** Draft 2020-12 object requiring `items` (array of `job-summary` items), `page` (>=1), `pageSize` (1..50), `total` (>=0), `totalPages` (>=0), and `filters` (`departments` and `locations` string arrays).
4. **How it works:** Verified by `PublicApiContractTests.cs` against `PublicJobListResponseDto`.
5. **Connections:** Consumed by `Pravion technologies` `CareersPageComponent`.
6. **Important notes:** `additionalProperties: false` ensures no unexpected fields leak into public responses.

#### `docs/contracts/job-summary.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the standalone JSON Schema for a single job summary card returned in public job listings.
3. **What it contains:** Draft 2020-12 object requiring `jobId`, `title`, `designation`, `department`, `location`, `yearsOfExperience`, `vacancies`, `postedDate`, `skills`, and `summary` (<= 200 chars).
4. **How it works:** Matches the `items[]` element schema inside `job-list-response.schema.json`.
5. **Connections:** Used by `PublicJobsService.cs` (`PublicJobSummaryDto`) and `PublicApiContractTests.cs`.
6. **Important notes:** Kept in sync with `job-list-response.schema.json`.

#### `docs/contracts/sitemap-data.schema.json`
1. **Domain:** Documentation
2. **Purpose:** Defines the JSON contract for `GET /api/v1/public/sitemap-data`, used by the Career Website to build `/sitemap.xml` for search engines.
3. **What it contains:** Draft 2020-12 object requiring `jobs` array where each item has `jobId` (non-empty string) and `updatedAt` (`date-time`).
4. **How it works:** Verified by `PublicApiContractTests.cs` against `PublicSitemapResponseDto`.
5. **Connections:** Consumed by `Pravion technologies/apps/web/src/server.ts` and `server.cloudflare.ts` when generating `/sitemap.xml`.
6. **Important notes:** Only `OPEN` `CAREER_PAGE` jobs should appear here.

#### `e2e/package.json`
1. **Domain:** Testing
2. **Purpose:** Defines the npm package and dependencies for the Playwright end-to-end browser test suite.
3. **What it contains:** Package `job-platform-e2e` v1.0.0 (`private: true`), script `test:e2e` (`playwright test`), and devDependency `@playwright/test` `^1.50.0`.
4. **How it works:** `npm install` and `npm run test:e2e` inside `e2e/` execute headless Chromium tests against the running stack.
5. **Connections:** Runs `e2e/playwright.config.ts` and `e2e/tests/recruitment-flow.spec.ts`.
6. **Important notes:** Run `npx playwright install chromium` before first execution.

#### `e2e/playwright.config.ts`
1. **Domain:** Testing
2. **Purpose:** Configures Playwright test discovery, timeouts, base URL, and failure trace capture.
3. **What it contains:** `testDir: './tests'`, `timeout: 60_000`, `retries: 0`, `use.baseURL` (`process.env.HR_PORTAL_URL ?? 'http://localhost:4300'`), and `trace: 'on-first-retry'`.
4. **How it works:** Playwright reads this configuration automatically before running specs.
5. **Connections:** Reads `HR_PORTAL_URL` env var; targets HR Portal (`http://localhost:4300`).
6. **Important notes:** Expects the local stack (MySQL, Mailpit, API, HR Portal, Career Website) to already be running.

#### `e2e/tests/recruitment-flow.spec.ts`
1. **Domain:** Testing
2. **Purpose:** Verifies end-to-end user journeys across HR Portal, Platform API, Career Website, and Mailpit in a real Chromium browser.
3. **What it contains:** Two Playwright test cases inside `End-to-End Recruitment Pipeline (E2E-01 to E2E-08)`: (1) `E2E-01` signs in at `/login`, creates and previews a new job (`Platform E2E Engineer`), confirms it, and verifies it appears on `${CAREER_BASE}/careers`; (2) smoke checks `GET ${API_BASE}/health` (`database === 'Healthy'`) and `GET ${MAILPIT_API}/api/v1/messages`.
4. **How it works:** Uses Playwright `page` interactions and `request` API client with configurable URLs and credentials.
5. **Connections:** Interacts with HR Portal (`/login`, `/jobs/new`, `/jobs/:id/preview`), Career Website (`/careers`), Platform API (`/health`), and Mailpit API (`/api/v1/messages`).
6. **Important notes:** Uses env vars `API_BASE_URL`, `CAREER_SITE_URL`, `MAILPIT_API_URL`, `SEED_HR_EMAIL`, and `SEED_HR_PASSWORD` (falling back to local demo defaults).

---

#### `src/Platform.Api/appsettings.Development.json`
1. **Domain:** Config
2. **Purpose:** Provides local development defaults for database connectivity and listening URL.
3. **What it contains:** `ConnectionStrings:Default` (local MySQL on port `3308`, DB `job_platform`) and `Urls` (`http://localhost:3100`).
4. **How it works:** ASP.NET Core merges this automatically when `ASPNETCORE_ENVIRONMENT=Development`; `.env` or OS env vars override values at startup.
5. **Connections:** Loaded by `WebApplication.CreateBuilder(args)` in `Program.cs`.
6. **Important notes:** Should never contain production credentials.

#### `src/Platform.Api/appsettings.json`
1. **Domain:** Config
2. **Purpose:** Defines baseline ASP.NET Core logging levels, allowed host header filter, and default HR Portal CORS origin.
3. **What it contains:** `Logging:LogLevel` (`Default: Information`, `Microsoft.AspNetCore: Warning`, `Microsoft.EntityFrameworkCore: Warning`), `Cors:PortalOrigin` (`http://localhost:4300`), and `AllowedHosts` (`*`).
4. **How it works:** Base configuration loaded in every environment before environment-specific JSON or `.env` overrides.
5. **Connections:** `Cors:PortalOrigin` is read by `Program.cs`, `AdminGoogleController.cs`, and `AdminLinkedInController.cs`.
6. **Important notes:** In production, set `Cors:PortalOrigin` to the real HTTPS HR Portal origin.

#### `src/Platform.Api/Platform.Api.csproj`
1. **Domain:** Config
2. **Purpose:** Defines the ASP.NET Core Web API project, its layer dependencies, and host-level NuGet packages.
3. **What it contains:** `Microsoft.NET.Sdk.Web`, references to `Platform.Application` and `Platform.Infrastructure`, and packages `Microsoft.AspNetCore.OpenApi` (`10.0.15`), `Microsoft.EntityFrameworkCore.Design` (`9.0.0`), and `Serilog.AspNetCore` (`11.0.1`).
4. **How it works:** Compiles the executable `Platform.Api.exe` / `Platform.Api.dll` web host.
5. **Connections:** Top-level API host referenced by `Platform.Contract.Tests` and `Platform.Api.IntegrationTests`.
6. **Important notes:** `Microsoft.EntityFrameworkCore.Design` is marked `PrivateAssets=all` for migration tooling support.

#### `src/Platform.Api/Program.cs`
1. **Domain:** Backend / API
2. **Purpose:** The application entry point (composition root) that wires configuration, logging, services, authentication, CORS, middleware, CLI seeding, and controllers.
3. **What it contains:** `.env` loader (`Development` only), Serilog setup, DI calls (`AddApplication()`, `AddInfrastructure(...)`, `AddHostedService<OutboxEmailBackgroundService>()`), Cookie Auth (`platform.session`), `"PortalPolicy"` CORS + `PublicTenantCorsPolicyProvider`, JSON camelCase + enum string converters, OpenAPI mapping, `--seed` / `--reset-seed-password` CLI runner, and `public partial class Program;` for test hosting.
4. **How it works:** On startup, builds the DI container; if `--seed` is passed, calls `DatabaseSeeder.MigrateAndSeedAsync` and exits; otherwise starts Kestrel with middleware ordered: `CorrelationIdMiddleware` -> Serilog Request Logging -> `ExceptionHandlingMiddleware` -> OpenAPI (Dev) -> `UseRouting` -> `UseCors` -> `UseAuthentication` -> `TenantAndCsrfMiddleware` -> `UseAuthorization` -> `MapControllers`.
5. **Connections:** Connects all layers (`Platform.Application`, `Platform.Infrastructure`, all 13 controllers, and middlewares).
6. **Important notes:** Middleware order is critical—`UseRouting` and `UseCors` run before `UseAuthentication`, which runs before `TenantAndCsrfMiddleware` (so authenticated user claims are already populated when tenant/CSRF checks run).

#### `src/Platform.Api/Properties/launchSettings.json`
1. **Domain:** Config
2. **Purpose:** Configures `dotnet run` defaults for local development.
3. **What it contains:** Single profile `"http"` with `applicationUrl: "http://localhost:3100"`, `launchBrowser: false`, and `ASPNETCORE_ENVIRONMENT: "Development"`.
4. **How it works:** Automatically read by `dotnet run --project src/Platform.Api` unless overridden by `--urls`.
5. **Connections:** Used during local backend startup and EF design-time runs.
6. **Important notes:** Keeps port `3100` consistent with HR Portal `environment.ts` and OAuth redirect URIs.

#### `src/Platform.Api/Cors/PublicTenantCorsPolicyProvider.cs`
1. **Domain:** Backend / API
2. **Purpose:** Dynamically enforces **CORS (Cross-Origin Resource Sharing)**—the browser security rule deciding which external websites are allowed to call our public APIs.
3. **What it contains:** `PublicTenantCorsPolicyProvider` (`PolicyName = "PublicTenantPolicy"`), wrapping `DefaultCorsPolicyProvider` for non-public policies.
4. **How it works:** For requests using `"PublicTenantPolicy"`, reads `Origin` and `x-tenant-slug` headers, resolves `ITenantRepository` from `context.RequestServices`, loads allowed origins for that tenant (or all active tenants on browser preflight without slug), and allows `GET, POST, OPTIONS` with headers `x-tenant-slug` and `content-type` only if the origin matches.
5. **Connections:** Registered as `ICorsPolicyProvider` in `Program.cs`; applied to `PublicJobsController.cs` and `PublicApplyController.cs`; queries `tenant_origins` via `TenantRepository.cs`.
6. **Important notes:** Returning an empty `CorsPolicy` silently denies browser cross-origin access for unapproved origins.

#### `src/Platform.Api/HostedServices/OutboxEmailBackgroundService.cs`
1. **Domain:** Backend / Integration
2. **Purpose:** Runs continuously in the background to pick up queued emails from the database and send them reliably without slowing down HTTP requests.
3. **What it contains:** `OutboxEmailBackgroundService : BackgroundService` reading `Email:OutboxPollMs` (default `3000` ms) and `Email:PacingPerSecond` (default `2`).
4. **How it works:** On each loop tick, opens a DI scope, resolves `OutboxEmailProcessor`, calls `ProcessBatchAsync(20, _perTenantDelay, stoppingToken)`, logs any non-cancellation error without crashing, and sleeps `_pollInterval`.
5. **Connections:** Registered in `Program.cs`; invokes `OutboxEmailProcessor.cs`.
6. **Important notes:** `Email:PacingPerSecond` prevents hitting SMTP provider rate limits during bulk shortlist sends.

#### `src/Platform.Api/Middleware/CorrelationIdMiddleware.cs`
1. **Domain:** Backend / Utilities
2. **Purpose:** Attaches a unique tracking ID (`X-Correlation-Id`) to every HTTP request and log line so errors can be traced end-to-end.
3. **What it contains:** `CorrelationIdMiddleware` (`HeaderName = "X-Correlation-Id"`).
4. **How it works:** Reuses incoming `X-Correlation-Id` header if provided or generates a 32-char `Guid`, writes it back to the response header, and pushes `CorrelationId` into Serilog's `LogContext`.
5. **Connections:** Registered first in `Program.cs` pipeline; verified by `TenancyIsolationTests.cs`.
6. **Important notes:** Helps match browser network failures directly to Serilog JSON logs.

#### `src/Platform.Api/Middleware/ExceptionHandlingMiddleware.cs`
1. **Domain:** Backend / API
2. **Purpose:** Acts as a global safety net catching exceptions thrown anywhere in controllers or services and converting them into consistent JSON error responses.
3. **What it contains:** `ExceptionHandlingMiddleware` catching `DomainException` and generic `Exception`.
4. **How it works:** If `DomainException`, responds with `ex.HttpStatus` and `ApiErrorResponse(ex.Code, ex.Message, ex.Fields)`; for unexpected exceptions, logs the full error and returns HTTP `500` with code `SERVER_ERROR` without leaking stack traces.
5. **Connections:** Registered in `Program.cs`; produces payloads matching `docs/contracts/error-response.schema.json`.
6. **Important notes:** Keeps controller methods clean without repetitive `try/catch` blocks.

#### `src/Platform.Api/Middleware/TenantAndCsrfMiddleware.cs`
1. **Domain:** Backend / Authentication
2. **Purpose:** Enforces two critical security boundaries on every request: **multi-tenant isolation** (identifying which company owns the request) and **CSRF protection** (preventing malicious third-party sites from forging state-changing requests).
3. **What it contains:** `TenantAndCsrfMiddleware` defining `x-tenant-slug`, `platform.csrf`, `x-csrf-token`, and safe HTTP methods (`GET, HEAD, OPTIONS, TRACE`).
4. **How it works:** For `/api/v1/public/*` (excluding `OPTIONS`), looks up active tenant by `x-tenant-slug` header (returning `404 TENANT_NOT_FOUND` if missing/unknown) and sets `ITenantContext`. For authenticated `/api/v1/admin/*` and `/api/v1/auth/{logout,change-password,me}` requests, extracts `tenant_id` and `tenant_slug` claims into `ITenantContext`, and on non-safe methods verifies `platform.csrf` cookie matches `x-csrf-token` header using constant-time `CryptographicOperations.FixedTimeEquals` (returning `403 CSRF_INVALID` on mismatch).
5. **Connections:** Runs after `UseAuthentication()` in `Program.cs`; populates `TenantContext.cs`; queries `TenantRepository.cs`.
6. **Important notes:** OAuth callbacks (`/api/v1/admin/settings/{google,linkedin}/callback`) are `[AllowAnonymous]` `GET` routes, so they bypass CSRF/auth and resolve tenant from encrypted OAuth `state`.

#### `src/Platform.Api/Controllers/AdminApplicationsController.cs`
1. **Domain:** API
2. **Purpose:** Exposes all HR endpoints for viewing posted job summaries, filtering candidates, downloading PDFs, and shortlisting/rejecting/deleting applications.
3. **What it contains:** 9 `[Authorize]` endpoints under `/api/v1/admin`: `GET posted-jobs`, `GET jobs/{id}/applications?source=`, `GET jobs/{id}/shortlisted`, `GET applications/{id}`, `GET applications/{id}/resume`, `GET applications/{id}/cover-letter`, `POST applications/{id}/shortlist`, `POST applications/{id}/reject`, `DELETE applications/{id}`.
4. **How it works:** Extracts `Actor()` (`ClaimTypes.NameIdentifier`) and `Ip()`, delegates to `IAdminApplicationsService`, and sets `X-Content-Type-Options: nosniff` + inline `Content-Disposition` on PDF downloads.
5. **Connections:** Calls `AdminApplicationsService.cs`; called by HR Portal `PostedJobsApiService`.
6. **Important notes:** All endpoints require an authenticated session cookie plus CSRF token on `POST`/`DELETE`.

#### `src/Platform.Api/Controllers/AdminEmailAndTemplatesController.cs`
1. **Domain:** API
2. **Purpose:** Exposes HR endpoints for SMTP configuration, setup checklist, email templates, shortlist bulk email sending, and email delivery logs/retries.
3. **What it contains:** 13 `[Authorize]` endpoints under `/api/v1/admin`: `settings/email` (`GET`, `PUT`, `POST test`), `settings/checklist`, `placeholders`, `templates` (`GET`, `GET {type}`, `PUT {type}`, `POST {type}/preview`), `jobs/{id}/emails/shortlist/preview`, `jobs/{id}/emails/shortlist` (`202 Accepted`), `emails`, and `emails/{id}/retry`.
4. **How it works:** Passes caller identity and IP to `IEmailService`; allows empty body on template sample preview (`EmptyBodyBehavior.Allow`).
5. **Connections:** Calls `EmailService.cs`; called by HR Portal `EmailApiService`.
6. **Important notes:** `POST jobs/{id}/emails/shortlist` returns `202 Accepted` because emails are queued asynchronously in `email_outbox`.

#### `src/Platform.Api/Controllers/AdminEvaluationAndOnboardingController.cs`
1. **Domain:** API
2. **Purpose:** Exposes HR endpoints for post-interview candidate scoring, hiring/offer letters, and 3-document onboarding verification.
3. **What it contains:** 11 `[Authorize]` endpoints under `/api/v1/admin`: `evaluation/jobs`, `jobs/{id}/evaluation`, `PUT applications/{id}/evaluation`, `POST applications/{id}/hire/preview`, `POST applications/{id}/hire`, `GET onboarding`, `GET onboarding/{id}`, `POST onboarding/{id}/documents/{type}/files` (`6 MB` request limit), `PUT onboarding/{id}/documents/{type}/status`, `GET onboarding/{id}/files/{fileId}`, `POST onboarding/{id}/complete`.
4. **How it works:** Validates multipart file presence on upload, passes streams/DTOs to `IEvaluationService` and `IOnboardingService`, and serves uploaded files with `X-Content-Type-Options: nosniff`.
5. **Connections:** Calls `EvaluationService.cs` and `OnboardingService.cs`; called by HR Portal `EvaluationAndOnboardingApiService`.
6. **Important notes:** `RequestSizeLimit` (`6 MB`) guards the controller before `OnboardingService` enforces the `5 MB` file cap.

#### `src/Platform.Api/Controllers/AdminGoogleController.cs`
1. **Domain:** API / Integration
2. **Purpose:** Exposes OAuth 2.0 endpoints to connect or disconnect the tenant's Google Workspace/Gmail account for automatic Google Meet creation.
3. **What it contains:** 4 routes under `/api/v1/admin/settings/google`: `GET` status, `GET connect`, `[AllowAnonymous] GET callback`, and `DELETE` disconnect.
4. **How it works:** `connect` returns Google's authorization URL; `callback` handles Google's redirect with `code` & encrypted `state` (or `error`) and redirects back to `{Cors:PortalOrigin}/setup?tab=google&google=connected` (or `googleError=...`).
5. **Connections:** Calls `GoogleConnectionService.cs`; reads `Cors:PortalOrigin`; called by HR Portal `InterviewsApiService` and Google OAuth redirect.
6. **Important notes:** `callback` must be `[AllowAnonymous]` because Google redirects the user's browser back without an API Bearer token or CSRF header.

#### `src/Platform.Api/Controllers/AdminInterviewsController.cs`
1. **Domain:** API
2. **Purpose:** Exposes HR endpoints to preview interview invitation emails, schedule batch Online/Offline interviews, and view the master interview schedule.
3. **What it contains:** 3 `[Authorize]` endpoints under `/api/v1/admin`: `POST jobs/{id}/interviews/preview`, `POST jobs/{id}/interviews` (`202 Accepted`), and `GET interviews`.
4. **How it works:** Delegates slot validation, Google Meet creation, and outbox email queuing to `IInterviewService`.
5. **Connections:** Calls `InterviewService.cs`; called by HR Portal `InterviewsApiService`.
6. **Important notes:** `schedule` returns `202 Accepted` because candidate invite emails are queued in `email_outbox`.

#### `src/Platform.Api/Controllers/AdminJobsController.cs`
1. **Domain:** API
2. **Purpose:** Exposes HR endpoints for creating, editing, previewing, confirming/posting, and closing job requisitions.
3. **What it contains:** 8 `[Authorize]` endpoints under `/api/v1/admin/jobs`: `GET next-id`, `GET` list, `GET {id}`, `GET {id}/preview`, `POST` (`201 Created`), `PUT {id}`, `POST {id}/confirm`, `POST {id}/close`, plus `ToValidationError` helper.
4. **How it works:** Runs FluentValidation (`IValidator<CreateOrUpdateJobRequest>`) on `POST` and `PUT`, returning standard `400 VALIDATION_ERROR` field maps on invalid input, then calls `IJobService`.
5. **Connections:** Calls `JobService.cs` and `JobValidators.cs`; called by HR Portal `JobsApiService`.
6. **Important notes:** `POST {id}/confirm` triggers automatic LinkedIn publishing when `LINKEDIN` is selected and connected.

#### `src/Platform.Api/Controllers/AdminLinkedInController.cs`
1. **Domain:** API / Integration
2. **Purpose:** Exposes all LinkedIn endpoints: OAuth connect/callback/disconnect, post & image template CRUD/preview, placeholder list, job PNG rendering, and manual publish/retry.
3. **What it contains:** 10 endpoints under `/api/v1/admin`: `settings/linkedin` (`GET`, `GET connect`, `[AllowAnonymous] GET callback`, `DELETE`), `linkedin/placeholders`, `linkedin/template` (`GET`, `PUT`, `POST preview`), `GET jobs/{id}/linkedin/image` (`image/png`), and `POST jobs/{id}/linkedin/publish`.
4. **How it works:** `callback` processes LinkedIn's OAuth redirect and redirects to `{Cors:PortalOrigin}/setup?tab=linkedin&linkedin=connected` (or `linkedinError=...`); `GetJobImage` streams rendered PNG bytes; `PublishJob` triggers `ILinkedInAutoPostService.PublishJobNowAsync`.
5. **Connections:** Calls `LinkedInConnectionService.cs`, `LinkedInTemplateService.cs`, `LinkedInAutoPostService.cs`; reads `Cors:PortalOrigin`; called by HR Portal `LinkedInApiService`.
6. **Important notes:** `PreviewTemplate` uses `PreviewLinkedInTemplateRequest` with `EmptyBodyBehavior.Allow` so empty `{}` sample previews work cleanly.

#### `src/Platform.Api/Controllers/AdminPlatformPostingController.cs`
1. **Domain:** API
2. **Purpose:** Exposes endpoints for viewing multi-platform posting cards (Career Page, LinkedIn, Naukri), manually marking external listings as posted, and viewing the tenant audit log.
3. **What it contains:** 3 `[Authorize]` endpoints under `/api/v1/admin`: `GET jobs/{id}/platform-posts`, `POST jobs/{id}/platform-posts/{platform}/mark-posted`, and `GET audit-logs?take=100`.
4. **How it works:** Delegates directly to `IPlatformPostingService` with actor ID and client IP.
5. **Connections:** Calls `PlatformPostingService.cs`; called by HR Portal `PlatformPostingApiService`.
6. **Important notes:** `audit-logs` caps `take` between 1 and 200 inside `PlatformPostingService`.

#### `src/Platform.Api/Controllers/AdminSettingsController.cs`
1. **Domain:** API / Config
2. **Purpose:** Exposes HR endpoints for managing company profile details, uploading/viewing the company logo, and updating allowed public website CORS origins.
3. **What it contains:** 6 `[Authorize]` endpoints under `/api/v1/admin/settings`: `GET company`, `PUT company`, `POST logo` (`2 MB` request limit), `GET logo`, `GET origins`, `PUT origins`.
4. **How it works:** Validates `UpdateCompanyProfileRequest` and `UpdateOriginsRequest` via FluentValidation; streams logo uploads/downloads via `ISetupService`; returns `404 LOGO_NOT_FOUND` if no logo exists.
5. **Connections:** Calls `SetupService.cs` and `SetupValidators.cs`; called by HR Portal `SetupApiService`.
6. **Important notes:** `GET logo` sets `X-Content-Type-Options: nosniff` for safe inline image rendering.

#### `src/Platform.Api/Controllers/AuthController.cs`
1. **Domain:** API / Authentication
2. **Purpose:** Manages HR user login, logout, session identity checks (`/me`), password changes, and CSRF token cookie issuance.
3. **What it contains:** 4 endpoints under `/api/v1/auth`: `[AllowAnonymous] POST login`, `[Authorize] POST logout`, `[Authorize] GET me`, `[Authorize] POST change-password`, plus `IssueCsrfCookie()` and `ToValidationError()`.
4. **How it works:** `login` validates input, verifies credentials via `IAuthService`, signs an encrypted `platform.session` cookie (`8h` sliding expiry), and sets a readable `platform.csrf` cookie (`HttpOnly=false`) so Angular can copy it into the `x-csrf-token` header. `logout` clears both cookies.
5. **Connections:** Calls `AuthService.cs` and `AuthValidators.cs`; called by HR Portal `AuthService` and `LoginComponent`.
6. **Important notes:** `me` automatically re-issues `platform.csrf` if the session cookie is valid but the CSRF cookie is missing.

#### `src/Platform.Api/Controllers/HealthController.cs`
1. **Domain:** API
2. **Purpose:** Provides an anonymous health check endpoint for monitoring scripts, E2E tests, and Cloudflare tunnels.
3. **What it contains:** `GET /health` querying `PlatformDbContext.Database.CanConnectAsync` and `EmailOutbox.IgnoreQueryFilters()` counts (`queued`, `sending`, `failed`).
4. **How it works:** Returns `200 OK` when MySQL is reachable (`status: "Healthy"` or `"Degraded"` if outbox query fails), or `503 ServiceUnavailable` when DB is unreachable (`database: "Unhealthy"`).
5. **Connections:** Uses `PlatformDbContext.cs` directly; checked by `docs/runbook.md`, `e2e/tests/recruitment-flow.spec.ts`, and `PlatformPostingIntegrationTests.cs`.
6. **Important notes:** Deliberately `[AllowAnonymous]` with no tenant header required.

#### `src/Platform.Api/Controllers/PublicApplyController.cs`
1. **Domain:** API
2. **Purpose:** Accepts public candidate job applications (`multipart/form-data` with PDF resume and cover letter) from the Career Website.
3. **What it contains:** `POST /api/v1/public/jobs/{jobId}/applications` (`[AllowAnonymous]`, `[EnableCors("PublicTenantPolicy")]`, `15 MB` limit) and nested `PublicApplyForm` class (`FullName`, `Email`, `TotalExperienceYears`, `Skills`, `ConsentAccepted`, `Src`, `UtmSource`, `UtmMedium`, `UtmCampaign`, `WebsiteHoneypot`, `Resume`, `CoverLetter`).
4. **How it works:** Parses `TotalExperienceYears` invariant-culturally, opens and disposes file streams in `try/finally`, falls back from `UtmSource` to `Src` (so `?src=linkedin` works directly), invokes `IPublicApplyService.ApplyAsync`, and returns `201 Created`.
5. **Connections:** Protected by `TenantAndCsrfMiddleware` (`x-tenant-slug`) and `PublicTenantCorsPolicyProvider`; calls `PublicApplyService.cs`; called by `Pravion technologies` `HttpJobsApi`.
6. **Important notes:** Requires `x-tenant-slug` header and `Origin` listed in `tenant_origins` when called from a browser.

#### `src/Platform.Api/Controllers/PublicJobsController.cs`
1. **Domain:** API
2. **Purpose:** Serves open job listings, job detail HTML, and SEO sitemap data to the public Career Website.
3. **What it contains:** 3 `[AllowAnonymous]` `[EnableCors("PublicTenantPolicy")]` endpoints under `/api/v1/public`: `GET jobs` (`q`, `department`, `location`, `page`, `pageSize`), `GET jobs/{jobId}`, and `GET sitemap-data`.
4. **How it works:** Sets `Cache-Control: public, max-age=60` on every response and delegates to `IPublicJobsService`.
5. **Connections:** Protected by `TenantAndCsrfMiddleware` and `PublicTenantCorsPolicyProvider`; calls `PublicJobsService.cs`; called by `Pravion technologies` `HttpJobsApi`, `server.ts`, and `server.cloudflare.ts`.
6. **Important notes:** Responses strictly follow `docs/contracts/*.schema.json`.

---

#### `src/Platform.Domain/Platform.Domain.csproj`
1. **Domain:** Config
2. **Purpose:** Defines the inner-most domain layer with zero external dependencies, keeping business rules independent of databases or web frameworks.
3. **What it contains:** `<Project Sdk="Microsoft.NET.Sdk">` with `<RootNamespace>Platform.Domain</RootNamespace>`.
4. **How it works:** Compiled first and referenced by `Platform.Application` and `Platform.Infrastructure`.
5. **Connections:** Referenced by `Platform.Application.csproj`, `Platform.Infrastructure.csproj`, `Platform.Domain.Tests.csproj`, `Platform.Application.Tests.csproj`, and `Platform.Api.IntegrationTests.csproj`.
6. **Important notes:** Keep external NuGet packages out of this project to preserve Clean Architecture.

#### `src/Platform.Domain/Common/EntityBase.cs`
1. **Domain:** Backend
2. **Purpose:** Provides a unified `Id` primary key property for every database entity.
3. **What it contains:** `public abstract class EntityBase` with `public long Id { get; set; }`.
4. **How it works:** Inherited by all 23 domain entity classes and mapped to auto-increment `bigint` primary keys in EF Core.
5. **Connections:** Base class for every class in `src/Platform.Domain/Entities/`.
6. **Important notes:** `Id == 0` indicates a new unsaved entity in repository `Upsert` helpers.

#### `src/Platform.Domain/Common/IstTimeHelper.cs`
1. **Domain:** Utilities
2. **Purpose:** Centralizes **IST (Indian Standard Time, UTC+05:30)** date/time conversions, formatting, and past-date validation across interviews and job offers.
3. **What it contains:** `IstOffset` (`+05:30`), `ParseIstSlotToUtc`, `FormatIstDate` (`dd-MM-yyyy`), `FormatIstTimeRange` (`hh:mm tt to hh:mm tt IST`), and `ParseFutureOrTodayIstDate`.
4. **How it works:** Treats user-entered dates/times as IST (`+05:30`), converts them to UTC for MySQL storage, rejects past slots/dates or inverted start/end times with `DomainException`, and converts UTC back to IST for display.
5. **Connections:** Called by `InterviewService.cs`, `EvaluationService.cs`, `GoogleAndInterviewRepository.cs`, and `GoogleCalendarService.cs`; tested by `InterviewDomainTests.cs` and `EvaluationAndOnboardingDomainTests.cs`.
6. **Important notes:** All timestamps in MySQL are stored in UTC; IST is strictly a presentation/input boundary.

#### `src/Platform.Domain/Common/ITenantOwned.cs`
1. **Domain:** Backend
2. **Purpose:** Marker interface guaranteeing every company-owned database table enforces tenant isolation.
3. **What it contains:** `public interface ITenantOwned { long TenantId { get; set; } }`.
4. **How it works:** `PlatformDbContext` scans all entity types implementing `ITenantOwned` via reflection to attach global query filters (`e.TenantId == CurrentTenantId`) and auto-populate `TenantId` on insert.
5. **Connections:** Implemented by 22 of 23 entities (all except root `Tenant`); verified by `TenantQueryFilterReflectionTests.cs`.
6. **Important notes:** Any new tenant-scoped table MUST implement `ITenantOwned`.

#### `src/Platform.Domain/Entities/Application.cs`
1. **Domain:** Database / Backend
2. **Purpose:** Represents a candidate's job application and enforces valid hiring pipeline transitions.
3. **What it contains:** Applicant details (`FullName`, `Email`, `EmailNormalized`, `TotalExperienceYears`, `SkillsText`), file IDs, UTM fields, `SourceLabel`, evaluation fields (`EvaluationRating`, `EvaluationNote`), `Status`, static helpers `FormatApplicationCode` and `DeriveSourceLabel`, and state methods `Shortlist()`, `MarkInterviewScheduled()`, `Hire()`, `Reject()`.
4. **How it works:** Domain methods validate current status before mutating (`Applied -> Shortlisted -> InterviewScheduled -> Hired`, or `-> Rejected` unless terminal) and throw `409 INVALID_TRANSITION` on illegal moves. `DeriveSourceLabel` maps `linkedin` -> `"LinkedIn"`, `naukri` -> `"Naukri.com"`, else `"Career Website"`.
5. **Connections:** Mapped to `applications` table in `PlatformDbContext.cs`; used by `PublicApplyService.cs`, `AdminApplicationsService.cs`, `InterviewService.cs`, `EvaluationService.cs`.
6. **Important notes:** Rescheduling an already `InterviewScheduled` candidate is explicitly allowed.

#### `src/Platform.Domain/Entities/ApplicationStatusHistory.cs`
1. **Domain:** Database
2. **Purpose:** Maintains an audit trail of every status change on a candidate's application.
3. **What it contains:** `TenantId`, `ApplicationId`, `FromStatus` (`ApplicationStatus?`), `ToStatus`, `Note`, `ChangedBy`, `ChangedAt`.
4. **How it works:** Inserted whenever an application is created (`Applied`), shortlisted, scheduled/rescheduled for interview, hired, or rejected.
5. **Connections:** Mapped to `application_status_history` with Cascade delete from `applications`; displayed in `CandidateDetailsComponent`.
6. **Important notes:** `FromStatus` is `null` on the initial submission entry.

#### `src/Platform.Domain/Entities/AuditLog.cs`
1. **Domain:** Database
2. **Purpose:** Records security and administrative actions across a tenant for compliance and troubleshooting.
3. **What it contains:** `TenantId`, `Actor`, `Action`, `EntityType`, `EntityId`, `DetailsJson`, `Ip`, `CreatedAt`.
4. **How it works:** Written by `AuditLogger.LogAsync` after business mutations and queried by Setup -> Audit log.
5. **Connections:** Mapped to `audit_logs`; written by `AuditLogger.cs`; read by `PlatformPostingRepository.cs`.
6. **Important notes:** Actions include `AUTH_LOGIN`, `JOB_CONFIRMED`, `LINKEDIN_AUTO_POSTED`, `INTERVIEW_SCHEDULED`, `APPLICATION_HIRED`, etc.

#### `src/Platform.Domain/Entities/Counter.cs`
1. **Domain:** Database
2. **Purpose:** Stores sequential numeric counters per tenant so job codes (`JOB0001`) and application codes (`APP-2026-0001`) are unique and gap-free.
3. **What it contains:** `TenantId`, `CounterKey` (`JOB` or `APP-{year}`), `Value`.
4. **How it works:** Locked and incremented atomically inside MySQL transactions by `CounterService.cs`.
5. **Connections:** Mapped to `counters` with unique index `(tenant_id, counter_key)`.
6. **Important notes:** Do not update manually while the API is running.

#### `src/Platform.Domain/Entities/EmailConnection.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Stores a tenant's encrypted SMTP mailbox settings used to send confirmation, shortlist, interview, and offer emails.
3. **What it contains:** `TenantId`, `Host`, `Port`, `Security` (`SmtpSecurityMode`), `Username`, `EncryptedPassword`, `FromName`, `FromAddress`, `LastTestAt`, `LastTestOk`.
4. **How it works:** Saved in Setup -> Email (`EmailService.cs`) and decrypted at send time by `OutboxEmailProcessor.cs`.
5. **Connections:** Mapped to `email_connections` (1 row per tenant).
6. **Important notes:** `EncryptedPassword` is AES-256-GCM ciphertext (`v1:...`), never plaintext.

#### `src/Platform.Domain/Entities/EmailOutbox.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Implements the **Transactional Outbox pattern**—a database queue ensuring emails are never lost if SMTP is temporarily down and are never sent twice.
3. **What it contains:** `TenantId`, `EmailType`, `ApplicationId`, `ToEmail`, `Subject`, `BodyHtml`, `Status` (`EmailOutboxStatus`), `Attempts`, `LastError`, `QueuedAt`, `NextAttemptAt`, `SentAt`, `IdempotencyKey`.
4. **How it works:** Business services insert `Queued` rows; `OutboxEmailProcessor` polls due rows, retries up to 3 times with backoff, and enforces `IdempotencyKey` uniqueness.
5. **Connections:** Mapped to `email_outbox`; written by `EmailService`, `InterviewService`, `EvaluationService`; processed by `OutboxEmailProcessor`.
6. **Important notes:** `IdempotencyKey` is unique per tenant to prevent duplicate sends.

#### `src/Platform.Domain/Entities/EmailTemplate.cs`
1. **Domain:** Database
2. **Purpose:** Stores tenant-customized email subjects and HTML bodies for each of the 4 system email types.
3. **What it contains:** `TenantId`, `TemplateType` (`EmailTemplateType`), `Name`, `Subject`, `BodyHtml`, `UpdatedAt`.
4. **How it works:** Lazily seeded with `TemplateRenderer.GetDefaultTemplate` on first access and editable in HR Portal -> Templates.
5. **Connections:** Mapped to `email_templates` with unique `(tenant_id, template_type)`.
6. **Important notes:** Supports `{{...}}` placeholder tokens validated against `TemplateRenderer`'s allowlist.

#### `src/Platform.Domain/Entities/FileRecord.cs`
1. **Domain:** Database
2. **Purpose:** Tracks metadata and integrity hashes for every uploaded binary file stored on disk.
3. **What it contains:** `TenantId`, `Purpose` (`FilePurpose`), `StorageKey`, `OriginalName`, `MimeType`, `SizeBytes`, `Sha256`, `CreatedAt`.
4. **How it works:** Inserted alongside `LocalFileStore.SaveAsync` and deleted on candidate hard-delete or logo replacement.
5. **Connections:** Mapped to `files` table; referenced by `TenantSetting.LogoFileId`, `Application.ResumeFileId/CoverLetterFileId`, and `OnboardingDocumentFile.FileId`.
6. **Important notes:** `StorageKey` is relative to `Storage:Root` (e.g., `tenant-1/resume/<guid>`).

#### `src/Platform.Domain/Entities/GoogleConnection.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Stores a tenant's connected Google account email and encrypted OAuth refresh token for generating Google Meet links.
3. **What it contains:** `TenantId`, `AccountEmail`, `EncryptedRefreshToken`, `ConnectedAt`.
4. **How it works:** Written by `GoogleConnectionService` on OAuth callback and read by `InterviewService` when scheduling Online interviews.
5. **Connections:** Mapped to `google_connections` (1 per tenant).
6. **Important notes:** Only the refresh token is stored (access tokens are minted on demand).

#### `src/Platform.Domain/Entities/Interview.cs`
1. **Domain:** Database
2. **Purpose:** Represents a scheduled Online or Offline interview session for a job.
3. **What it contains:** `TenantId`, `JobId`, `Mode` (`InterviewMode`), `StartsAtUtc`, `EndsAtUtc`, `Address`, `MeetingLink`, `GoogleEventId`, `CreatedAt`.
4. **How it works:** One `Interview` row is created per scheduled batch (sharing one Google Meet link or office address across selected candidates).
5. **Connections:** Mapped to `interviews` (Cascade delete from `jobs`); linked to candidates via `InterviewCandidate`.
6. **Important notes:** `StartsAtUtc`/`EndsAtUtc` are UTC; UI renders them in IST.

#### `src/Platform.Domain/Entities/InterviewCandidate.cs`
1. **Domain:** Database
2. **Purpose:** Join table linking an `Interview` session to each invited candidate `Application` and their invite `EmailOutbox` row.
3. **What it contains:** `TenantId`, `InterviewId`, `ApplicationId`, `OutboxId`.
4. **How it works:** Created in `InterviewService.ScheduleInterviewAsync` and joined in `GoogleAndInterviewRepository.ListInterviewScheduleAsync`.
5. **Connections:** Mapped to `interview_candidates` with Cascade FKs to `interviews` and `applications`.
6. **Important notes:** Unique index `(tenant_id, interview_id, application_id)` prevents duplicate invites in one interview.

#### `src/Platform.Domain/Entities/Job.cs`
1. **Domain:** Database / Backend
2. **Purpose:** Represents a job requisition and enforces its `DRAFT -> OPEN -> CLOSED` state lifecycle.
3. **What it contains:** `TenantId`, `JobCode`, `Title`, `Department`, `Designation`, `Location`, `YearsExperienceText`, `ExpMin`, `ExpMax`, `Vacancies`, `SkillsJson`, `DescriptionHtml`, `DescriptionText`, `PlatformsJson`, `PostingDate`, `Status`, `ConfirmedAt`, `ClosedAt`, `UpdatedAt`, plus `FormatJobCode`, `Confirm()`, and `Close()`.
4. **How it works:** `FormatJobCode` pads sequences to `JobIdPadWidth`; `Confirm()` requires `DRAFT` and transitions to `OPEN`; `Close()` requires `OPEN` and transitions to `CLOSED`.
5. **Connections:** Mapped to `jobs`; referenced by `JobPlatformPost`, `Application`, `Interview`.
6. **Important notes:** Closed jobs cannot be edited (`JobService.UpdateJobAsync` throws `409 JOB_CLOSED`).

#### `src/Platform.Domain/Entities/JobPlatformPost.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Tracks publishing status, external post URL, and auto-post error messages for each platform selected on a job.
3. **What it contains:** `TenantId`, `JobId`, `Platform` (`JobPlatform`), `Status` (`PlatformPostStatus`), `ExternalUrl`, `LastError`, `PostedAt`.
4. **How it works:** Created on `JobService.ConfirmJobAsync`, updated automatically by `LinkedInAutoPostService` or manually via `PlatformPostingService.MarkAsPostedAsync`.
5. **Connections:** Mapped to `job_platform_posts` with unique `(tenant_id, job_id, platform)`.
6. **Important notes:** `LastError` stores up to 2000 chars of diagnostic error when LinkedIn auto-posting fails.

#### `src/Platform.Domain/Entities/LinkedInConnection.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Stores a tenant's connected LinkedIn member identity and encrypted OAuth access/refresh tokens.
3. **What it contains:** `TenantId`, `MemberId`, `DisplayName`, `AccountEmail`, `EncryptedAccessToken`, `EncryptedRefreshToken`, `AccessTokenExpiresAt`, `ConnectedAt`.
4. **How it works:** Saved by `LinkedInConnectionService` on OAuth callback and read/refreshed by `LinkedInAutoPostService` when posting jobs.
5. **Connections:** Mapped to `linkedin_connections` (1 per tenant).
6. **Important notes:** `MemberId` is the OpenID `sub` used to construct `urn:li:person:{MemberId}`.

#### `src/Platform.Domain/Entities/LinkedInPostTemplate.cs`
1. **Domain:** Database / Integration
2. **Purpose:** Stores a tenant's customizable LinkedIn post caption template, `1200x627` SVG card template, and visual card builder configuration.
3. **What it contains:** `TenantId`, `Name`, `CaptionTemplate`, `ImageSvgTemplate`, `VisualConfigJson`, `UpdatedAt`.
4. **How it works:** Managed in HR Portal -> Templates -> LinkedIn Post Template (`LinkedInTemplateService.cs`) and rendered into PNG + caption when posting to LinkedIn.
5. **Connections:** Mapped to `linkedin_post_templates` (1 per tenant).
6. **Important notes:** Falls back to defaults in `LinkedInTemplateRenderer` if no row has been saved yet.

#### `src/Platform.Domain/Entities/Offer.cs`
1. **Domain:** Database
2. **Purpose:** Records a formal job offer issued when a candidate is hired.
3. **What it contains:** `TenantId`, `ApplicationId`, `JoiningDate`, `Subject`, `BodyHtml`, `OutboxId`, `SentAt`.
4. **How it works:** Created once per hired candidate in `EvaluationService.HireAsync` alongside the queued offer letter email.
5. **Connections:** Mapped to `offers` with unique `(tenant_id, application_id)`.
6. **Important notes:** Joining date is parsed in IST and stored as SQL `date`.

#### `src/Platform.Domain/Entities/OnboardingEntities.cs`
1. **Domain:** Database / Backend
2. **Purpose:** Groups the 3 onboarding verification entities (`OnboardingCase`, `OnboardingDocument`, `OnboardingDocumentFile`) and enforces document-verification completion rules.
3. **What it contains:** `OnboardingCase` (`CanComplete`, `Complete`), `OnboardingDocument` (`SetStatus` requiring remark on rejection, `OnFileUploaded` resetting `Rejected` -> `Pending`), and `OnboardingDocumentFile` join entity.
4. **How it works:** A case can only transition to `Completed` once all 3 documents (`ID_PROOF`, `EDUCATION`, `PREV_EMPLOYMENT`) are `Verified` or `NotApplicable`.
5. **Connections:** Mapped to `onboarding_cases`, `onboarding_documents`, and `onboarding_document_files`; managed by `OnboardingService.cs`.
6. **Important notes:** Uploading a new file to a `Rejected` document automatically resets it to `Pending` for re-review.

#### `src/Platform.Domain/Entities/Tenant.cs`
1. **Domain:** Database
2. **Purpose:** Represents a company/organization workspace in the multi-tenant platform.
3. **What it contains:** `Slug`, `Name`, `IsActive`, `JobIdPadWidth` (default `4`).
4. **How it works:** Resolved by `x-tenant-slug` on public routes or user claims on admin routes; controls zero-padding width on `JOB` IDs.
5. **Connections:** Root `tenants` table referenced by most tenant tables.
6. **Important notes:** Does not implement `ITenantOwned` because it IS the tenant.

#### `src/Platform.Domain/Entities/TenantOrigin.cs`
1. **Domain:** Database / Config
2. **Purpose:** Stores approved public website origins (e.g., `http://localhost:4000`, `https://pravion-web.akshmistry00.workers.dev`) allowed to call public APIs for a tenant.
3. **What it contains:** `TenantId`, `Origin`.
4. **How it works:** Managed in Setup -> Website origins and read dynamically by `PublicTenantCorsPolicyProvider`.
5. **Connections:** Mapped to `tenant_origins` with unique `(tenant_id, origin)`.
6. **Important notes:** Origins are stored lowercase without trailing slashes.

#### `src/Platform.Domain/Entities/TenantSetting.cs`
1. **Domain:** Database / Config
2. **Purpose:** Stores tenant-wide company profile information, HR contact details, logo reference, and public Career Website base URL.
3. **What it contains:** `TenantId`, `CompanyName`, `Address`, `ContactEmail`, `HrName`, `HrEmail`, `LogoFileId`, `CareerSiteBaseUrl`.
4. **How it works:** Updated in Setup -> Company; `CareerSiteBaseUrl` is used by `ApplyLinkBuilder` and `LinkedInTemplateService` to build apply links; `Address` prefills Offline interviews.
5. **Connections:** Mapped 1:1 to `tenant_settings` with Cascade FK to `tenants`.
6. **Important notes:** `DatabaseSeeder` seeds `CareerSiteBaseUrl` as `http://localhost:4000` initially, which can be changed via Setup UI.

#### `src/Platform.Domain/Entities/User.cs`
1. **Domain:** Database / Authentication
2. **Purpose:** Represents an HR Portal user account belonging to a tenant.
3. **What it contains:** `TenantId`, `Email`, `PasswordHash`, `FullName`, `IsActive`, `LastLoginAt`.
4. **How it works:** Looked up across tenants during login in `AuthRepository.FindByEmailAsync` and updated on password change or login.
5. **Connections:** Mapped to `users` with unique `(tenant_id, email)`.
6. **Important notes:** Passwords are stored exclusively as salted PBKDF2 hashes from `PasswordHashService`.

#### `src/Platform.Domain/Enums/ApplicationStatus.cs`
1. **Domain:** Backend
2. **Purpose:** Defines valid candidate lifecycle stages.
3. **What it contains:** `Applied`, `Shortlisted`, `InterviewScheduled`, `Hired`, `Rejected`.
4. **How it works:** Serialized as strings in JSON (`JsonStringEnumConverter`) and stored as `varchar(32)` in MySQL.
5. **Connections:** Used by `Application`, `ApplicationStatusHistory`, and UI badges.
6. **Important notes:** `Hired` and `Rejected` are terminal states.

#### `src/Platform.Domain/Enums/EmailOutboxStatus.cs`
1. **Domain:** Integration
2. **Purpose:** Tracks delivery state of queued emails in `email_outbox`.
3. **What it contains:** `Queued`, `Sending`, `Sent`, `Failed`.
4. **How it works:** Transitions `Queued -> Sending -> Sent` (or `Queued` for retry, `Failed` after 3 attempts).
5. **Connections:** Used by `EmailOutbox` and `OutboxEmailProcessor`.
6. **Important notes:** Only `Failed` rows can be retried via `POST /api/v1/admin/emails/{id}/retry`.

#### `src/Platform.Domain/Enums/EmailTemplateType.cs`
1. **Domain:** Integration
2. **Purpose:** Identifies the 4 customizable transactional email templates.
3. **What it contains:** `ApplicantConfirmation`, `Shortlist`, `Interview`, `OfferLetter`.
4. **How it works:** Used as route parameter (`templates/{type}`) and DB key in `email_templates`.
5. **Connections:** Used by `EmailTemplate`, `EmailOutbox`, `TemplateRenderer`, and `EmailTemplatesComponent`.
6. **Important notes:** Stored as `varchar(40)` strings.

#### `src/Platform.Domain/Enums/FilePurpose.cs`
1. **Domain:** Backend
2. **Purpose:** Categorizes uploaded files for storage folder organization and magic-byte validation.
3. **What it contains:** `RESUME`, `COVER_LETTER`, `ONBOARDING_DOC`, `LOGO`.
4. **How it works:** Passed to `FileSignatureChecker.IsValidSignature` and `LocalFileStore.SaveAsync`.
5. **Connections:** Used by `FileRecord`, `PublicApplyService`, `SetupService`, `OnboardingService`.
6. **Important notes:** Each purpose maps to a subfolder under `storage/tenant-{id}/`.

#### `src/Platform.Domain/Enums/InterviewMode.cs`
1. **Domain:** Backend
2. **Purpose:** Distinguishes between in-person and video-call interviews.
3. **What it contains:** `Offline`, `Online`.
4. **How it works:** Determines whether `InterviewService` requires an `Address` (`Offline`) or a Google Meet/manual link (`Online`).
5. **Connections:** Used by `Interview` and `InterviewEmailComponent`.
6. **Important notes:** Stored as `varchar(20)` strings.

#### `src/Platform.Domain/Enums/JobPlatform.cs`
1. **Domain:** Integration
2. **Purpose:** Identifies supported job distribution channels.
3. **What it contains:** `CAREER_PAGE`, `LINKEDIN`, `NAUKRI`.
4. **How it works:** Stored in `Job.PlatformsJson` and `JobPlatformPost.Platform`, and passed in `mark-posted` route.
5. **Connections:** Used by `JobService`, `ManualPlatformAdapter`, `PlatformPostingService`, and HR Portal forms.
6. **Important notes:** `CAREER_PAGE` is required on every job by `JobValidators.cs`? (Actually `JobValidators` requires `Platforms.NotEmpty()`, and `PublicJobsService` only exposes jobs containing `CAREER_PAGE`.)

#### `src/Platform.Domain/Enums/JobStatus.cs`
1. **Domain:** Backend
2. **Purpose:** Defines the 3 lifecycle states of a job requisition.
3. **What it contains:** `DRAFT`, `OPEN`, `CLOSED`.
4. **How it works:** Enforced by `Job.Confirm()` and `Job.Close()`.
5. **Connections:** Used by `Job`, `PublicJobsService`, and `JobPostingListComponent`.
6. **Important notes:** Only `OPEN` jobs accept public applications.

#### `src/Platform.Domain/Enums/OnboardingEnums.cs`
1. **Domain:** Backend
2. **Purpose:** Groups enums for onboarding verification cases, document types, and review statuses.
3. **What it contains:** `OnboardingCaseStatus` (`InProgress`, `Completed`), `OnboardingDocType` (`ID_PROOF`, `EDUCATION`, `PREV_EMPLOYMENT`), `OnboardingDocStatus` (`Pending`, `Verified`, `Rejected`, `NotApplicable`).
4. **How it works:** Used across `OnboardingEntities`, `OnboardingService`, and `HrVerificationDetailComponent`.
5. **Connections:** Stored as `varchar(24)` strings in `onboarding_cases` and `onboarding_documents`.
6. **Important notes:** Every case auto-creates exactly 3 documents—one per `OnboardingDocType`.

#### `src/Platform.Domain/Enums/PlatformPostStatus.cs`
1. **Domain:** Integration
2. **Purpose:** Tracks distribution state per platform for a confirmed job.
3. **What it contains:** `LIVE`, `READY_TO_POST`, `POSTED`, `FAILED`.
4. **How it works:** `CAREER_PAGE` starts `LIVE`; `LINKEDIN`/`NAUKRI` start `READY_TO_POST`; automated/manual LinkedIn publishing transitions to `POSTED` or `FAILED`.
5. **Connections:** Used by `JobPlatformPost`, `PlatformPostingService`, `LinkedInAutoPostService`, and `PlatformPostingComponent`.
6. **Important notes:** `FAILED` was added with the LinkedIn auto-post feature so errors don't block job confirmation.

#### `src/Platform.Domain/Enums/SmtpSecurityMode.cs`
1. **Domain:** Integration
2. **Purpose:** Specifies transport encryption mode for SMTP connections.
3. **What it contains:** `STARTTLS`, `SSL`, `NONE`.
4. **How it works:** Mapped to MailKit `SecureSocketOptions` (`StartTls`, `SslOnConnect`, `None`) in `MailKitEmailSender.cs`.
5. **Connections:** Used by `EmailConnection`, `EmailValidators`, and `SetupComponent`.
6. **Important notes:** Local Mailpit uses `NONE`; Gmail uses `STARTTLS` (587) or `SSL` (465).

#### `src/Platform.Domain/Exceptions/DomainException.cs`
1. **Domain:** Backend
2. **Purpose:** Represents predictable business-rule or validation errors with an HTTP status code and machine-readable code.
3. **What it contains:** `DomainException(string code, string message, int httpStatus = 400, IReadOnlyDictionary<string, string[]>? fields = null)`.
4. **How it works:** Thrown across Domain, Application, and Infrastructure clients, then caught and formatted into JSON by `ExceptionHandlingMiddleware`.
5. **Connections:** Used across virtually every service and tested in `DomainModelTests.cs`.
6. **Important notes:** `Fields` is only populated for field-specific validation errors.

### `src/Platform.Application` (Business Logic & Use Cases — 51 files)

The Application layer is like the **operations rulebook and chef** of the platform: it takes validated requests from API controllers, enforces business rules (like "you cannot reject a hired candidate" or "PDFs must not exceed 5 MB"), and talks to databases and third-party APIs strictly through interfaces (*contracts* that the Infrastructure layer implements later).

#### `src/Platform.Application/Platform.Application.csproj`

1. **Domain:** Config
2. **Purpose:** Defines the .NET build configuration and library dependencies for the Application layer.
3. **What it contains:** `Microsoft.NET.Sdk` project settings, `<RootNamespace>Platform.Application</RootNamespace>`, a project reference to `Platform.Domain.csproj`, and NuGet packages `FluentValidation` (`12.2.0`) and `Microsoft.Extensions.DependencyInjection.Abstractions` (`11.0.0`).
4. **How it works:** Allows business rules and validators to compile independently of databases, HTTP frameworks, or file systems (Clean Architecture).
5. **Connections:** Referenced by `src/Platform.Api/Platform.Api.csproj`, `src/Platform.Infrastructure/Platform.Infrastructure.csproj`, and test projects.
6. **Important notes:** Keep this layer free of EF Core, MailKit, or ASP.NET HTTP dependencies so unit tests stay fast and isolated.

#### `src/Platform.Application/DependencyInjection.cs`

1. **Domain:** Backend / Config
2. **Purpose:** Registers all Application services, validators, template engines, and platform adapters into ASP.NET Core's Dependency Injection container (a built-in directory that automatically creates and supplies classes when controllers ask for them).
3. **What it contains:** `public static class DependencyInjection` with `AddApplication(this IServiceCollection services)`.
4. **How it works:** Registers 12 feature services (`AuthService`, `SetupService`, `JobService`, `PublicJobsService`, `PublicApplyService`, `AdminApplicationsService`, `EmailService`, `GoogleConnectionService`, `LinkedInConnectionService`, `LinkedInTemplateService`, `LinkedInAutoPostService`, `InterviewService`, `EvaluationService`, `OnboardingService`, `PlatformPostingService`) and all 8 FluentValidation validators as **Scoped** (one instance per HTTP request), while registering stateless helpers (`TemplateRenderer`, `LinkedInTemplateRenderer`, and three `ManualPlatformAdapter` singletons for `CAREER_PAGE`, `LINKEDIN`, `NAUKRI`) as **Singleton** (shared across requests).
5. **Connections:** Called once at startup by `src/Platform.Api/Program.cs` and tested by `AuthServiceTests`.
6. **Important notes:** All three `IPlatformAdapter` registrations point to `ManualPlatformAdapter`; adding a new job board later requires registering another `IPlatformAdapter` here.

#### `src/Platform.Application/Common/Models/ErrorResponse.cs`

1. **Domain:** API / Backend
2. **Purpose:** Defines the standard JSON structure returned whenever an API request fails.
3. **What it contains:** Immutable C# `record` types `ApiErrorResponse(ApiErrorDetail Error)` and `ApiErrorDetail(string Code, string Message, IReadOnlyDictionary<string, string[]>? Fields = null)`.
4. **How it works:** Wraps machine-readable error codes (e.g., `VALIDATION_ERROR`, `UNAUTHORIZED`), a human-readable message, and optional per-field validation messages (`Fields`, omitted from JSON when `null`).
5. **Connections:** Produced by `ExceptionHandlingMiddleware`, `TenantAndCsrfMiddleware`, `Program.cs` auth failure handlers, and controllers; validated against `docs/contracts/error-response.schema.json`.
6. **Important notes:** The Angular HR Portal and Career Website both expect `{ error: { code, message, fields } }` on non-2xx responses.

#### `src/Platform.Application/Common/Interfaces/IApplyRateLimiter.cs`

1. **Domain:** API / Authentication
2. **Purpose:** Defines the contract to throttle public job application submissions from the same IP address so bots cannot spam the system.
3. **What it contains:** `public interface IApplyRateLimiter` with `bool TryConsume(string ipAddress)`.
4. **How it works:** Returns `true` if the IP still has quota in the current time window, or `false` to reject with HTTP `429 RATE_LIMITED`.
5. **Connections:** Called by `PublicApplyService`; implemented by `src/Platform.Infrastructure/Security/ApplyRateLimiter.cs`.
6. **Important notes:** Uses sliding-window in-memory counters per IP address.

#### `src/Platform.Application/Common/Interfaces/IAuditLogger.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Provides an interface for recording every important HR action (logins, job confirmations, candidate shortlisting, emails queued, settings changed) into the `audit_logs` table.
3. **What it contains:** `public interface IAuditLogger` with `LogAsync(string actor, string action, string entityType, string entityId, object? details = null, string? ip = null, CancellationToken ct = default)`.
4. **How it works:** Application services call `LogAsync` after mutating data; Infrastructure serializes `details` to JSON and stamps the current `TenantId` and timestamp.
5. **Connections:** Used across almost all `Platform.Application` services; implemented by `src/Platform.Infrastructure/Security/AuditLogger.cs`.
6. **Important notes:** Exposed read-only in the HR Portal under Setup → Audit log via `GET /api/v1/admin/audit-logs`.

#### `src/Platform.Application/Common/Interfaces/IClock.cs`

1. **Domain:** Utilities
2. **Purpose:** Abstracts the system clock (`DateTime.UtcNow`) behind an interface so time-sensitive rules (OTP/OAuth expiry, IST interview cutoff, rate limits) can be tested deterministically.
3. **What it contains:** `public interface IClock` exposing `DateTime UtcNow { get; }`.
4. **How it works:** Returns real UTC time in production and a controllable frozen clock (`FakeClock`) in automated tests.
5. **Connections:** Implemented by `SystemClock.cs`; mocked or replaced by `FakeClock.cs` in tests.
6. **Important notes:** Always store UTC in the database and convert to IST (`+05:30`) only for display or IST business-date validation.

#### `src/Platform.Application/Common/Interfaces/IEmailContracts.cs`

1. **Domain:** Integration / Authentication
2. **Purpose:** Groups the contracts for encrypting sensitive secrets (`ISecretEncryptionService`) and sending SMTP emails (`IEmailSender`, `EmailSmtpSettings`).
3. **What it contains:** `ISecretEncryptionService` (`Encrypt`, `Decrypt`), `EmailSmtpSettings` record (`Host`, `Port`, `Security`, `Username`, `Password`, `FromName`, `FromAddress`), and `IEmailSender` (`SendAsync`).
4. **How it works:** Keeps MailKit SMTP code and AES-GCM cryptography isolated in Infrastructure while letting Application encrypt/decrypt credentials and trigger test emails.
5. **Connections:** Implemented by `AesGcmEncryptionService.cs` and `MailKitEmailSender.cs`; used by `EmailService`, `GoogleConnectionService`, `LinkedInConnectionService`, `LinkedInAutoPostService`, and `InterviewService`.
6. **Important notes:** `ISecretEncryptionService` protects SMTP passwords as well as Google and LinkedIn OAuth tokens stored at rest in MySQL.

#### `src/Platform.Application/Common/Interfaces/IFileStore.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Defines tenant-scoped file persistence (saving, reading, and deleting binary uploads like resumes, cover letters, logos, and onboarding documents).
3. **What it contains:** `StoredFileResult(string StorageKey, long SizeBytes, string Sha256)` and `IFileStore` (`SaveAsync`, `OpenReadAsync`, `DeleteAsync`).
4. **How it works:** Returns a storage key and SHA-256 fingerprint on upload so `files` rows can verify file integrity and serve downloads without exposing raw filesystem paths.
5. **Connections:** Used by `PublicApplyService`, `AdminApplicationsService`, `SetupService`, and `OnboardingService`; implemented by `LocalFileStore.cs`.
6. **Important notes:** Swapping local disk storage for cloud object storage (such as S3 or R2) in the future only requires a new `IFileStore` implementation.

#### `src/Platform.Application/Common/Interfaces/IGoogleContracts.cs`

1. **Domain:** Integration
2. **Purpose:** Defines the contracts for Google OAuth 2.0 sign-in and Google Calendar + Google Meet event creation.
3. **What it contains:** Records `GoogleOAuthTokenResult`, `GoogleMeetEventRequest`, `GoogleMeetCreationResult`, and interfaces `IGoogleOAuthClient` (`IsConfigured`, `BuildAuthorizationUrl`, `ExchangeCodeAsync`, `RefreshAccessTokenAsync`) and `IGoogleCalendarService` (`CreateMeetEventAsync`).
4. **How it works:** Decouples HTTP calls to Google endpoints from business workflows so interview scheduling tests can mock Google Calendar cleanly.
5. **Connections:** Used by `GoogleConnectionService` and `InterviewService`; implemented by `GoogleOAuthClient.cs` and `GoogleCalendarService.cs`.
6. **Important notes:** `IsConfigured` reflects whether `Google__ClientId` and `Google__ClientSecret` are non-empty on the server.

#### `src/Platform.Application/Common/Interfaces/IHtmlSanitizerService.cs`

1. **Domain:** Utilities / Authentication
2. **Purpose:** Defines HTML cleaning and plain-text extraction to block Cross-Site Scripting (XSS — malicious `<script>` or event handlers injected into rich text).
3. **What it contains:** `public interface IHtmlSanitizerService` with `Sanitize(string html)` and `ToPlainText(string html)`.
4. **How it works:** Strips dangerous tags/attributes before saving job descriptions or email bodies, and extracts clean text for job listing summaries.
5. **Connections:** Used by `JobService`, `EmailService`, `InterviewService`, and `EvaluationService`; implemented by `HtmlSanitizerService.cs`.
6. **Important notes:** Ensures rich job descriptions displayed on the public career site cannot execute arbitrary browser scripts.

#### `src/Platform.Application/Common/Interfaces/ILinkedInContracts.cs`

1. **Domain:** Integration
2. **Purpose:** Defines contracts for LinkedIn OAuth 2.0 connection, image+text post publishing, and converting SVG templates into PNG images.
3. **What it contains:** Records `LinkedInOAuthTokenResult`, `LinkedInPostPublishResult`, and interfaces `ILinkedInOAuthClient`, `ILinkedInPostClient`, and `ISvgImageRenderer`.
4. **How it works:** Allows `LinkedInConnectionService`, `LinkedInTemplateService`, and `LinkedInAutoPostService` to generate PNG job cards and publish via LinkedIn APIs without directly importing `HttpClient` or `SkiaSharp`.
5. **Connections:** Implemented by `LinkedInOAuthClient.cs`, `LinkedInPostClient.cs`, and `SvgImageRenderer.cs`.
6. **Important notes:** `AccessTokenExpiresAt` is stored alongside the encrypted token so `LinkedInAutoPostService` knows when a token needs refreshing.

#### `src/Platform.Application/Common/Interfaces/ILoginThrottleService.cs`

1. **Domain:** Authentication
2. **Purpose:** Protects HR login against brute-force password guessing by tracking repeated failed login attempts per IP and email.
3. **What it contains:** `public interface ILoginThrottleService` (`IsBlocked`, `RecordFailure`, `Reset`).
4. **How it works:** After a threshold of wrong passwords, `IsBlocked` returns `true` and `AuthService` rejects requests with HTTP `429 RATE_LIMITED`.
5. **Connections:** Used by `AuthService.cs`; implemented by `LoginThrottleService.cs`.
6. **Important notes:** Successful login calls `Reset` so legitimate users are not locked out after an occasional typo.

#### `src/Platform.Application/Common/Interfaces/IPasswordHashService.cs`

1. **Domain:** Authentication
2. **Purpose:** Abstracts password hashing and verification so plain-text passwords are never stored in the database.
3. **What it contains:** `public interface IPasswordHashService` (`HashPassword`, `VerifyPassword`).
4. **How it works:** Converts plain passwords into salted cryptographic hashes on seed or password change, and verifies guesses during login.
5. **Connections:** Used by `AuthService.cs` and `DatabaseSeeder.cs`; implemented by `PasswordHashService.cs`.
6. **Important notes:** Backed by ASP.NET Core Identity's `PasswordHasher<object>` (PBKDF2).

#### `src/Platform.Application/Common/Interfaces/IRepositories.cs`

1. **Domain:** Database / Backend
2. **Purpose:** Holds core cross-feature repository interfaces (repositories act like filing clerks that fetch and save database rows) for authentication, tenant lookup, and gap-free counters.
3. **What it contains:** `UserWithTenant` record, `IAuthRepository`, `ITenantRepository`, and `ICounterService`.
4. **How it works:** Lets `AuthService` query users across tenants during login, lets middleware validate `x-tenant-slug` and CORS origins, and gives services atomic sequential numbers (`JOB0001`, `APP-2026-0001`).
5. **Connections:** Implemented by `AuthRepository.cs`, `TenantRepository.cs`, and `CounterService.cs`.
6. **Important notes:** Feature-specific repositories live inside each feature's DTO file (`JobDtos.cs`, `EmailDtos.cs`, etc.).

#### `src/Platform.Application/Common/Interfaces/ITenantContext.cs`

1. **Domain:** Authentication / Backend
2. **Purpose:** Holds the current HTTP request's active company (`TenantId` and `TenantSlug`) so every database query is automatically isolated to one company.
3. **What it contains:** `public interface ITenantContext` (`long? TenantId`, `string? TenantSlug`, `SetTenant`, `Clear`).
4. **How it works:** Populated per request by `TenantAndCsrfMiddleware` (or during OAuth callbacks from encrypted state), then read by `PlatformDbContext` global query filters.
5. **Connections:** Implemented by `src/Platform.Infrastructure/Security/TenantContext.cs`; injected across nearly all services and repositories.
6. **Important notes:** If `TenantId` is null when an admin service executes, services fail safely rather than leaking data across tenants.

#### `src/Platform.Application/Features/Applications/AdminApplicationsDtos.cs`

1. **Domain:** Backend / API
2. **Purpose:** Defines all Data Transfer Objects (DTOs — plain data shapes sent to/from APIs) plus repository and service interfaces for reviewing job applications.
3. **What it contains:** DTOs `PostedJobCardDto`, `ApplicationRowDto`, `JobApplicationsListDto`, `StatusHistoryItemDto`, `CandidateDetailDto`, `ShortlistedCandidateDto`, `RejectApplicationRequest`, `ApplicationFileDownloadDto`, `JobApplicationCounts`, plus `IAdminApplicationsRepository` and `IAdminApplicationsService`.
4. **How it works:** Separates API JSON shapes from internal EF Core entities so database changes do not accidentally alter API responses.
5. **Connections:** Used by `AdminApplicationsController`, `AdminApplicationsService`, and `AdminApplicationsRepository`.
6. **Important notes:** `SourceLabel` flows directly into `ApplicationRowDto` and `CandidateDetailDto` for filtering LinkedIn vs Career Website vs Naukri applicants.

#### `src/Platform.Application/Features/Applications/AdminApplicationsService.cs`

1. **Domain:** Backend
2. **Purpose:** Implements all HR candidate review actions: listing posted jobs with counts, filtering applications by source, inspecting details, downloading resumes/cover letters, shortlisting, rejecting, and hard-deleting applications.
3. **What it contains:** `public sealed class AdminApplicationsService : IAdminApplicationsService`.
4. **How it works:** Normalizes source filters (`"All"` → `null`, `"linkedin"` → `"LinkedIn"`, `"naukri"` → `"Naukri.com"`, `"career website"` → `"Career Website"`), enforces domain state transitions (`Shortlist()`, `Reject()`), logs `ApplicationStatusHistory` and `AuditLog` entries, and removes physical PDFs via `IFileStore.DeleteAsync` before deleting database rows on hard delete.
5. **Connections:** `IAdminApplicationsRepository`, `IFileStore`, `IAuditLogger`, `IClock`, called by `AdminApplicationsController`.
6. **Important notes:** Deleting an application permanently erases both DB records and stored resume/cover-letter files (privacy compliance).

#### `src/Platform.Application/Features/Auth/AuthDtos.cs`

1. **Domain:** Authentication / API
2. **Purpose:** Defines login, password-change, and current-user response shapes.
3. **What it contains:** Records `LoginRequest(Email, Password)`, `ChangePasswordRequest(CurrentPassword, NewPassword)`, and `CurrentUserDto(UserId, Email, FullName, TenantId, TenantSlug, CompanyName)`.
4. **How it works:** Carries credentials inward to `AuthController` and returns safe user + tenant metadata (never password hashes) back to Angular.
5. **Connections:** Used by `AuthController`, `AuthService`, `IAuthService`, and `AuthValidators`.
6. **Important notes:** `CurrentUserDto` includes `TenantSlug` and `CompanyName` used to render the HR Portal header.

#### `src/Platform.Application/Features/Auth/IAuthService.cs`

1. **Domain:** Authentication / Backend
2. **Purpose:** Interface decoupling `AuthController` from `AuthService`.
3. **What it contains:** `LoginAsync`, `GetCurrentUserAsync`, and `ChangePasswordAsync`.
4. **How it works:** Standardizes authentication business operations for DI and unit testing.
5. **Connections:** Implemented by `AuthService`; injected into `AuthController`.
6. **Important notes:** Logout and cookie signing itself remain in `AuthController` because they manipulate `HttpContext` cookies.

#### `src/Platform.Application/Features/Auth/AuthValidators.cs`

1. **Domain:** Authentication / Utilities
2. **Purpose:** Validates login and password-change inputs before authentication logic runs.
3. **What it contains:** `LoginRequestValidator` and `ChangePasswordRequestValidator` (FluentValidation rules).
4. **How it works:** Requires valid non-empty email (`<= 255`), non-empty password (`<= 128`), and for password changes a new password of `8..128` characters different from `CurrentPassword`.
5. **Connections:** Registered in `DependencyInjection.cs`; invoked by `AuthController`.
6. **Important notes:** Returns field-keyed `400 VALIDATION_ERROR` responses on failure.

#### `src/Platform.Application/Features/Auth/AuthService.cs`

1. **Domain:** Authentication / Backend
2. **Purpose:** Implements login throttling, anti-enumeration credential checks, session user lookup, and password updates.
3. **What it contains:** `public sealed class AuthService : IAuthService`.
4. **How it works:** Normalizes email, checks `_loginThrottleService.IsBlocked` (`429 RATE_LIMITED`), verifies active user, active tenant, and password hash (returning identical `401 INVALID_CREDENTIALS` whether user is missing or password is wrong so attackers cannot enumerate accounts), updates `LastLoginAt`, sets `ITenantContext`, resets throttle, and writes `AUTH_LOGIN` / `AUTH_CHANGE_PASSWORD` audit logs.
5. **Connections:** `IAuthRepository`, `IPasswordHashService`, `ILoginThrottleService`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Never reveals whether an email exists on failed login.

#### `src/Platform.Application/Features/Emails/EmailDtos.cs`

1. **Domain:** Backend / Integration
2. **Purpose:** Defines DTOs and interfaces for SMTP setup, setup checklist, template editing, placeholder metadata, shortlist bulk emails, and email outbox logs.
3. **What it contains:** 11 DTO records (`EmailConnectionDto`, `UpsertEmailConnectionRequest`, `SendTestEmailResultDto`, `SetupChecklistDto`, `PlaceholderInfoDto`, `EmailTemplateDto`, `UpdateEmailTemplateRequest`, `PreviewEmailResultDto`, `SendShortlistEmailRequest`, `PreviewBulkEmailRequest`, `EmailLogItemDto`) plus `ITemplateRenderer`, `IEmailRepository`, `IEmailService`.
4. **How it works:** Supports every email configuration and candidate communication screen while shielding `EncryptedPassword` from ever leaving the server (`HasPassword` boolean only).
5. **Connections:** Used by `AdminEmailAndTemplatesController`, `EmailService`, `EmailRepository`, and `LinkedInTemplateRenderer`.
6. **Important notes:** `SetupChecklistDto` reports `(EmailConfigured, TemplatesConfigured, GoogleConfigured)` used at the top of the HR Portal Setup tabs.

#### `src/Platform.Application/Features/Emails/EmailValidators.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Validates SMTP connection forms, email template edits, and bulk shortlist email batches.
3. **What it contains:** `UpsertEmailConnectionRequestValidator`, `UpdateEmailTemplateRequestValidator`, and `SendShortlistEmailRequestValidator`.
4. **How it works:** Checks port range `1..65535`, requires non-empty `Username` when `Security != SmtpSecurityMode.NONE`, validates `FromAddress` email format, caps bulk sends at `200` candidates, and limits `BodyHtml` to `100,000` characters.
5. **Connections:** Registered in `DependencyInjection.cs` and called inside `EmailService`.
6. **Important notes:** `Password` is optional on updates (`null`/blank preserves the stored encrypted password).

#### `src/Platform.Application/Features/Emails/TemplateRenderer.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Safe `{{placeholder}}` token substitution engine and branded HTML email wrapper, plus factory defaults for the 4 email template types.
3. **What it contains:** `public sealed partial class TemplateRenderer : ITemplateRenderer` defining 16 allowed placeholders (`candidate_name`, `job_title`, `job_id`, `company_name`, `years_of_experience`, `job_description`, `application_reference`, `interview_date`, `interview_time`, `interview_mode`, `interview_link`, `interview_address`, `interview_location`, `joining_date`, `hr_name`, `hr_email`).
4. **How it works:** Scans text using regex `\{\{\s*([^{}]+?)\s*\}\}`, rejects unknown tokens (`400 UNKNOWN_PLACEHOLDER`) and empty values (`400 MISSING_PLACEHOLDER_VALUE`), HTML-encodes body values to prevent XSS, strips `\r`/`\n` from subjects (preventing email header injection), wraps bodies in a responsive HTML shell with company name and HR footer, and supplies defaults for `ApplicantConfirmation`, `Shortlist`, `Interview`, and `OfferLetter`.
5. **Connections:** Used by `EmailService`, `InterviewService`, and `EvaluationService`; tested by `TemplateRendererTests`.
6. **Important notes:** Ensures broken emails with unreplaced `{{...}}` tags or blank variables are never queued or sent to candidates.

#### `src/Platform.Application/Features/Emails/EmailService.cs`

1. **Domain:** Backend / Integration
2. **Purpose:** Orchestrates SMTP connection management, test email dispatch, lazy default-template seeding, live previews, shortlist email queueing, outbox retries, and applicant confirmation emails.
3. **What it contains:** `public sealed class EmailService : IEmailService`.
4. **How it works:** Encrypts SMTP passwords before saving (or keeps existing password if omitted), verifies SMTP via `_emailSender.SendAsync` on "Send Test Email", lazily seeds missing templates per tenant, sanitizes saved template HTML, queues `EmailOutbox` rows with unique `IdempotencyKey` values (so shortlist/confirmation emails never duplicate), resets `Failed` rows to `Queued` on retry, and swallows missing SMTP configuration on `EnqueueApplicantConfirmationAsync` so public applicants never see a server error if HR forgot SMTP.
5. **Connections:** `IEmailRepository`, `ITemplateRenderer`, `IHtmlSanitizerService`, `ISecretEncryptionService`, `IEmailSender`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Sending shortlist emails leaves candidate status as `Shortlisted` (sending an email does not advance workflow stage).

#### `src/Platform.Application/Features/EvaluationAndOnboarding/EvalAndOnboardingDtos.cs`

1. **Domain:** Backend / API
2. **Purpose:** Defines all request/response contracts and interfaces for post-interview candidate evaluation, hiring/offer letters, and pre-joining onboarding verification.
3. **What it contains:** 15 DTO records (`EvaluationJobCardDto`, `EvaluationCandidateDto`, `EvaluationJobDetailDto`, `SaveEvaluationNotesRequest`, `PreviewOfferRequest`, `PreviewOfferResultDto`, `HireRequest`, `HireResultDto`, `OnboardingCaseListItemDto`, `OnboardingUploadedFileDto`, `OnboardingDocumentDto`, `OnboardingCaseDetailDto`, `UpdateOnboardingDocStatusRequest`, `OnboardingFileUploadInput`, `OnboardingFileDownloadDto`) plus `IEvaluationAndOnboardingRepository`, `IEvaluationService`, `IOnboardingService`.
4. **How it works:** Connects `AdminEvaluationAndOnboardingController` with `EvaluationService`, `OnboardingService`, and `EvaluationAndOnboardingRepository`.
5. **Connections:** Uses `OnboardingDocType`, `OnboardingDocStatus`, `OnboardingCaseStatus`, and `ApplicationStatus` from `Platform.Domain`.
6. **Important notes:** `HireResultDto` returns `VacancyWarning` so HR is alerted—not blocked—when hiring meets or exceeds job openings.

#### `src/Platform.Application/Features/EvaluationAndOnboarding/EvaluationService.cs`

1. **Domain:** Backend
2. **Purpose:** Handles evaluation ratings/notes, offer letter previews, and hiring candidates (queuing the offer email and opening an onboarding case).
3. **What it contains:** `public sealed class EvaluationService : IEvaluationService`.
4. **How it works:** Enforces `1..5` star ratings, validates `JoiningDate` in IST (`ParseFutureOrTodayIstDate`), blocks hiring unless SMTP is configured (`409 EMAIL_NOT_CONFIGURED`) and status is `InterviewScheduled` (`409 INVALID_TRANSITION`), enqueues branded `OfferLetter` `EmailOutbox` row (`IdempotencyKey = offer:{tenantId}:{appId}`), transitions `Application` to `Hired`, creates an `Offer` record plus `OnboardingCase` (`InProgress`) with 3 default `OnboardingDocument` rows (`ID_PROOF`, `EDUCATION`, `PREV_EMPLOYMENT`), and warns if hires ≥ vacancies.
5. **Connections:** `IEvaluationAndOnboardingRepository`, `ITemplateRenderer`, `IHtmlSanitizerService`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Creating an `OnboardingCase` and all 3 checklist documents happens automatically in one database unit upon clicking Hire.

#### `src/Platform.Application/Features/EvaluationAndOnboarding/OnboardingService.cs`

1. **Domain:** Backend
2. **Purpose:** Manages onboarding checklist document uploads, verification/rejection statuses, secure downloads, and final onboarding completion.
3. **What it contains:** `public sealed class OnboardingService : IOnboardingService` (max `5 MB` per file, max `5` files per document).
4. **How it works:** Blocks edits on already `Completed` cases (`409`), checks magic bytes for PDF/PNG/JPEG via `FileSignatureChecker`, stores files via `IFileStore`, calls `doc.OnFileUploaded()` (automatically returning a `Rejected` document back to `Pending` when a replacement is uploaded), enforces remark-required-on-reject via `doc.SetStatus()`, and allows `CompleteCaseAsync` only when all 3 documents are `Verified` or `NotApplicable`.
5. **Connections:** `IEvaluationAndOnboardingRepository`, `IFileStore`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Prevents premature onboarding completion (`DOCUMENTS_INCOMPLETE` `409`) while any document remains `Pending` or `Rejected`.

#### `src/Platform.Application/Features/Interviews/GoogleConnectionService.cs`

1. **Domain:** Integration / Authentication
2. **Purpose:** Runs the server side of Google OAuth 2.0 consent so HR can link a Google account for automated Google Meet links.
3. **What it contains:** `public sealed class GoogleConnectionService : IGoogleConnectionService`.
4. **How it works:** `GetStatusAsync` reports `OAuthConfigured` and `Connected` email; `CreateConnectUrlAsync` encrypts `"{tenantId}|{actor}|{ticks}"` into `state` and returns Google's consent URL; `HandleCallbackAsync` decrypts and validates `state` (20-minute TTL), exchanges `code` for tokens, preserves prior refresh token if Google omits one on re-consent, encrypts the refresh token into `google_connections`, and logs `GOOGLE_CONNECTED`.
5. **Connections:** `IGoogleAndInterviewRepository`, `IGoogleOAuthClient`, `ISecretEncryptionService`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** OAuth `state` encryption prevents CSRF callback spoofing and preserves tenant identity even when redirected back from `accounts.google.com`.

#### `src/Platform.Application/Features/Interviews/InterviewDtos.cs`

1. **Domain:** Backend / Integration
2. **Purpose:** Defines Google connection status/URL DTOs, interview scheduling contracts, and repository/service interfaces.
3. **What it contains:** `GoogleConnectionStatusDto` (with `[JsonPropertyName("oauthConfigured")]`), `GoogleConnectUrlDto`, `ScheduleInterviewRequest`, `PreviewInterviewEmailRequest`, `PreviewInterviewResultDto`, `ScheduleInterviewResultDto`, `InterviewScheduleCandidateDto`, `InterviewScheduleItemDto`, plus `IGoogleAndInterviewRepository`, `IGoogleConnectionService`, `IInterviewService`.
4. **How it works:** Ensures exact JSON camelCase casing (`oauthConfigured` instead of `.NET` default `oAuthConfigured`) for Angular frontend binding.
5. **Connections:** Used by `AdminGoogleController`, `AdminInterviewsController`, `GoogleConnectionService`, `InterviewService`, and `GoogleAndInterviewRepository`.
6. **Important notes:** Explicitly naming `oauthConfigured` fixed a bug where the HR Portal Setup UI displayed Google OAuth as unconfigured despite valid `.env` keys.

#### `src/Platform.Application/Features/Interviews/InterviewService.cs`

1. **Domain:** Backend / Integration
2. **Purpose:** Previews and schedules online/offline candidate interviews in IST, optionally auto-creating a shared Google Meet event and queuing personalized invitation emails.
3. **What it contains:** `public sealed class InterviewService : IInterviewService`.
4. **How it works:** Validates SMTP is configured (`409 EMAIL_NOT_CONFIGURED`), parses IST date/times into future UTC slots via `IstTimeHelper`, ensures every selected candidate is `Shortlisted` or `InterviewScheduled` (allowing rescheduling), either requires an office address (`Offline`) or uses a manual link / mints **one** Google Meet event via Google Calendar (`Online`), inserts `Interview` + `InterviewCandidate` rows, transitions candidates to `InterviewScheduled`, records status history, and queues idempotent `EmailOutbox` invitations (`interview:{tenantId}:{interviewId}:{appId}`).
5. **Connections:** `IGoogleAndInterviewRepository`, `ITemplateRenderer`, `IHtmlSanitizerService`, `IGoogleOAuthClient`, `IGoogleCalendarService`, `ISecretEncryptionService`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Wraps Google API errors into domain-friendly `409 GOOGLE_CALENDAR_ERROR` messages (for example, prompting HR to reconnect if a Google Testing-mode 7-day token expired).

#### `src/Platform.Application/Features/Jobs/JobDtos.cs`

1. **Domain:** Backend / API
2. **Purpose:** Defines admin job creation/update payloads, summary/detail responses, and `IJobRepository` / `IJobService`.
3. **What it contains:** `NextJobIdDto`, `CreateOrUpdateJobRequest`, `JobSummaryAdminDto`, `JobDetailAdminDto`, `IJobRepository`, `IJobService`.
4. **How it works:** Separates draft creation/editing fields from computed database readouts like `ConfirmedAt` and `ClosedAt`.
5. **Connections:** Used by `AdminJobsController`, `JobService`, `JobValidators`, and `JobRepository`.
6. **Important notes:** Notice `JobDetailAdminDto` intentionally uses `IReadOnlyList<string> Skills` and `IReadOnlyList<JobPlatform> Platforms`, whereas the database entity stores JSON arrays.

#### `src/Platform.Application/Features/Jobs/JobService.cs`

1. **Domain:** Backend
2. **Purpose:** Implements the complete job lifecycle (`DRAFT` → `OPEN` → `CLOSED`), experience-range parsing, platform row creation, and automatic LinkedIn trigger on publish.
3. **What it contains:** `public sealed partial class JobService : IJobService` (`JobCounterKey = "JOB"`).
4. **How it works:** Peeks/increments the tenant `"JOB"` counter (`JOB0001`), sanitizes HTML descriptions and extracts plain text (`ToPlainText`), deduplicates skills and platforms, parses numeric `ExpMin`/`ExpMax` via regex `@"\d+"`, confirms jobs by creating `JobPlatformPost` rows (`CAREER_PAGE` starts `LIVE`, others start `READY_TO_POST`), logs audit events, and calls `_linkedInAutoPostService.TryAutoPostOnConfirmAsync` when `JobPlatform.LINKEDIN` is selected.
5. **Connections:** `IJobRepository`, `ICounterService`, `IHtmlSanitizerService`, `ITenantContext`, `IAuditLogger`, `IClock`, optional `ILinkedInAutoPostService`.
6. **Important notes:** Updating a `CLOSED` job is blocked with `409 JOB_CLOSED`; if LinkedIn auto-posting fails during confirmation, the error is logged on `job_platform_posts` without blocking job confirmation.

#### `src/Platform.Application/Features/Jobs/JobValidators.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Validates admin job create/update requests.
3. **What it contains:** `CreateOrUpdateJobRequestValidator`.
4. **How it works:** Enforces `PostingDate` required, length limits (`Title <= 200`, `Department <= 100`, `Designation <= 100`, `Location <= 150`, `YearsOfExperience <= 64`), `Vacancies` `1..1000`, at least one non-empty skill, non-empty description, and at least one selected platform.
5. **Connections:** Invoked by `AdminJobsController` on `POST` and `PUT /api/v1/admin/jobs`.
6. **Important notes:** Registered as scoped validator in `DependencyInjection.cs`.

#### `src/Platform.Application/Features/LinkedIn/LinkedInAutoPostService.cs`

1. **Domain:** Integration / Backend
2. **Purpose:** Automates publishing a rendered PNG job card + caption directly to LinkedIn when a job is confirmed or when HR clicks "Publish to LinkedIn".
3. **What it contains:** `public sealed class LinkedInAutoPostService : ILinkedInAutoPostService`.
4. **How it works:** Skips silently during job confirm if LinkedIn isn't connected (`TryAutoPostOnConfirmAsync`) or throws `409 LINKEDIN_NOT_CONNECTED` on manual trigger (`PublishJobNowAsync`); decrypts the LinkedIn access token (refreshing via `_oauthClient` if within 5 minutes of expiry), calls `LinkedInTemplateService` for PNG bytes and caption text, publishes via `_postClient.PublishImagePostAsync`, updates `JobPlatformPost` to `POSTED` with `ExternalUrl` and `PostedAt`, or captures any API failure into `FAILED` + `LastError`.
5. **Connections:** `ILinkedInRepository`, `ILinkedInTemplateService`, `ILinkedInOAuthClient`, `ILinkedInPostClient`, `ISecretEncryptionService`, `IAuditLogger`, `IClock`.
6. **Important notes:** Auto-post failures never roll back a confirmed job; HR can fix the connection and retry from Platform Posting.

#### `src/Platform.Application/Features/LinkedIn/LinkedInConnectionService.cs`

1. **Domain:** Integration / Authentication
2. **Purpose:** Manages LinkedIn OAuth 2.0 authorization URL generation, callback token exchange, and disconnection.
3. **What it contains:** `public sealed class LinkedInConnectionService : ILinkedInConnectionService`.
4. **How it works:** Mirrors Google OAuth security: validates `IsConfigured`, encrypts and Base64Url-encodes `"{tenantId}|{actor}|{ticks}"` into `state` (20-minute expiry), exchanges authorization `code` for LinkedIn `AccessToken` (+ optional `RefreshToken`), stores encrypted tokens alongside LinkedIn `MemberId` (`sub`), display name, and email in `linkedin_connections`, and audits connect/disconnect actions.
5. **Connections:** `ILinkedInRepository`, `ILinkedInOAuthClient`, `ISecretEncryptionService`, `ITenantContext`, `IAuditLogger`, `IClock`.
6. **Important notes:** Access tokens typically live 60 days; standard LinkedIn self-serve apps omit refresh tokens unless approved by LinkedIn, so `Disconnect`/`Reconnect` is supported cleanly.

#### `src/Platform.Application/Features/LinkedIn/LinkedInDtos.cs`

1. **Domain:** Integration / API
2. **Purpose:** Defines LinkedIn status, template designer visual configuration, preview result, and publish result DTOs, plus LinkedIn repository/service interfaces.
3. **What it contains:** `LinkedInConnectionStatusDto` (`[JsonPropertyName("oauthConfigured")]`), `LinkedInConnectUrlDto`, `LinkedInVisualConfigDto`, `LinkedInPostTemplateDto`, `UpdateLinkedInTemplateRequest`, `PreviewLinkedInTemplateRequest`, `PreviewLinkedInTemplateResultDto`, `LinkedInPublishJobResultDto`, plus `ILinkedInRepository`, `ILinkedInConnectionService`, `ILinkedInTemplateService`, `ILinkedInAutoPostService`.
4. **How it works:** Carries visual card settings (`BackgroundStart`, `BackgroundEnd`, `AccentColor`, `BadgeText`, `FooterText`, `ShowDepartment`, `ShowSkills`, `UseCustomSvg`) between Angular and .NET.
5. **Connections:** Shared across `AdminLinkedInController`, all LinkedIn Application services, and `LinkedInRepository`.
6. **Important notes:** Using `[JsonPropertyName("oauthConfigured")]` avoids C# camelCase converting `OAuth` to `oAuthConfigured`.

#### `src/Platform.Application/Features/LinkedIn/LinkedInTemplateRenderer.cs`

1. **Domain:** Integration / Utilities
2. **Purpose:** Builds the 1200×627 SVG job card graphic and renders both captions and SVGs using job data and `src=linkedin` apply URLs.
3. **What it contains:** `public sealed partial class LinkedInTemplateRenderer` with 10 allowed placeholders (`job_id`, `job_title`, `job_designation`, `years_of_experience`, `location`, `department`, `vacancies`, `skills`, `company_name`, `apply_url`).
4. **How it works:** Generates clean geometric SVG markup from `LinkedInVisualConfigDto` (sanitizing hex colors via regex `^#[0-9a-fA-F]{6}$`), validates placeholder names against unknown tokens, safely truncates long text fields (`job_title`: 42, `job_designation`: 28, `location`: 24, `years_of_experience`: 20, `skills`: 80 chars) and XML-escapes values via `SecurityElement.Escape` before injecting into SVG, and uses `ApplyLinkBuilder` to inject the tracked `src=linkedin` career application URL.
5. **Connections:** Called by `LinkedInTemplateService`; uses `ApplyLinkBuilder` (`PlatformPosting`) and `PlaceholderInfoDto` (`Emails`).
6. **Important notes:** Safe truncation prevents long job titles or skills lists from overflowing the 1200×627 PNG card boundary.

#### `src/Platform.Application/Features/LinkedIn/LinkedInTemplateService.cs`

1. **Domain:** Integration / Backend
2. **Purpose:** Loads, validates, previews (both SVG and Base64 PNG), and saves per-tenant LinkedIn caption and image card templates, and renders real PNG images per job.
3. **What it contains:** `public sealed class LinkedInTemplateService : ILinkedInTemplateService`.
4. **How it works:** Returns saved tenant template or sensible defaults, generates SVG from visual config (unless `UseCustomSvg` is enabled), rejects unknown tokens, test-renders sample SVG into PNG bytes via `ISvgImageRenderer` before saving (`400 INVALID_IMAGE_TEMPLATE` if broken SVG), previews templates with live Base64 PNG output, and builds tracked apply URLs for real jobs via `ApplyLinkBuilder.BuildApplyUrl(..., JobPlatform.LINKEDIN)`.
5. **Connections:** `ILinkedInRepository`, `LinkedInTemplateRenderer`, `ISvgImageRenderer`, `ITenantContext`, `IAuditLogger`, `IClock`, `ApplyLinkBuilder`.
6. **Important notes:** Falls back to `http://localhost:4000` only if `TenantSetting.CareerSiteBaseUrl` is empty.

#### `src/Platform.Application/Features/PlatformPosting/ManualPlatformAdapter.cs`

1. **Domain:** Integration / Backend
2. **Purpose:** Implements `IPlatformAdapter` for supported distribution channels (`CAREER_PAGE`, `LINKEDIN`, `NAUKRI`) to generate tracked apply links and copy-paste listing text.
3. **What it contains:** `public sealed class ManualPlatformAdapter : IPlatformAdapter`.
4. **How it works:** Delegates URL and listing formatting to `ApplyLinkBuilder` and assigns initial post status (`LIVE` for `CAREER_PAGE`, `READY_TO_POST` for external boards).
5. **Connections:** Registered 3 times in `DependencyInjection.cs`; consumed by `PlatformPostingService`.
6. **Important notes:** Even though `LINKEDIN` uses `ManualPlatformAdapter` for initial `READY_TO_POST` status and tracked link generation, `LinkedInAutoPostService` upgrades that row to `POSTED` when auto-publishing succeeds.

#### `src/Platform.Application/Features/PlatformPosting/PlatformPostingDtos.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Defines distribution board DTOs, `IPlatformAdapter`, `IPlatformPostingRepository`, `IPlatformPostingService`, and `ApplyLinkBuilder`.
3. **What it contains:** Records `PlatformPublishContext`, `PlatformPublishResult`, `PlatformPostItemDto`, `JobPlatformPostsDto`, `MarkPlatformPostedRequest`, `AuditLogItemDto`, interfaces, and `public static class ApplyLinkBuilder`.
4. **How it works:** `ApplyLinkBuilder.BuildApplyUrl` creates channel-specific tracked URLs:
   - `LINKEDIN`: `{baseUrl}/careers/{jobCode}/apply?src=linkedin&utm_source=linkedin`
   - `NAUKRI`: `{baseUrl}/careers/{jobCode}?utm_source=naukri&utm_medium=job_listing&utm_campaign={jobCode}`
   - `CAREER_PAGE`: `{baseUrl}/careers/{jobCode}`
   And `BuildListingText` generates ready-to-copy job post text.
5. **Connections:** Used by `ManualPlatformAdapter`, `PlatformPostingService`, `LinkedInTemplateRenderer`, `LinkedInTemplateService`, `AdminPlatformPostingController`, and `PlatformPostingRepository`.
6. **Important notes:** Changing `BuildApplyUrl` immediately updates both Platform Posting UI links and LinkedIn auto-posted captions.

#### `src/Platform.Application/Features/PlatformPosting/PlatformPostingService.cs`

1. **Domain:** Backend
2. **Purpose:** Retrieves per-job platform posting cards (backfilling missing rows cleanly), marks platforms as posted manually, and returns recent audit log entries.
3. **What it contains:** `public sealed class PlatformPostingService : IPlatformPostingService`.
4. **How it works:** Rejects draft jobs (`409 JOB_NOT_CONFIRMED`), loads saved `JobPlatformPost` rows, runs matching adapters to backfill missing platform rows if needed, replaces the `LINKEDIN` `ListingText` with the custom LinkedIn caption from `_linkedInTemplateService.RenderJobCaptionAsync` when available, validates external URLs (`http`/`https`) on `MarkAsPostedAsync`, and clamps audit log `take` between `1` and `200`.
5. **Connections:** `IPlatformPostingRepository`, `IEnumerable<IPlatformAdapter>`, `ITenantContext`, `IAuditLogger`, `IClock`, optional `ILinkedInTemplateService`.
6. **Important notes:** Unifies auto-posted and manually marked external URLs under one `JobPlatformPost` model.

#### `src/Platform.Application/Features/Public/PublicApplyDtos.cs`

1. **Domain:** API / Backend
2. **Purpose:** Defines contracts for receiving public candidate applications (including multipart PDF uploads and UTM tracking) and persisting them.
3. **What it contains:** `PublicApplyFileInput`, `PublicApplyCommand`, `PublicApplyResultDto`, `IPublicApplyService`, and `IApplicationRepository`.
4. **How it works:** Passes uploaded file streams, form text, client IP, honeypot, and tracking parameters (`UtmSource`, `UtmMedium`, `UtmCampaign`) from `PublicApplyController` into `PublicApplyService`.
5. **Connections:** Shared between `PublicApplyController`, `PublicApplyService`, and `ApplicationRepository`.
6. **Important notes:** `PublicApplyResultDto` matches `docs/contracts/application-result.schema.json`.

#### `src/Platform.Application/Features/Public/PublicApplyService.cs`

1. **Domain:** Backend / Integration
2. **Purpose:** Validates and ingests public candidate job applications from the Career Website with spam protection, PDF security checks, duplicate prevention, and confirmation emails.
3. **What it contains:** `public sealed class PublicApplyService : IPublicApplyService` (max `5 MB` per PDF).
4. **How it works:** Checks tenant context, IP rate limit (`429 RATE_LIMITED`), invisible honeypot field (`WebsiteHoneypot` non-empty → `400`), confirms job is `OPEN` and includes `CAREER_PAGE`, validates all fields (`FullName`, `Email`, `TotalExperienceYears`, `Skills`, `ConsentAccepted`), buffers resume & cover letter PDFs (`<= 5 MB`, magic-byte check `%PDF-` via `FileSignatureChecker`), blocks duplicate `(jobId, emailNormalized)` (`409 DUPLICATE_APPLICATION`), stores PDFs via `IFileStore`, generates sequential `APP-{year}-{seq}` code, derives `SourceLabel` (`LinkedIn`, `Naukri.com`, or `Career Website`), saves `Application` + `ApplicationStatusHistory`, and queues an applicant confirmation email.
5. **Connections:** `IPublicJobsRepository`, `IApplicationRepository`, `IFileStore`, `ICounterService`, `IApplyRateLimiter`, `ITenantContext`, `IClock`, optional `IEmailService`, `FileSignatureChecker`.
6. **Important notes:** Every validation failure produces structured field-level error dictionaries so the career site highlights exact form inputs.

#### `src/Platform.Application/Features/Public/PublicJobsDtos.cs`

1. **Domain:** API / Backend
2. **Purpose:** Defines public job listing, filtering, pagination, job detail, and SEO sitemap contracts matching the published JSON Schemas.
3. **What it contains:** `PublicJobSummaryDto`, `PublicJobFiltersDto`, `PublicJobListResponseDto`, `PublicJobDetailDto`, `PublicSitemapJobDto`, `PublicSitemapResponseDto`, `PublicJobsQuery`, `IPublicJobsService`, `IPublicJobsRepository`.
4. **How it works:** Provides lean, public-safe fields (omitting internal draft flags, tenant IDs, or applicant stats).
5. **Connections:** Used by `PublicJobsController`, `PublicJobsService`, `PublicJobsRepository`, and `PublicApiContractTests`.
6. **Important notes:** Field names must remain synchronized with `docs/contracts/*.schema.json` and the Angular Career Website.

#### `src/Platform.Application/Features/Public/PublicJobsService.cs`

1. **Domain:** Backend
2. **Purpose:** Queries open career-page jobs with search/department/location filters, serves single job details, and provides sitemap metadata.
3. **What it contains:** `public sealed class PublicJobsService : IPublicJobsService`.
4. **How it works:** Filters out `DRAFT` jobs and any job without `JobPlatform.CAREER_PAGE`; `ListJobsAsync` also excludes `CLOSED` jobs, extracts filter dropdown options (`Departments`, `Locations`), searches case-insensitively across code/title/designation/department/location/text/skills, caps `PageSize` to `1..50`, and truncates `Summary` to 200 characters; `GetJobDetailAsync` intentionally keeps `CLOSED` career-page jobs accessible with `State = "CLOSED"` so shared links show "Position closed" rather than broken 404s.
5. **Connections:** `IPublicJobsRepository`, `Job`, `JobStatus`, `JobPlatform`, `DomainException`.
6. **Important notes:** Both `PublicJobsServiceTests` and `PublicJobsEndpointsTests` lock down the 200-character summary cap and closed-job detail behavior.

#### `src/Platform.Application/Features/Setup/FileSignatureChecker.cs`

1. **Domain:** Authentication / Utilities
2. **Purpose:** Verifies uploaded files by inspecting their actual binary "magic bytes" (header signatures inside the file) rather than trusting file extensions or browser MIME types alone.
3. **What it contains:** `public static class FileSignatureChecker` with `IsValidSignature(FilePurpose purpose, string fileName, string contentType, ReadOnlySpan<byte> headerBytes)`.
4. **How it works:** Checks `%PDF-` (`25 50 44 46 2D`) for `RESUME`/`COVER_LETTER`, PNG (`89 50 4E 47 0D 0A 1A 0A`) or JPEG (`FF D8 FF`) for `LOGO`, and PDF/PNG/JPEG for `ONBOARDING_DOC`, rejecting renamed `.exe` or script files (`415 UNSUPPORTED_FILE_TYPE`).
5. **Connections:** Used by `SetupService`, `PublicApplyService`, and `OnboardingService`.
6. **Important notes:** Even if someone renames `malware.exe` to `resume.pdf`, `FileSignatureChecker` rejects it immediately.

#### `src/Platform.Application/Features/Setup/ISetupService.cs`

1. **Domain:** Backend / API
2. **Purpose:** Interface decoupling `AdminSettingsController` from `SetupService`.
3. **What it contains:** `GetCompanyProfileAsync`, `UpdateCompanyProfileAsync`, `UploadLogoAsync`, `GetLogoAsync`, `GetOriginsAsync`, `UpdateOriginsAsync`.
4. **How it works:** Defines company setup, branding logo, and CORS allowlist operations.
5. **Connections:** Implemented by `SetupService`; injected by `AdminSettingsController`.
6. **Important notes:** Clean boundary for testing controller responses.

#### `src/Platform.Application/Features/Setup/SetupDtos.cs`

1. **Domain:** Backend / API
2. **Purpose:** Defines setup DTOs and `ISetupRepository` for company profile, logo stream, and CORS origins.
3. **What it contains:** `CompanyProfileDto`, `UpdateCompanyProfileRequest`, `OriginsDto`, `UpdateOriginsRequest`, `LogoContentDto`, and `ISetupRepository`.
4. **How it works:** Transfers company branding (`CareerSiteBaseUrl`, `JobIdPadWidth`), logo streams, and origin arrays across layers.
5. **Connections:** Used by `AdminSettingsController`, `SetupService`, `SetupValidators`, and `SetupRepository`.
6. **Important notes:** `CareerSiteBaseUrl` drives every tracked career link generated across the platform.

#### `src/Platform.Application/Features/Setup/SetupService.cs`

1. **Domain:** Backend
2. **Purpose:** Updates company branding and job ID padding width, stores/replaces PNG/JPEG logos (`<= 1 MB`), and normalizes allowed Career Website CORS origins.
3. **What it contains:** `public sealed class SetupService : ISetupService` (`MaxLogoBytes = 1 MB`, `LogoUrlPath = "/api/v1/admin/settings/logo"`).
4. **How it works:** Strips trailing slashes from `CareerSiteBaseUrl`, syncs `Tenant.Name` and `Tenant.JobIdPadWidth`, validates uploaded logos with `FileSignatureChecker`, deletes the old logo file from disk + DB on replacement, normalizes origins (`Uri.GetLeftPart(UriPartial.Authority)` lowercase, deduplicated), and records audit logs (`SETTINGS_COMPANY_UPDATED`, `SETTINGS_LOGO_UPDATED`, `SETTINGS_ORIGINS_UPDATED`).
5. **Connections:** `ISetupRepository`, `IFileStore`, `ITenantContext`, `IAuditLogger`, `IClock`, `FileSignatureChecker`.
6. **Important notes:** Adding a Career Website domain (like `https://pravion-web.akshmistry00.workers.dev`) in Website Origins is required before browsers allow public API requests from that domain.

#### `src/Platform.Application/Features/Setup/SetupValidators.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Validates company settings and CORS origin URLs.
3. **What it contains:** `UpdateCompanyProfileRequestValidator` (`JobIdPadWidth` `3..8`, valid emails and `CareerSiteBaseUrl`) and `UpdateOriginsRequestValidator` (each origin max 255 chars, no trailing `/`, absolute `http`/`https`, `PathAndQuery == "/"`, no fragments or userinfo).
4. **How it works:** Prevents malformed CORS origins (like URLs containing paths or query strings) from entering `tenant_origins`.
5. **Connections:** Registered in `DependencyInjection.cs` and called by `AdminSettingsController`.
6. **Important notes:** Trailing slashes on origins are rejected by validator (or normalized) because browsers send `Origin` headers without paths or trailing slashes.

### `src/Platform.Infrastructure` (Databases, Encryption, Email & External Integrations — 51 files)

If the Application layer is the rulebook, the Infrastructure layer is **the kitchen, delivery trucks, safe, and filing cabinets**: it actually connects to MySQL 8, encrypts secrets with AES-256-GCM, delivers SMTP emails via MailKit, calls Google Calendar and LinkedIn REST APIs, renders PNG job cards using SkiaSharp, and saves uploaded PDFs/images onto disk.

#### `src/Platform.Infrastructure/Platform.Infrastructure.csproj`

1. **Domain:** Config
2. **Purpose:** Defines project build settings and third-party NuGet dependencies needed by the Infrastructure layer.
3. **What it contains:** `Microsoft.NET.Sdk` config (`<RootNamespace>Platform.Infrastructure</RootNamespace>`), project references to `Platform.Application` and `Platform.Domain`, and NuGet packages `HtmlSanitizer` (`11.0.75`), `MailKit` (`5.0.0`), `Microsoft.Extensions.Identity.Core` (`11.0.0`), `MySqlConnector` (`2.6.2`), `Pomelo.EntityFrameworkCore.MySql` (`9.0.0`), and `Svg.Skia` (`5.2.5`).
4. **How it works:** Pulls in the database driver, SMTP engine, password hasher, HTML sanitizer, and native SVG-to-PNG rasterizer.
5. **Connections:** Referenced by `src/Platform.Api/Platform.Api.csproj` and `tests/Platform.Api.IntegrationTests/Platform.Api.IntegrationTests.csproj`.
6. **Important notes:** `Svg.Skia` brings native SkiaSharp libraries used during LinkedIn PNG card generation.

#### `src/Platform.Infrastructure/DependencyInjection.cs`

1. **Domain:** Config / Backend
2. **Purpose:** Wires up Entity Framework Core (MySQL), encryption keys, external HTTP clients, file storage, security services, and all 12 repositories.
3. **What it contains:** `public static class DependencyInjection` with `AddInfrastructure(this IServiceCollection services, IConfiguration configuration)`.
4. **How it works:** Registers `PlatformDbContext` with Pomelo MySQL (`8.0.36`); validates `Encryption:Key` (allows an ephemeral random 32-byte key only in `Development`, `Testing`, or `EF.IsDesignTime`, throwing `InvalidOperationException` in production if unset or still `REPLACE_...`); registers stateless adapters, crypto, rate limiters, clock, sanitizer, and `LocalFileStore` as **Singletons**; and registers `TenantContext`, `OutboxEmailProcessor`, `CounterService`, `AuditLogger`, and all repositories as **Scoped**.
5. **Connections:** Called in `src/Platform.Api/Program.cs`; reads `ConnectionStrings:Default`, `Storage:Root`, `Encryption:Key`, `ASPNETCORE_ENVIRONMENT`, and passes `IConfiguration` to Google and LinkedIn clients.
6. **Important notes:** Always set a persistent 32-byte base64 `Encryption__Key` in `.env`, because regenerating an ephemeral key makes previously encrypted SMTP/Google/LinkedIn tokens unreadable after restart.

#### `src/Platform.Infrastructure/Email/MailKitEmailSender.cs`

1. **Domain:** Integration
2. **Purpose:** Sends MIME HTML emails over SMTP using each tenant's configured mail server (Gmail, Microsoft 365, SendGrid, Mailpit, etc.).
3. **What it contains:** `public sealed class MailKitEmailSender : IEmailSender` with `SendAsync`.
4. **How it works:** Builds a `MimeMessage` with `FromName`/`FromAddress`, recipient, subject, and HTML body; maps `SmtpSecurityMode` (`NONE`, `STARTTLS`, `SSL`) to MailKit `SecureSocketOptions`; opens an `SmtpClient` with a 15-second timeout; authenticates when `Username` is provided; transmits the email; and disconnects cleanly.
5. **Connections:** Implements `IEmailSender`; called by `OutboxEmailProcessor` and `EmailService.SendTestEmailAsync`.
6. **Important notes:** The 15-second timeout protects background worker threads from hanging when an external SMTP port is blocked.

#### `src/Platform.Infrastructure/Email/OutboxEmailProcessor.cs`

1. **Domain:** Integration / Database
2. **Purpose:** Reliably drains the `email_outbox` queue (using the **Transactional Outbox** pattern — writing emails to a database table first so network hiccups never lose messages).
3. **What it contains:** `public sealed class OutboxEmailProcessor` (`MaxAttempts = 3`), `ProcessBatchAsync`, `ComputeNextAttemptAt`, and `MarkFailure`.
4. **How it works:** Opens a DB transaction, claims up to 20 due rows with MySQL `FOR UPDATE SKIP LOCKED` across all tenants (`.IgnoreQueryFilters()`), flips them to `Sending`, verifies `IdempotencyKey` hasn't already been marked `Sent`, enforces optional per-tenant pacing delay, decrypts SMTP password, calls `MailKitEmailSender.SendAsync`, marks `Sent` on success, or increments `Attempts` with exponential backoff ($10s$, $20s$, then `Failed` at 3 attempts, truncating `LastError` to 2000 chars).
5. **Connections:** Driven every few seconds by `OutboxEmailBackgroundService`; uses `PlatformDbContext`, `ISecretEncryptionService`, `IEmailSender`, `IClock`; tested by `EmailOutboxIntegrationTests`.
6. **Important notes:** Because of `FOR UPDATE SKIP LOCKED` and `IdempotencyKey`, scaling to multiple API instances will not double-send candidate emails.

#### `src/Platform.Infrastructure/Google/GoogleCalendarService.cs`

1. **Domain:** Integration
2. **Purpose:** Calls Google Calendar API v3 to create a calendar event with an auto-generated Google Meet video conference link.
3. **What it contains:** `public sealed class GoogleCalendarService : IGoogleCalendarService` with `CreateMeetEventAsync`.
4. **How it works:** Converts `StartsAtUtc`/`EndsAtUtc` into IST (`+05:30`, `"Asia/Kolkata"`), sends an authenticated `POST` to `https://www.googleapis.com/calendar/v3/calendars/primary/events?conferenceDataVersion=1&sendUpdates=none` requesting `conferenceData` (`hangoutsMeet`), and parses `id` plus `hangoutLink` (or video entry point URL).
5. **Connections:** Implements `IGoogleCalendarService`; called by `InterviewService` during Online interview scheduling.
6. **Important notes:** Passes `sendUpdates=none` intentionally so Google does not send a separate generic calendar invite alongside the company's branded invitation email.

#### `src/Platform.Infrastructure/Google/GoogleOAuthClient.cs`

1. **Domain:** Integration / Authentication
2. **Purpose:** Handles Google OAuth 2.0 consent URLs, authorization-code exchange, user email lookup, and access-token refreshing.
3. **What it contains:** `public sealed class GoogleOAuthClient : IGoogleOAuthClient` with `IsConfigured`, `BuildAuthorizationUrl`, `ExchangeCodeAsync`, `RefreshAccessTokenAsync`.
4. **How it works:** Checks `Google:ClientId` and `Google:ClientSecret` (ignoring unset or `REPLACE_` placeholders); builds consent URLs requesting `calendar.events` and `userinfo.email` with `access_type=offline`; exchanges codes at `https://oauth2.googleapis.com/token`; fetches the connected email from `https://www.googleapis.com/oauth2/v3/userinfo`; and refreshes expired access tokens using stored refresh tokens.
5. **Connections:** Implements `IGoogleOAuthClient`; called by `GoogleConnectionService` and `InterviewService`.
6. **Important notes:** Uses config keys `Google:ClientId`, `Google:ClientSecret`, and `Google:RedirectUri` (defaulting to `http://localhost:3100/api/v1/admin/settings/google/callback`). If Google Cloud app is in Testing mode, refresh tokens expire roughly every 7 days (`409 GOOGLE_RECONNECT_REQUIRED`).

#### `src/Platform.Infrastructure/LinkedIn/LinkedInOAuthClient.cs`

1. **Domain:** Integration / Authentication
2. **Purpose:** Handles LinkedIn OAuth 2.0 OpenID Connect sign-in, token exchange, member profile resolution, and optional token refresh.
3. **What it contains:** `public sealed class LinkedInOAuthClient : ILinkedInOAuthClient`.
4. **How it works:** Reads `LinkedIn:ClientId`, `LinkedIn:ClientSecret`, and `LinkedIn:RedirectUri`; builds authorization URLs requesting scopes `openid profile email w_member_social`; exchanges `code` at `https://www.linkedin.com/oauth/v2/accessToken` and calculates `AccessTokenExpiresAt` (default 60 days); fetches member `sub` (`MemberId`), `name`, and `email` from `https://api.linkedin.com/v2/userinfo`; and supports refresh-token renewal if provided.
5. **Connections:** Implements `ILinkedInOAuthClient`; used by `LinkedInConnectionService` and `LinkedInAutoPostService`.
6. **Important notes:** Both "Sign In with LinkedIn using OpenID Connect" and "Share on LinkedIn" products must be enabled in the LinkedIn Developer App.

#### `src/Platform.Infrastructure/LinkedIn/LinkedInPostClient.cs`

1. **Domain:** Integration
2. **Purpose:** Publishes an image + caption post directly to the authenticated LinkedIn member's feed using LinkedIn's versioned REST APIs.
3. **What it contains:** `public sealed partial class LinkedInPostClient : ILinkedInPostClient` with `PublishImagePostAsync` and `EscapeLittleText`.
4. **How it works:** Executes LinkedIn's 3-step media post protocol with header `Linkedin-Version: _apiVersion` (`202610` default): (1) `POST https://api.linkedin.com/rest/images?action=initializeUpload` for `urn:li:person:{memberId}`; (2) `PUT` raw PNG bytes to the returned pre-signed upload URL; (3) `POST https://api.linkedin.com/rest/posts` with `PUBLIC` visibility, media URN, alt text, and `EscapeLittleText(commentary)`. Reads `x-restli-id` / `X-LinkedIn-Id` response header to return the live `https://www.linkedin.com/feed/update/{postUrn}` URL.
5. **Connections:** Implements `ILinkedInPostClient`; called by `LinkedInAutoPostService`; reads optional `LinkedIn:ApiVersion`.
6. **Important notes:** `EscapeLittleText` escapes LinkedIn LittleText reserved characters (`\ | { } [ ] ( ) < > @ * ~ _`) in regular text while leaving `http://`/`https://` URLs intact so characters like `(JOB0003)` never truncate a post caption.

#### `src/Platform.Infrastructure/LinkedIn/SvgImageRenderer.cs`

1. **Domain:** Integration / Utilities
2. **Purpose:** Converts generated or custom SVG job-card graphics into crisp PNG images ready for LinkedIn upload and HR Portal preview.
3. **What it contains:** `public sealed class SvgImageRenderer : ISvgImageRenderer` with `RenderSvgToPng(string svgContent)`.
4. **How it works:** Parses the XML SVG string via `Svg.Skia.SKSvg`, computes canvas dimensions from `CullRect` (defaulting to `1200×627`), draws onto a white `SKBitmap`, and encodes PNG bytes at quality `95`.
5. **Connections:** Implements `ISvgImageRenderer`; called by `LinkedInTemplateService`.
6. **Important notes:** Requires valid XML SVG syntax; broken custom SVG triggers an `INVALID_IMAGE_TEMPLATE` `400` error when previewing or saving.

#### `src/Platform.Infrastructure/Persistence/DatabaseSeeder.cs`

1. **Domain:** Database / Authentication / Config
2. **Purpose:** Automatically runs pending EF Core database migrations and ensures the initial tenant, company profile, CORS allowlist, and HR admin login user exist.
3. **What it contains:** `public static class DatabaseSeeder` with `MigrateAndSeedAsync`.
4. **How it works:** Applies all migrations via `db.Database.MigrateAsync`; if `Seed:TenantSlug`, `Seed:HrEmail`, and `Seed:HrPassword` are configured, ensures the `Tenant` (`Pravion Technologies` for `pravion`), default `TenantSetting` (`CareerSiteBaseUrl = http://localhost:4000`), default `TenantOrigin` allowlist (`http://localhost:4000`, `http://localhost:4200`, `https://pravion-web.akshmistry00.workers.dev`), and initial HR `User` (resetting password only if `--reset-seed-password` is passed).
5. **Connections:** Called from `Program.cs` when invoked with `--seed`; uses `PlatformDbContext` and `IPasswordHashService`.
6. **Important notes:** Queries bypass global tenant filters with `.IgnoreQueryFilters()` because seeding executes outside an HTTP request.

#### `src/Platform.Infrastructure/Persistence/PlatformDbContext.cs`

1. **Domain:** Database
2. **Purpose:** The Entity Framework Core database session mapping all 23 C# entities to MySQL tables, indexes, foreign keys, and automatic multi-tenant isolation rules.
3. **What it contains:** `public sealed class PlatformDbContext : DbContext` exposing 23 `DbSet<T>` properties (`Tenants` through `OnboardingDocumentFiles`).
4. **How it works:** Configures `utf8mb4`, `long Id` primary keys, string-stored enums, foreign-key cascade deletes, and unique/composite indexes in `OnModelCreating`. Crucially, `ApplyTenantGlobalQueryFilters` attaches `(long?)e.TenantId == CurrentTenantId` to all 22 `ITenantOwned` entities so tenants can never read each other's rows, and `EnforceTenantIdOnAddedEntities` stamps `TenantId` automatically on inserts.
5. **Connections:** Registered in `DependencyInjection.cs`; uses `ITenantContext`; inspected by EF Core CLI and integration tests.
6. **Important notes:** Cross-tenant background workers (`OutboxEmailProcessor`), pre-login lookups (`AuthRepository`), OAuth callbacks, and `DatabaseSeeder` must explicitly call `.IgnoreQueryFilters()` or they will see 0 rows.

#### `src/Platform.Infrastructure/Persistence/PlatformDbContextFactory.cs`

1. **Domain:** Database / Config
2. **Purpose:** Enables `dotnet ef migrations` CLI commands to instantiate `PlatformDbContext` at design time without booting the full web host.
3. **What it contains:** `public sealed class PlatformDbContextFactory : IDesignTimeDbContextFactory<PlatformDbContext>`.
4. **How it works:** Reads `ConnectionStrings__Default` from environment variables (with a local MySQL 8 port-3308 fallback) and constructs `PlatformDbContext` with a null `ITenantContext`.
5. **Connections:** Used exclusively by `dotnet ef` design-time tooling.
6. **Important notes:** Developers only need this when adding new EF Core schema migrations.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204112730_InitialFoundation.cs`

1. **Domain:** Database
2. **Purpose:** Migration 1: creates the core multi-tenant, auth, settings, counter, and audit foundation tables.
3. **What it contains:** `Up` and `Down` DDL creating `tenants`, `tenant_settings`, `tenant_origins`, `users`, `counters`, and `audit_logs`.
4. **How it works:** Runs once during initial database setup to create base tables, cascade foreign keys to `tenants`, and unique constraints.
5. **Connections:** Executed automatically by `DatabaseSeeder.MigrateAndSeedAsync`.
6. **Important notes:** Never edit already-applied migration files; always generate a new migration for future changes.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204112730_InitialFoundation.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time metadata snapshot capturing the schema state at `InitialFoundation`.
3. **What it contains:** Partial class `[Migration("20261204112730_InitialFoundation")]` `BuildTargetModel(ModelBuilder)`.
4. **How it works:** EF Core inspects this snapshot when rolling back or scaffolding subsequent diffs.
5. **Connections:** Paired with `20261204112730_InitialFoundation.cs`.
6. **Important notes:** Auto-generated by `dotnet ef migrations add`.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204113830_AddFilesTable.cs`

1. **Domain:** Database
2. **Purpose:** Migration 2: creates the `files` metadata table tracking uploaded resumes, cover letters, logos, and onboarding documents.
3. **What it contains:** DDL creating `files` with FK `tenants(Id)` and index `(tenant_id, purpose)`.
4. **How it works:** Stores MIME types, SHA-256 checksums, sizes, and storage keys without putting large binary blobs inside MySQL.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** Binary contents live under `Storage:Root`, while metadata lives in `files`.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204113830_AddFilesTable.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddFilesTable`.
3. **What it contains:** Partial class `BuildTargetModel` for migration `20261204113830_AddFilesTable`.
4. **How it works:** Used internally by EF Core tooling.
5. **Connections:** Paired with `20261204113830_AddFilesTable.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204115109_AddJobsTables.cs`

1. **Domain:** Database
2. **Purpose:** Migration 3: adds job postings and per-platform publishing tracking tables.
3. **What it contains:** DDL creating `jobs` (unique `(tenant_id, job_code)`) and `job_platform_posts` (unique `(tenant_id, job_id, platform)`).
4. **How it works:** Stores job JSON skills/platforms, `longtext` descriptions, status, and publishing status rows.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** Deleting a `Job` cascades to `job_platform_posts`.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204115109_AddJobsTables.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddJobsTables`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261204115109_AddJobsTables`.
4. **How it works:** Used by EF Core migrations history/diff engine.
5. **Connections:** Paired with `20261204115109_AddJobsTables.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204120405_AddApplicationsTables.cs`

1. **Domain:** Database
2. **Purpose:** Migration 4: adds candidate applications and full status transition history tables.
3. **What it contains:** DDL creating `applications` (unique `(tenant_id, application_code)` & `(tenant_id, job_id, email_normalized)`) and `application_status_history`.
4. **How it contains/works:** Enforces duplicate-application uniqueness per job at the database level as well as UTM tracking fields.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** Cascading delete removes `application_status_history` automatically when an application is deleted.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261204120405_AddApplicationsTables.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddApplicationsTables`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261204120405_AddApplicationsTables`.
4. **How it works:** Internal EF Core migration metadata.
5. **Connections:** Paired with `20261204120405_AddApplicationsTables.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208152925_AddEmailTables.cs`

1. **Domain:** Database
2. **Purpose:** Migration 5: creates SMTP settings, custom email templates, and transactional outbox queue tables.
3. **What it contains:** DDL creating `email_connections`, `email_templates`, and `email_outbox` (unique `(tenant_id, idempotency_key)` + polling index `(status, next_attempt_at, queued_at)`).
4. **How it works:** Adds both credential persistence and indexed asynchronous email queue storage.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** The composite index keeps `OutboxEmailProcessor` polling fast even as `email_outbox` grows.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208152925_AddEmailTables.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddEmailTables`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261208152925_AddEmailTables`.
4. **How it works:** Internal EF Core migration metadata.
5. **Connections:** Paired with `20261208152925_AddEmailTables.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208173005_AddGoogleAndInterviewTables.cs`

1. **Domain:** Database
2. **Purpose:** Migration 6: adds Google OAuth tokens, scheduled interviews, and interview-candidate link tables.
3. **What it contains:** DDL creating `google_connections`, `interviews`, and `interview_candidates`.
4. **How it works:** Enables multiple candidates to share one `Interview` (and one Google Meet event) via `interview_candidates`.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** Stores `StartsAtUtc` and `EndsAtUtc` in UTC (`datetime(6)`).

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208173005_AddGoogleAndInterviewTables.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddGoogleAndInterviewTables`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261208173005_AddGoogleAndInterviewTables`.
4. **How it works:** Internal EF Core migration metadata.
5. **Connections:** Paired with `20261208173005_AddGoogleAndInterviewTables.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208174142_AddEvaluationAndOnboardingTables.cs`

1. **Domain:** Database
2. **Purpose:** Migration 7: adds candidate evaluation columns (`evaluation_rating`, `evaluation_note`) plus offers and onboarding verification tables.
3. **What it contains:** `AddColumn` statements on `applications` and `CreateTable` for `offers`, `onboarding_cases`, `onboarding_documents`, and `onboarding_document_files`.
4. **How it works:** Completes the post-interview hiring and pre-joining document verification schema.
5. **Connections:** Executed by EF Core migrations.
6. **Important notes:** Enforces one offer and one onboarding case per `(tenant_id, application_id)`.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261208174142_AddEvaluationAndOnboardingTables.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddEvaluationAndOnboardingTables`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261208174142_AddEvaluationAndOnboardingTables`.
4. **How it works:** Internal EF Core migration metadata.
5. **Connections:** Paired with `20261208174142_AddEvaluationAndOnboardingTables.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261209141028_AddLinkedInIntegration.cs`

1. **Domain:** Database
2. **Purpose:** Migration 8 (Added Feature): adds LinkedIn OAuth connections, LinkedIn card/caption templates, and error tracking on `job_platform_posts`.
3. **What it contains:** `AddColumn` `last_error` on `job_platform_posts` and `CreateTable` for `linkedin_connections` and `linkedin_post_templates`.
4. **How it works:** Stores encrypted LinkedIn OAuth credentials, customizable SVG/caption templates, and auto-post failure diagnostics cleanly.
5. **Connections:** Executed by EF Core migrations; used by all `LinkedIn*` classes.
6. **Important notes:** Latest schema migration on the branch.

#### `src/Platform.Infrastructure/Persistence/Migrations/20261209141028_AddLinkedInIntegration.Designer.cs`

1. **Domain:** Database
2. **Purpose:** EF Core design-time snapshot at `AddLinkedInIntegration`.
3. **What it contains:** Partial class `BuildTargetModel` for `20261209141028_AddLinkedInIntegration`.
4. **How it works:** Internal EF Core migration metadata.
5. **Connections:** Paired with `20261209141028_AddLinkedInIntegration.cs`.
6. **Important notes:** Auto-generated; do not edit manually.

#### `src/Platform.Infrastructure/Persistence/Migrations/PlatformDbContextModelSnapshot.cs`

1. **Domain:** Database
2. **Purpose:** Master EF Core model snapshot representing the current combined schema of all 23 tables.
3. **What it contains:** `[DbContext(typeof(PlatformDbContext))]` `BuildModel(ModelBuilder)` (`utf8mb4`, `MaxIdentifierLength = 64`).
4. **How it works:** EF Core compares `PlatformDbContext` C# changes against this file when generating future migrations.
5. **Connections:** Maintained automatically by `dotnet ef migrations`.
6. **Important notes:** Do not hand-edit unless fixing a merge conflict followed by `dotnet ef migrations` verification.

#### `src/Platform.Infrastructure/Persistence/Repositories/AdminApplicationsRepository.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Executes MySQL queries and cascade deletions for HR application triage.
3. **What it contains:** `public sealed class AdminApplicationsRepository : IAdminApplicationsRepository`.
4. **How it works:** Lists non-draft jobs, aggregates total and `Shortlisted` application counts per job (`GroupBy`), filters applications by `SourceLabel`, loads `ApplicationStatusHistory`, and removes histories, application, and `FileRecord` rows cleanly during deletion.
5. **Connections:** Implements `IAdminApplicationsRepository`; injects `PlatformDbContext`.
6. **Important notes:** Relies on `PlatformDbContext` global tenant filters for automatic multi-tenant isolation.

#### `src/Platform.Infrastructure/Persistence/Repositories/ApplicationRepository.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Persists incoming public job applications, attached file records, and initial status history, plus checks duplicate email submissions.
3. **What it contains:** `public sealed class ApplicationRepository : IApplicationRepository`.
4. **How it works:** Runs `ExistsForJobAndEmailAsync` using `EmailNormalized`, adds `FileRecord`, `Application`, and `ApplicationStatusHistory` entities, and commits via `SaveChangesAsync`.
5. **Connections:** Implements `IApplicationRepository`; called by `PublicApplyService`.
6. **Important notes:** Database unique index `(tenant_id, job_id, email_normalized)` acts as an extra safeguard against race conditions.

#### `src/Platform.Infrastructure/Persistence/Repositories/AuditLogger.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Concrete implementation of `IAuditLogger` writing structured JSON audit trails into `audit_logs`.
3. **What it contains:** `public sealed class AuditLogger : IAuditLogger`.
4. **How it works:** Reads `_tenantContext.TenantId` (no-ops if null), serializes optional `details` with camelCase JSON, sets UTC timestamp from `IClock`, inserts an `AuditLog` row, and calls `SaveChangesAsync` immediately.
5. **Connections:** Implements `IAuditLogger`; called by Application services.
6. **Important notes:** Immediate save ensures audit rows are preserved even when auditing read/auth attempts.

#### `src/Platform.Infrastructure/Persistence/Repositories/AuthRepository.cs`

1. **Domain:** Authentication / Database
2. **Purpose:** Queries `users` with joined `tenants` and `tenant_settings` for login, session verification, and password changes.
3. **What it contains:** `public sealed class AuthRepository : IAuthRepository`.
4. **How it works:** `FindByEmailAsync` intentionally calls `.IgnoreQueryFilters()` because login occurs before the tenant is known, joins tenant and company name into `UserWithTenant`, whereas `FindByIdAsync` honors active tenant filters, and updates password hash or `LastLoginAt`.
5. **Connections:** Implements `IAuthRepository`; called by `AuthService`.
6. **Important notes:** Assumes user email lookup during login resolves to a unique active account.

#### `src/Platform.Infrastructure/Persistence/Repositories/CounterService.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Generates strictly sequential, race-condition-free counter numbers (`JOB0001`, `APP-2026-0001`) per tenant under concurrent requests.
3. **What it contains:** `public sealed class CounterService : ICounterService` with `NextAsync`.
4. **How it works:** Joins an active transaction or starts `IsolationLevel.ReadCommitted`, inserts row `0` safely via `INSERT IGNORE INTO counters`, locks the row with `SELECT value FROM counters ... FOR UPDATE`, increments `value` by 1, writes back, and returns the new sequence.
5. **Connections:** Implements `ICounterService`; called by `JobService` and `PublicApplyService`; stress-tested by 20 parallel requests in `JobEndpointsTests`.
6. **Important notes:** Using MySQL `FOR UPDATE` row locking prevents two HR recruiters from ever getting duplicate Job IDs simultaneously.

#### `src/Platform.Infrastructure/Persistence/Repositories/EmailRepository.cs`

1. **Domain:** Integration / Database
2. **Purpose:** Data access layer for SMTP credentials, email templates, outbox rows, and Google-configured checklist checks.
3. **What it contains:** `public sealed class EmailRepository : IEmailRepository`.
4. **How it works:** Provides both tenant-filtered methods for admin controllers and `.IgnoreQueryFilters()` overloads (`GetEmailConnectionForTenantAsync`, `GetTenantSettingsForTenantAsync`) for OAuth/background flows; caps `ListOutboxAsync` to the latest 200 entries.
5. **Connections:** Implements `IEmailRepository`; used by `EmailService`.
6. **Important notes:** `ListOutboxAsync` limits to 200 rows to keep the Email Log tab snappy.

#### `src/Platform.Infrastructure/Persistence/Repositories/EvaluationAndOnboardingRepository.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Handles database queries across evaluation candidates, hire counts, offers, and multi-document onboarding checklists.
3. **What it contains:** `public sealed class EvaluationAndOnboardingRepository : IEvaluationAndOnboardingRepository`.
4. **How it works:** Aggregates `InterviewScheduled` and `Hired` counts per job, lists onboarding cases joined to applications/jobs/offers/documents, verifies `OnboardingCase.CanComplete(docs)` on detail queries, and joins `OnboardingDocuments` → `OnboardingDocumentFiles` → `Files` on secure downloads.
5. **Connections:** Implements `IEvaluationAndOnboardingRepository`; used by `EvaluationService` and `OnboardingService`.
6. **Important notes:** All file downloads re-check the 3-table tenant/case/document link so a candidate's file ID cannot be guessed across cases.

#### `src/Platform.Infrastructure/Persistence/Repositories/GoogleAndInterviewRepository.cs`

1. **Domain:** Integration / Database
2. **Purpose:** Data access for `google_connections`, `interviews`, `interview_candidates`, and IST schedule formatting.
3. **What it contains:** `public sealed class GoogleAndInterviewRepository : IGoogleAndInterviewRepository`.
4. **How it works:** Stores/deletes tenant Google refresh tokens (including `.IgnoreQueryFilters()` for Google OAuth callbacks), inserts `Interview` and `InterviewCandidate` records, and projects scheduled interviews with UTC→IST strings using `IstTimeHelper`.
5. **Connections:** Implements `IGoogleAndInterviewRepository`; used by `GoogleConnectionService` and `InterviewService`.
6. **Important notes:** Each `Interview` joins to zero or more `InterviewCandidate` rows plus their queued `EmailOutbox` IDs.

#### `src/Platform.Infrastructure/Persistence/Repositories/JobRepository.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Reads/writes tenant `jobs`, peeks the `"JOB"` counter without incrementing, and adds `job_platform_posts` on confirmation.
3. **What it contains:** `public sealed class JobRepository : IJobRepository`.
4. **How it works:** Uses `_tenantContext.TenantId` to read `Tenants` and `Counters`, lists jobs ordered newest first, and persists draft/updated/confirmed/closed job state.
5. **Connections:** Implements `IJobRepository`; used by `JobService`.
6. **Important notes:** `PeekCurrentCounterAsync` is read-only so merely opening the "Post Job" screen never burns a `JOB` number.

#### `src/Platform.Infrastructure/Persistence/Repositories/LinkedInRepository.cs`

1. **Domain:** Integration / Database
2. **Purpose:** Persists and retrieves per-tenant LinkedIn OAuth tokens, LinkedIn card/caption templates, job details, and `JobPlatformPost` rows.
3. **What it contains:** `public sealed class LinkedInRepository : ILinkedInRepository`.
4. **How it works:** Mirrors Google/Email repository patterns, supplying `.IgnoreQueryFilters()` variants (`GetConnectionForTenantAsync`, `GetTemplateForTenantAsync`, `GetTenantSettingsForTenantAsync`) for OAuth callback completion when tenant claims come from encrypted OAuth state rather than cookies.
5. **Connections:** Implements `ILinkedInRepository`; used by `LinkedInConnectionService`, `LinkedInTemplateService`, and `LinkedInAutoPostService`.
6. **Important notes:** Always persists one `LinkedInConnection` and one `LinkedInPostTemplate` row per tenant.

#### `src/Platform.Infrastructure/Persistence/Repositories/PlatformPostingRepository.cs`

1. **Domain:** Integration / Database
2. **Purpose:** Queries `job_platform_posts` and recent `audit_logs` for the Platform Posting and Audit Log tabs.
3. **What it contains:** `public sealed class PlatformPostingRepository : IPlatformPostingRepository`.
4. **How it works:** Loads job settings and platform post rows, saves backfilled rows, and queries `audit_logs` ordered by `CreatedAt DESC, Id DESC` up to `take`.
5. **Connections:** Implements `IPlatformPostingRepository`; used by `PlatformPostingService`.
6. **Important notes:** Audit log query relies on tenant filter (`tenant_id, created_at` index).

#### `src/Platform.Infrastructure/Persistence/Repositories/PublicJobsRepository.cs`

1. **Domain:** Backend / Database
2. **Purpose:** Reads published (`!DRAFT`) jobs for the anonymous public Career Website API.
3. **What it contains:** `public sealed class PublicJobsRepository : IPublicJobsRepository`.
4. **How it works:** Filters out `JobStatus.DRAFT` directly at SQL level; respects active `TenantContext` set from `x-tenant-slug`.
5. **Connections:** Implements `IPublicJobsRepository`; used by `PublicJobsService` and `PublicApplyService`.
6. **Important notes:** Draft jobs never leave the database query on public routes.

#### `src/Platform.Infrastructure/Persistence/Repositories/SetupRepository.cs`

1. **Domain:** Backend / Database / Config
2. **Purpose:** Manages `tenants`, `tenant_settings`, `tenant_origins`, and logo `FileRecord` changes during company setup.
3. **What it contains:** `public sealed class SetupRepository : ISetupRepository`.
4. **How it works:** Fetches company settings and logo files, and executes `ReplaceOriginsAsync` by deleting existing tenant origins and inserting the newly validated origin list.
5. **Connections:** Implements `ISetupRepository`; used by `SetupService`.
6. **Important notes:** Changes to `tenant_origins` take effect immediately for subsequent CORS requests without restarting the API.

#### `src/Platform.Infrastructure/Persistence/Repositories/TenantRepository.cs`

1. **Domain:** Backend / Database / Config
2. **Purpose:** Resolves active tenants by slug and loads allowed CORS origins across active tenants.
3. **What it contains:** `public sealed class TenantRepository : ITenantRepository`.
4. **How it works:** Queries `Tenants` (`IsActive == true`) and uses `.IgnoreQueryFilters()` joined with `Tenants` in `GetActiveOriginsBySlugAsync` and `GetAllActiveOriginsAsync` so `PublicTenantCorsPolicyProvider` can inspect allowed origins before `TenantContext` is populated.
5. **Connections:** Implements `ITenantRepository`; used by `TenantAndCsrfMiddleware` and `PublicTenantCorsPolicyProvider`.
6. **Important notes:** Inactive tenants (`IsActive == false`) are treated as non-existent (`404`) and excluded from CORS.

#### `src/Platform.Infrastructure/Security/AesGcmEncryptionService.cs`

1. **Domain:** Authentication / Utilities
2. **Purpose:** Authenticated symmetric encryption (AES-256-GCM — like locking a diary in an unbreakable tamper-evident safe) for third-party credentials stored in MySQL.
3. **What it contains:** `public sealed class AesGcmEncryptionService : ISecretEncryptionService` (`Encrypt`, `Decrypt`).
4. **How it works:** Takes the 32-byte key from `Encryption:Key`, generates a fresh random 12-byte nonce per call, produces a 16-byte authentication tag alongside ciphertext, and formats payloads as `"v1:" + Base64(nonce || tag || ciphertext)`.
5. **Connections:** Implements `ISecretEncryptionService`; protects SMTP passwords, Google refresh tokens, LinkedIn tokens, and OAuth `state` parameters.
6. **Important notes:** Because of the authentication tag and nonce, even if someone alters 1 character of ciphertext in the database or OAuth `state`, decryption fails immediately.

#### `src/Platform.Infrastructure/Security/ApplyRateLimiter.cs`

1. **Domain:** Authentication / Backend
2. **Purpose:** In-memory sliding-window rate limiter protecting `POST /api/v1/public/jobs/{jobId}/applications` from spam bursts.
3. **What it contains:** `public sealed class ApplyRateLimiter : IApplyRateLimiter` with `TryConsume(string ipAddress)`.
4. **How it works:** Tracks request timestamps per IP in a thread-safe `ConcurrentDictionary<string, Queue<DateTime>>` using `IClock.UtcNow`, allowing up to **20 applications per 15 minutes** per IP.
5. **Connections:** Implements `IApplyRateLimiter`; called by `PublicApplyService`.
6. **Important notes:** Resets on server restart and is per-instance (sufficient for single-node deployment; use Redis if scaling to multiple API instances).

#### `src/Platform.Infrastructure/Security/HtmlSanitizerService.cs`

1. **Domain:** Utilities / Backend
2. **Purpose:** Sanitizes rich HTML inputs to strip dangerous tags/scripts (`XSS`) and extracts plain-text job summaries.
3. **What it contains:** `public sealed partial class HtmlSanitizerService : IHtmlSanitizerService` (`Sanitize`, `ToPlainText`).
4. **How it works:** Configures `Ganss.Xss.HtmlSanitizer` with an explicit allowlist of safe formatting tags (`p`, `br`, `strong`, `b`, `em`, `i`, `u`, `ul`, `ol`, `li`, `h2`, `h3`, `h4`, `blockquote`, `a`), attributes (`href`, `target`, `rel`), and `http`/`https` schemes; `ToPlainText` parses with `AngleSharp` and collapses whitespace.
5. **Connections:** Implements `IHtmlSanitizerService`; used by `JobService`, `EmailService`, `InterviewService`, and `EvaluationService`.
6. **Important notes:** Blocks `<script>`, `onerror=`, `javascript:` links, and dangerous styles across all rich text fields.

#### `src/Platform.Infrastructure/Security/LoginThrottleService.cs`

1. **Domain:** Authentication
2. **Purpose:** Prevents brute-force HR login password guessing per `(IP, email)` pair.
3. **What it contains:** `public sealed class LoginThrottleService : ILoginThrottleService` (`IsBlocked`, `RecordFailure`, `Reset`).
4. **How it works:** Records failed login timestamps keyed by `"{ip}|{email}"` over a 15-minute window using `IClock.UtcNow`; blocks further attempts for 15 minutes once **5 failures** occur (`429 RATE_LIMITED`), clearing the bucket on successful login (`Reset`).
5. **Connections:** Implements `ILoginThrottleService`; called by `AuthService`; tested by `AuthEndpointsTests`.
6. **Important notes:** Keyed by both IP and normalized email so one locked-out user does not block another recruiter on the same office Wi-Fi.

#### `src/Platform.Infrastructure/Security/PasswordHashService.cs`

1. **Domain:** Authentication
2. **Purpose:** Hashes and verifies HR user passwords using ASP.NET Core Identity's salted PBKDF2 algorithm.
3. **What it contains:** `public sealed class PasswordHashService : IPasswordHashService` (`HashPassword`, `VerifyPassword`).
4. **How it works:** Wraps `Microsoft.AspNetCore.Identity.PasswordHasher<object>`, treating both `Success` and `SuccessRehashNeeded` as valid password matches.
5. **Connections:** Implements `IPasswordHashService`; called by `AuthService` and `DatabaseSeeder`.
6. **Important notes:** Each password receives a unique cryptographic salt automatically, so identical passwords never share hashes.

#### `src/Platform.Infrastructure/Security/TenantContext.cs`

1. **Domain:** Authentication / Backend
2. **Purpose:** Scoped per-request store holding the active `TenantId` and `TenantSlug`.
3. **What it contains:** `public sealed class TenantContext : ITenantContext` (`TenantId`, `TenantSlug`, `SetTenant`, `Clear`).
4. **How it works:** Created once per HTTP request; populated by `TenantAndCsrfMiddleware` (from cookie claims or `x-tenant-slug`) or by OAuth callback handlers; read by `PlatformDbContext` and Application services.
5. **Connections:** Implements `ITenantContext`; injected into `PlatformDbContext` and most services/repositories.
6. **Important notes:** Isolated per DI scope—requests never share `TenantContext` state.

#### `src/Platform.Infrastructure/Services/SystemClock.cs`

1. **Domain:** Utilities
2. **Purpose:** Production implementation of `IClock` returning `DateTime.UtcNow`.
3. **What it contains:** `public sealed class SystemClock : IClock` (`UtcNow => DateTime.UtcNow`).
4. **How it works:** Registered as Singleton in production and replaced by `FakeClock` in integration tests.
5. **Connections:** Implements `IClock`.
6. **Important notes:** Guarantees consistent UTC timekeeping across Docker/Linux/Windows hosts.

#### `src/Platform.Infrastructure/Storage/LocalFileStore.cs`

1. **Domain:** Backend / Utilities
2. **Purpose:** Safely reads, writes, and deletes uploaded binary files on the local filesystem inside tenant-specific folders while computing SHA-256 checksums.
3. **What it contains:** `public sealed class LocalFileStore : IFileStore` (`SaveAsync`, `OpenReadAsync`, `DeleteAsync`, `ResolveSafePath`).
4. **How it works:** Computes deterministic nested paths `{_rootPath}/tenant-{tenantId}/{purposeLower}/{guid:N}`, copies stream bytes while hashing via `IncrementalHash(SHA256)`, cleans up partial files on write failure, and guards reads/deletes with `ResolveSafePath` to throw `InvalidOperationException` on any `..` path-traversal escape attempt.
5. **Connections:** Implements `IFileStore`; receives `Storage:Root` from `DependencyInjection.cs`; used by `PublicApplyService`, `AdminApplicationsService`, `SetupService`, and `OnboardingService`; tested by `LocalFileStoreTests`.
6. **Important notes:** In local development, uploaded files live under `src/Platform.Api/storage/`; back up this folder alongside the MySQL database in production.

### `tests` (Automated Domain, Contract, Application & Integration Tests — 50 files)

The test suite follows the **Testing Pyramid**: fast pure C# tests verify domain rules first, JSON schema contract tests lock down API formats for the public Career Website, Application unit tests mock repositories with `NSubstitute`, and Integration tests spin up a real ephemeral MySQL 8 container (`Testcontainers`) via `WebApplicationFactory<Program>`.

#### `tests/Platform.Domain.Tests/Platform.Domain.Tests.csproj`

1. **Domain:** Testing
2. **Purpose:** Defines the xUnit test project targeting the core Domain assembly.
3. **What it contains:** Project reference to `Platform.Domain.csproj` and NuGet dependencies `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `FluentAssertions` (`7.2.0`), `NSubstitute`, and `coverlet.collector`.
4. **How it works:** Runs pure in-memory C# tests without any database, HTTP server, or filesystem setup.
5. **Connections:** Tests classes inside `src/Platform.Domain`.
6. **Important notes:** Executes in milliseconds; ideal first sanity check on CI.

#### `tests/Platform.Domain.Tests/ApplicationDomainTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies candidate application code formatting, UTM source mapping, and allowed candidate status transitions.
3. **What it contains:** `ApplicationDomainTests` with 4 `[Fact]` methods (`Should_FormatApplicationCodeWithYearAndFourDigitSequence_When_Generated`, `Should_DeriveSourceLabelFromUtmSource_When_MappingSources`, `Should_EnforceValidTransitionsAndThrow409OnInvalidMove_When_ChangingStatus`, `Should_StoreApplicationAndHistoryProperties_When_Constructed`).
4. **How it works:** Calls `Application.FormatApplicationCode`, `Application.DeriveSourceLabel`, `Shortlist()`, `MarkInterviewScheduled()`, `Hire()`, and `Reject()`, checking HTTP `409 INVALID_TRANSITION` on illegal moves like `Hired` → `Reject` or `Rejected` → `Shortlist`.
5. **Connections:** Tests `Application`, `ApplicationStatusHistory`, `ApplicationStatus`, and `DomainException`.
6. **Important notes:** Locks down `linkedin` → `LinkedIn` and `naukri` → `Naukri.com` channel attribution rules.

#### `tests/Platform.Domain.Tests/DomainModelTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies defaults, `ITenantOwned` contracts, `DomainException` payloads, and `FileRecord` properties across foundation entities.
3. **What it contains:** `DomainModelTests` with 4 `[Fact]` methods.
4. **How it works:** Checks `Tenant` defaults (`JobIdPadWidth == 4`, `IsActive == true`), `DomainException` fields dictionary, and property integrity for `TenantSetting`, `TenantOrigin`, `User`, `Counter`, `AuditLog`, and `FileRecord`.
5. **Connections:** Tests `Platform.Domain.Common` and `Platform.Domain.Entities` base models.
6. **Important notes:** Ensures every tenant-owned foundation entity implements `ITenantOwned`.

#### `tests/Platform.Domain.Tests/EmailEntityDomainTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies property initialization and enum defaults on email domain entities.
3. **What it contains:** `EmailEntityDomainTests` with 1 `[Fact]`.
4. **How it works:** Instantiates `EmailConnection`, `EmailTemplate`, and `EmailOutbox` and asserts property storage including `SmtpSecurityMode`, `EmailTemplateType`, `EmailOutboxStatus`, and `IdempotencyKey`.
5. **Connections:** Tests `EmailConnection`, `EmailTemplate`, and `EmailOutbox`.
6. **Important notes:** Tagged `Level=Unit`.

#### `tests/Platform.Domain.Tests/EvaluationAndOnboardingDomainTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies IST offer joining-date cutoffs and pre-joining onboarding document verification invariants.
3. **What it contains:** `EvaluationAndOnboardingDomainTests` with 2 `[Fact]` methods (`Should_RejectPastJoiningDate_When_ParsingOfferJoiningDate`, `Should_RequireAllThreeVerifiedOrNotApplicableAndRequireRejectRemark_When_ManagingOnboarding`).
4. **How it works:** Verifies `IstTimeHelper.ParseFutureOrTodayIstDate` rejects past IST dates (`400`), `OnboardingDocument.SetStatus` requires a remark on `Rejected`, `OnFileUploaded()` resets `Rejected` → `Pending`, and `OnboardingCase.Complete` throws `409` while any doc is `Pending`.
5. **Connections:** Tests `IstTimeHelper`, `OnboardingCase`, `OnboardingDocument`, and onboarding enums.
6. **Important notes:** Directly guards `FR-EVA-03`, `FR-ONB-03`, `FR-ONB-05`, and `FR-ONB-06`.

#### `tests/Platform.Domain.Tests/InterviewDomainTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies IST interview slot parsing/formatting and interview entity defaults.
3. **What it contains:** `InterviewDomainTests` with 2 `[Fact]` methods.
4. **How it works:** Checks `IstTimeHelper.ParseIstSlotToUtc`, `FormatIstDate`, and `FormatIstTimeRange` (confirming `+05:30` UTC conversion and `400` exceptions for inverted end/start times or past slots), plus `GoogleConnection`, `Interview`, and `InterviewCandidate` construction.
5. **Connections:** Tests `IstTimeHelper`, `GoogleConnection`, `Interview`, and `InterviewCandidate`.
6. **Important notes:** Crucial for ensuring Indian Standard Time slots convert cleanly to UTC in MySQL.

#### `tests/Platform.Domain.Tests/JobDomainTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies `Job.FormatJobCode` zero-padding and the `DRAFT` → `OPEN` → `CLOSED` state machine.
3. **What it contains:** `JobDomainTests` with 3 `[Fact]` methods.
4. **How it works:** Tests default width 4 (`JOB0001`), custom width 5 (`JOB00001`), valid `Confirm`/`Close` transitions, and HTTP `409` rejection on illegal moves (closing a draft or re-confirming a closed job).
5. **Connections:** Tests `Job`, `JobStatus`, and `DomainException`.
6. **Important notes:** Covers `FR-JOB-01`, `FR-SET-07`, `FR-JOB-05`, and `FR-JOB-08`.

#### `tests/Platform.Contract.Tests/Platform.Contract.Tests.csproj`

1. **Domain:** Testing
2. **Purpose:** Configures schema-validation tests ensuring public API responses never drift from their documented JSON Schemas.
3. **What it contains:** Project references to `Platform.Api.csproj` and `Platform.Application.csproj`, plus `NJsonSchema` (`11.6.2`), `FluentAssertions`, `NSubstitute`, and `xunit`.
4. **How it works:** Loads `docs/contracts/*.schema.json` at test runtime via `NJsonSchema`.
5. **Connections:** Bridges `docs/contracts/` and `Platform.Application` public DTOs.
6. **Important notes:** Any breaking change to a public API field immediately fails this test suite.

#### `tests/Platform.Contract.Tests/PublicApiContractTests.cs`

1. **Domain:** Testing
2. **Purpose:** Validates serialized JSON from public job, apply, sitemap, and error DTOs against all `docs/contracts/*.schema.json` contracts.
3. **What it contains:** `PublicApiContractTests` with 4 `[Fact]` methods (`Level=Contract`).
4. **How it works:** Mocks `IPublicJobsRepository` with `NSubstitute`, calls `PublicJobsService`, serializes results + `ApiErrorResponse` + `PublicApplyResultDto` + website mock shapes, and validates against `job-list-response`, `job-detail`, `sitemap-data`, `error-response`, and `application-result` schemas.
5. **Connections:** Tests `PublicJobsService`, `PublicApplyResultDto`, `ApiErrorResponse`, and `docs/contracts/*.schema.json`.
6. **Important notes:** Protects the Cloudflare-deployed Angular Career Website from unexpected backend payload changes.

#### `tests/Platform.Application.Tests/Platform.Application.Tests.csproj`

1. **Domain:** Testing
2. **Purpose:** Configures the Application-layer unit test project.
3. **What it contains:** Project references to `Platform.Application` and `Platform.Domain`, plus `xunit`, `FluentAssertions`, `NSubstitute`, and `coverlet.collector`.
4. **How it works:** Runs fast mocked tests (`65` tests total) for all feature services and validators.
5. **Connections:** Covers every feature folder inside `src/Platform.Application`.
6. **Important notes:** Runs cleanly without Docker or MySQL.

#### `tests/Platform.Application.Tests/Applications/AdminApplicationsServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies HR application triage workflows, source filter normalization, and cascade hard-deletion of candidate files.
3. **What it contains:** `AdminApplicationsServiceTests` with 5 `[Fact]` methods.
4. **How it works:** Mocks `IAdminApplicationsRepository`, `IFileStore`, `IAuditLogger`, and `IClock` to assert posted-job counts, `"All"` vs `"linkedin"` filter normalization, `Shortlist`/`Reject` status history creation, `404` on missing files, and physical deletion of both resume and cover letter files on `DeleteApplicationAsync`.
5. **Connections:** Tests `AdminApplicationsService`.
6. **Important notes:** Confirms GDPR/privacy compliance on hard deletion.

#### `tests/Platform.Application.Tests/Auth/AuthServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies authentication flows, brute-force throttling responses, anti-enumeration messages, password changes, and `AddApplication()` DI wiring.
3. **What it contains:** `AuthServiceTests` with 7 `[Fact]` methods.
4. **How it works:** Uses mocked `IAuthRepository`, `IPasswordHashService`, and `ILoginThrottleService` to check `429` blocks, identical `401` messages for bad email vs bad password, password update auditing, and DI registration of `IAuthService` and validators.
5. **Connections:** Tests `AuthService`, `DependencyInjection.AddApplication`, and `ApiErrorResponse`.
6. **Important notes:** Guards anti-enumeration security behavior.

#### `tests/Platform.Application.Tests/Auth/AuthValidatorTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies FluentValidation rules for login and change-password requests.
3. **What it contains:** `AuthValidatorTests` with 2 `[Fact]` methods.
4. **How it works:** Tests empty email/password rejection (`LoginRequestValidator`) and minimum 8-char password rules (`ChangePasswordRequestValidator`).
5. **Connections:** Tests `LoginRequestValidator` and `ChangePasswordRequestValidator`.
6. **Important notes:** Pure in-memory validator check.

#### `tests/Platform.Application.Tests/Emails/EmailServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies SMTP configuration encryption, test emails, template validation, bulk shortlist queuing, outbox retries, and confirmation emails.
3. **What it contains:** `EmailServiceTests` with 7 `[Fact]` methods.
4. **How it works:** Combines real `TemplateRenderer` with mocked `IEmailRepository`, `IEmailSender`, and `ISecretEncryptionService` to test preserving passwords on blank updates, `409 EMAIL_NOT_CONFIGURED`, leaving candidate status `Shortlisted` after email send, retrying only `Failed` outbox rows, and template seeding (4 types, 16 placeholders).
5. **Connections:** Tests `EmailService` and `TemplateRenderer`.
6. **Important notes:** Verifies shortlist emails never prematurely advance candidates to `InterviewScheduled`.

#### `tests/Platform.Application.Tests/Emails/TemplateRendererTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies placeholder substitution, XSS HTML-encoding, unknown token detection, and missing-value errors.
3. **What it contains:** `TemplateRendererTests` with 3 `[Fact]` methods.
4. **How it works:** Calls `TemplateRenderer.Render` and `FindUnknownTokens` directly, ensuring `<script>` characters inside candidate names are HTML-encoded and blank tokens raise HTTP `400` naming the placeholder.
5. **Connections:** Tests `TemplateRenderer` and `DomainException`.
6. **Important notes:** Core defense against candidate-supplied HTML injection inside HR emails.

#### `tests/Platform.Application.Tests/Evaluation/EvaluationServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies post-interview hiring rules, vacancy overflow warnings, IST joining-date formatting, and onboarding auto-creation.
3. **What it contains:** `EvaluationServiceTests` with 2 `[Fact]` methods.
4. **How it works:** Ensures only `InterviewScheduled` candidates can be hired (`409` otherwise), hiring creates an `Offer` + `EmailOutbox` + `OnboardingCase` + 3 `OnboardingDocument` rows, and sets `VacancyWarning = true` without blocking when hires meet/exceed vacancies.
5. **Connections:** Tests `EvaluationService`.
6. **Important notes:** Verifies the link between Hiring and Onboarding initialization.

#### `tests/Platform.Application.Tests/Interviews/GoogleConnectionServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies Google OAuth connect URL creation, encrypted state tamper/expiry checks, token storage, and disconnect flow.
3. **What it contains:** `GoogleConnectionServiceTests` with 3 `[Fact]` methods.
4. **How it works:** Mocks `IGoogleOAuthClient`, `ISecretEncryptionService`, and `IGoogleAndInterviewRepository` to verify `409` when unconfigured, valid callback storage of encrypted refresh tokens, `OAUTH_STATE_EXPIRED`, `INVALID_OAUTH_STATE`, and `MISSING_REFRESH_TOKEN`.
5. **Connections:** Tests `GoogleConnectionService`.
6. **Important notes:** Covers security edge cases of the Google OAuth callback.

#### `tests/Platform.Application.Tests/Interviews/InterviewServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies online/offline interview scheduling, batch Google Meet creation, rescheduling, and error handling.
3. **What it contains:** `InterviewServiceTests` with 5 `[Fact]` methods.
4. **How it works:** Asserts that scheduling 2 shortlisted candidates creates **one** shared Google Meet event, requires Google connection unless a manual link is supplied (`409 GOOGLE_NOT_CONNECTED`), defaults Offline address to `TenantSetting.Address`, permits rescheduling `InterviewScheduled` candidates, and surfaces `409 GOOGLE_CALENDAR_ERROR`.
5. **Connections:** Tests `InterviewService`.
6. **Important notes:** Locks down batch Meet link sharing so multiple panel candidates join the same call.

#### `tests/Platform.Application.Tests/Jobs/JobServiceAndValidatorTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies job validator rules, sequential zero-padded `JOB` codes, experience parsing, HTML sanitization checks, and platform row creation on confirm.
3. **What it contains:** `JobServiceAndValidatorTests` with 5 `[Fact]` methods.
4. **How it works:** Asserts custom `JobIdPadWidth = 5` produces `JOB00001`, `"5+ years"` parses to `ExpMin=5, ExpMax=null`, script-only descriptions fail with `400`, confirming sets `CAREER_PAGE` → `LIVE` and external channels → `READY_TO_POST`, and closed jobs reject edits (`409`).
5. **Connections:** Tests `JobService` and `CreateOrUpdateJobRequestValidator`.
6. **Important notes:** Covers `FR-JOB-01` through `FR-JOB-09`.

#### `tests/Platform.Application.Tests/LinkedIn/LinkedInFeatureTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies LinkedIn caption/SVG card rendering, `src=linkedin` apply link injection, and resilient auto-posting behavior.
3. **What it contains:** `LinkedInFeatureTests` with 3 `[Fact]` methods (`Level=Unit`).
4. **How it works:** Verifies `LinkedInTemplateRenderer` renders job details + `src=linkedin` link, `TryAutoPostOnConfirmAsync` transitions `JobPlatformPost` to `POSTED` on success, and catches publish errors gracefully without failing job confirmation (recording `FAILED` + `LastError`).
5. **Connections:** Tests `LinkedInTemplateRenderer`, `LinkedInAutoPostService`, and `ApplyLinkBuilder`.
6. **Important notes:** Added alongside the LinkedIn integration feature.

#### `tests/Platform.Application.Tests/Onboarding/OnboardingServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies onboarding document uploads, file signature checks, max-5-files limit, rejection resets, and completion gatekeeping.
3. **What it contains:** `OnboardingServiceTests` with 3 `[Fact]` methods.
4. **How it works:** Verifies EXE bytes disguised as `.pdf` trigger `415`, uploading resets `Rejected` → `Pending`, uploading a 6th file triggers `409 MAX_FILES_REACHED`, and `CompleteCaseAsync` fails with `409 DOCUMENTS_INCOMPLETE` until all 3 docs are `Verified`/`NotApplicable`.
5. **Connections:** Tests `OnboardingService`.
6. **Important notes:** Directly enforces document verification safety checks.

#### `tests/Platform.Application.Tests/PlatformPosting/PlatformAdapterContractTestsBase.cs`

1. **Domain:** Testing
2. **Purpose:** Defines a reusable adapter contract test base class verified against `ManualPlatformAdapter`.
3. **What it contains:** Abstract `PlatformAdapterContractTestsBase` and concrete `ManualPlatformAdapterTests` (1 `[Fact]`).
4. **How it works:** Runs `PublishAsync`, `UpdateAsync`, `CloseAsync`, and `GetStatusAsync` across `CAREER_PAGE`, `LINKEDIN`, and `NAUKRI`, asserting channel statuses and UTM/source links.
5. **Connections:** Tests `IPlatformAdapter` and `ManualPlatformAdapter`.
6. **Important notes:** Any future external job-board adapter should inherit this base class to verify contract compliance.

#### `tests/Platform.Application.Tests/PlatformPosting/PlatformPostingServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies listing platform post cards, marking platforms manually posted, rejecting unsafe external URLs, and listing audit logs.
3. **What it contains:** `PlatformPostingServiceTests` with 2 `[Fact]` methods.
4. **How it works:** Uses real `ManualPlatformAdapter` instances to test `POSTED` transitions, `409` on draft jobs, `400` on `javascript:` URLs, and `ListAuditLogsAsync`.
5. **Connections:** Tests `PlatformPostingService` and `ManualPlatformAdapter`.
6. **Important notes:** Guards against unsafe URLs in `ExternalUrl`.

#### `tests/Platform.Application.Tests/Public/PublicApplyServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies public job application submission, PDF magic-byte/size validation, honeypot blocking, rate limiting, duplicate detection, and confirmation emails.
3. **What it contains:** `PublicApplyServiceTests` with 5 `[Fact]` methods.
4. **How it works:** Tests `APP-2026-0001` creation, `SourceLabel = "LinkedIn"`, `409 JOB_CLOSED`, `409 DUPLICATE_APPLICATION`, `415` spoofed EXE rejection, `413` >5MB rejection, `400` honeypot/missing fields, `429 RATE_LIMITED`, and confirmation email queuing.
5. **Connections:** Tests `PublicApplyService`.
6. **Important notes:** Thoroughly exercises abuse and validation defenses for public endpoints.

#### `tests/Platform.Application.Tests/Public/PublicJobsServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies public catalog filtering, 200-char summary truncation, closed job detail visibility, and sitemap data.
3. **What it contains:** `PublicJobsServiceTests` with 3 `[Fact]` methods.
4. **How it works:** Asserts `DRAFT` and non-`CAREER_PAGE` jobs never appear publicly, `ListJobsAsync` excludes `CLOSED`, and `GetJobDetailAsync` returns `CLOSED` jobs with `State = "CLOSED"`.
5. **Connections:** Tests `PublicJobsService`.
6. **Important notes:** Directly verifies public vs draft/closed visibility rules.

#### `tests/Platform.Application.Tests/Setup/SetupServiceAndValidatorTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies company profile updates, origin normalization, logo replacement/cleanup, and magic-byte validation across file types.
3. **What it contains:** `SetupServiceAndValidatorTests` with 9 `[Fact]` methods.
4. **How it works:** Tests `UpdateCompanyProfileRequestValidator`, `UpdateOriginsRequestValidator`, `FileSignatureChecker` across PNG/JPEG/PDF/EXE, old logo cleanup on replacement, and CORS origin deduplication.
5. **Connections:** Tests `SetupService`, `SetupValidators`, and `FileSignatureChecker`.
6. **Important notes:** Covers `FR-SET-01`, `FR-SET-05`, `FR-SET-07`, and `NFR-SEC-04`.

#### `tests/Platform.Api.IntegrationTests/Platform.Api.IntegrationTests.csproj`

1. **Domain:** Testing
2. **Purpose:** Configures the API Integration + Infrastructure unit test project.
3. **What it contains:** Project references to all 4 `src/*` projects, plus `Microsoft.AspNetCore.Mvc.Testing` (`10.0.15`), `Testcontainers.MySql`, `Respawn`, `FluentAssertions` (`7.2.0`), `NSubstitute`, and `xunit`.
4. **How it works:** Enables spinning up the full HTTP pipeline against real Docker MySQL 8 containers (`Level=Integration`) alongside fast infrastructure unit tests (`Level=Unit`).
5. **Connections:** Contains both end-to-end endpoint specs and Infrastructure unit specs.
6. **Important notes:** Tests with `Level=Integration` require Docker Desktop running; tests with `--filter "Level=Unit"` run without Docker.

#### `tests/Platform.Api.IntegrationTests/Infrastructure/PlatformWebApplicationFactory.cs`

1. **Domain:** Testing
2. **Purpose:** Shared xUnit test fixture starting a real ephemeral MySQL 8.0 Docker container (`Testcontainers`), running EF Core migrations, and resetting tables cleanly between tests.
3. **What it contains:** `PlatformWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime`.
4. **How it works:** Launches a disposable `mysql:8.0` container, sets `ASPNETCORE_ENVIRONMENT = Testing` and an `Encryption:Key`, overrides `PlatformDbContext` + `IClock` (`FakeClock`), runs `MigrateAsync()`, and initializes `Respawn` (ignoring `__EFMigrationsHistory`) so `ResetDatabaseAsync()` wipes rows in milliseconds between test cases.
5. **Connections:** Used via `IClassFixture<PlatformWebApplicationFactory>` by all 10 integration test classes.
6. **Important notes:** Ensures integration tests run against real MySQL behavior (e.g., `FOR UPDATE SKIP LOCKED`, `utf8mb4`) rather than an in-memory mock DB.

#### `tests/Platform.Api.IntegrationTests/TestDoubles/FakeClock.cs`

1. **Domain:** Testing
2. **Purpose:** Deterministic controllable clock (`IClock`) used in unit and integration tests.
3. **What it contains:** `public sealed class FakeClock : IClock` starting at `2026-12-04T09:00:00Z` with `Advance(TimeSpan)`.
4. **How it works:** Lets tests simulate 15-minute throttle windows or OAuth expiry without `Thread.Sleep`.
5. **Connections:** Registered by `PlatformWebApplicationFactory` and used directly in `ApplyRateLimiterTests` and `LoginThrottleServiceTests`.
6. **Important notes:** Avoids flaky timing bugs in CI.

#### `tests/Platform.Api.IntegrationTests/Applications/ApplicationsPipelineEndpointsTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP + MySQL test verifying candidate listing, secure resume downloads (`nosniff`), shortlisting, cross-tenant `404` isolation, and hard deletion.
3. **What it contains:** `ApplicationsPipelineEndpointsTests` with 1 `[Fact]` (`Level=Integration`).
4. **How it works:** Exercises `/api/v1/auth/login`, `/admin/applications/{id}`, `/resume`, `/shortlist`, `/posted-jobs`, `/shortlisted`, and `DELETE /admin/applications/{id}` across two tenants.
5. **Connections:** Tests `AdminApplicationsController` + `PlatformDbContext` + `LocalFileStore`.
6. **Important notes:** Verifies Tenant B cannot download Tenant A's candidate resumes (`404`).

#### `tests/Platform.Api.IntegrationTests/Auth/AuthEndpointsTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP test verifying login cookies (`HttpOnly`, `SameSite=Lax`), anti-enumeration `401` errors, `429` throttling, CSRF `403` enforcement, and logout/password change.
3. **What it contains:** `AuthEndpointsTests` with 6 `[Fact]` methods (`Level=Integration`).
4. **How it works:** Sends real HTTP requests through `TenantAndCsrfMiddleware` and cookie auth, confirming mutating requests without `x-csrf-token` fail with `403`.
5. **Connections:** Tests `AuthController` and `TenantAndCsrfMiddleware`.
6. **Important notes:** Confirms 6th failed login within 15 minutes returns `429`.

#### `tests/Platform.Api.IntegrationTests/Emails/EmailOutboxIntegrationTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies transactional email queuing on public job application plus `OutboxEmailProcessor` retry, failure (`3` attempts), requeue, and idempotent delivery against real MySQL.
3. **What it contains:** `EmailOutboxIntegrationTests` with 1 `[Fact]` (`Level=Integration`) and inner `RecordingEmailSender`.
4. **How it works:** Submits a real public multipart application, simulates transient SMTP errors via `RecordingEmailSender`, asserts `Failed` after 3 attempts, requeues, and confirms exactly-once sending on retry.
5. **Connections:** Tests `PublicApplyController`, `OutboxEmailProcessor`, and `PlatformDbContext`.
6. **Important notes:** Verifies real MySQL `FOR UPDATE SKIP LOCKED` locking syntax.

#### `tests/Platform.Api.IntegrationTests/Evaluation/EvaluationAndOnboardingIntegrationTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP test of hiring a candidate, auto-creating an onboarding case, rejecting/re-uploading onboarding files, and completing verification.
3. **What it contains:** `EvaluationAndOnboardingIntegrationTests` with 1 `[Fact]` (`Level=Integration`).
4. **How it works:** Walks through `POST .../hire`, doc rejection (`400` without remark, `200` with remark), file upload reset (`Pending`), marking remaining docs `Verified`/`NotApplicable`, and `POST .../complete`.
5. **Connections:** Tests `AdminEvaluationAndOnboardingController` + MySQL + `LocalFileStore`.
6. **Important notes:** Covers `TC-EVA-02`, `TC-ONB-04`, and `TC-ONB-05`.

#### `tests/Platform.Api.IntegrationTests/Interviews/InterviewsIntegrationTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP test verifying batch online interview scheduling mints 1 shared Google Meet link and updates schedule lists.
3. **What it contains:** `InterviewsIntegrationTests` with 1 `[Fact]` (`Level=Integration`) using `FakeGoogleOAuth` and `FakeGoogleCalendar`.
4. **How it works:** Overrides `IGoogleOAuthClient` and `IGoogleCalendarService` via `WithWebHostBuilder`, calls `POST .../interviews` with 2 candidates, asserts 1 calendar call and `202 Accepted`, and checks `GET /api/v1/admin/interviews`.
5. **Connections:** Tests `AdminInterviewsController` and `InterviewService`.
6. **Important notes:** Confirms batch interviews share a single meeting URL.

#### `tests/Platform.Api.IntegrationTests/Jobs/JobEndpointsTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP + concurrency test proving gap-free parallel Job ID generation (`JOB0001`–`JOB0020`), XSS sanitization, lifecycle transitions, and tenant isolation.
3. **What it contains:** `JobEndpointsTests` with 2 `[Fact]` methods (`Level=Integration`).
4. **How it works:** Fires 20 concurrent `POST /api/v1/admin/jobs` calls to test `CounterService` row locks, and tests Tenant B isolation (`404`) + `<script>` removal.
5. **Connections:** Tests `AdminJobsController` and `CounterService`.
6. **Important notes:** Directly stress-tests MySQL row locking under concurrency.

#### `tests/Platform.Api.IntegrationTests/PlatformPosting/PlatformPostingIntegrationTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies job confirmation creates `job_platform_posts`, `mark-posted` updates `LINKEDIN` with external URL, and `/health` reports database & queue readiness.
3. **What it contains:** `PlatformPostingIntegrationTests` with 1 `[Fact]` (`Level=Integration`).
4. **How it works:** Executes confirm → `GET platform-posts` → `POST mark-posted` → `GET /health`.
5. **Connections:** Tests `AdminJobsController`, `AdminPlatformPostingController`, and `HealthController`.
6. **Important notes:** Also acts as a smoke test for `/health`.

#### `tests/Platform.Api.IntegrationTests/Public/PublicApplyEndpointTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP multipart upload test verifying `201` application creation, duplicate email `409`, and closed job `409`.
3. **What it contains:** `PublicApplyEndpointTests` with 1 `[Fact]` (`Level=Integration`).
4. **How it works:** Sends multipart form data with `x-tenant-slug` and synthetic PDF payloads to `POST /api/v1/public/jobs/{jobCode}/applications`.
5. **Connections:** Tests `PublicApplyController`.
6. **Important notes:** Confirms real ASP.NET Core multipart binding and 15 MB request limits.

#### `tests/Platform.Api.IntegrationTests/Public/PublicJobsEndpointsTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP test verifying public job list caching (`Cache-Control: public, max-age=60`), `CLOSED` vs `DRAFT` visibility, and dynamic per-tenant CORS preflight headers.
3. **What it contains:** `PublicJobsEndpointsTests` with 3 `[Fact]` methods (`Level=Integration`).
4. **How it works:** Sends `GET` and `OPTIONS` requests with `Origin` and `x-tenant-slug` headers, confirming configured origins receive `Access-Control-Allow-Origin` and unknown origins do not.
5. **Connections:** Tests `PublicJobsController` and `PublicTenantCorsPolicyProvider`.
6. **Important notes:** Guards CORS security between the Career Website and the backend.

#### `tests/Platform.Api.IntegrationTests/Setup/SetupEndpointsTests.cs`

1. **Domain:** Testing
2. **Purpose:** End-to-end HTTP test verifying company profile updates (`jobIdPadWidth = 5`), PNG logo upload/download, and CORS origin replacement behind auth + CSRF.
3. **What it contains:** `SetupEndpointsTests` with 1 `[Fact]` (`Level=Integration`).
4. **How it works:** Logs in, captures `platform.csrf`, sends `PUT /company`, `POST /logo`, `GET /logo` (`nosniff`), and `PUT /origins`.
5. **Connections:** Tests `AdminSettingsController`.
6. **Important notes:** Verifies file upload round-trip through `LocalFileStore`.

#### `tests/Platform.Api.IntegrationTests/Tenancy/TenancyIsolationTests.cs`

1. **Domain:** Testing
2. **Purpose:** Verifies multi-tenant database query filtering, unknown `x-tenant-slug` `404` handling, cross-tenant `404` isolation, and `/health` + `X-Correlation-Id`.
3. **What it contains:** `TenancyIsolationTests` with 4 `[Fact]` methods (`Level=Integration`).
4. **How it works:** Tests EF Core queries with different `CurrentTenantId` values and cross-tenant HTTP requests.
5. **Connections:** Tests `PlatformDbContext`, `TenantAndCsrfMiddleware`, and `HealthController`.
6. **Important notes:** Core regression guard against cross-company data leaks.

#### `tests/Platform.Api.IntegrationTests/Unit/AesGcmEncryptionTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying AES-256-GCM encryption/decryption round-trips and unique nonces per ciphertext.
3. **What it contains:** `AesGcmEncryptionTests` (`Should_EncryptAndDecryptRoundTripWithUniqueNonces_When_UsingAesGcm`, `Level=Unit`).
4. **How it works:** Encrypts the same secret twice and confirms ciphertexts differ (`v1:` prefix) while decrypting to the original plaintext.
5. **Connections:** Tests `AesGcmEncryptionService`.
6. **Important notes:** Fast `Level=Unit` check (note: `OutboxEmailProcessorTests.cs` also covers invalid/tampered ciphertext checks).

#### `tests/Platform.Api.IntegrationTests/Unit/ApplyRateLimiterTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit tests confirming `ApplyRateLimiter` permits 20 requests per 15 minutes per IP and blocks the 21st.
3. **What it contains:** `ApplyRateLimiterTests` (`Level=Unit`) using `FakeClock`.
4. **How it works:** Consumes 20 tokens on one IP, verifies 21st returns `false`, advances `FakeClock` past 15 minutes, and verifies recovery.
5. **Connections:** Tests `ApplyRateLimiter` and `FakeClock`.
6. **Important notes:** Validates sliding-window rate-limiter expiry without real waits.

#### `tests/Platform.Api.IntegrationTests/Unit/GoogleClientsTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying Google OAuth URL construction, token exchange, token refresh, and Calendar Meet event creation using a stubbed HTTP handler.
3. **What it contains:** `GoogleClientsTests` + inner `StubHttpHandler` (`Level=Unit`).
4. **How it works:** Intercepts outbound `HttpClient` calls to `oauth2.googleapis.com` and `googleapis.com/calendar/v3` and checks headers, query parameters, and parsed `MeetLink`.
5. **Connections:** Tests `GoogleOAuthClient` and `GoogleCalendarService`.
6. **Important notes:** Prevents regressions in Google REST payload parsing without needing live Google credentials.

#### `tests/Platform.Api.IntegrationTests/Unit/HtmlSanitizerServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit test confirming `<script>`, inline event handlers (`onload`/`onclick`), and `javascript:` URLs are stripped while safe formatting HTML stays intact.
3. **What it contains:** `HtmlSanitizerServiceTests` (`Level=Unit`).
4. **How it works:** Sanitizes hostile HTML inputs and validates both `Sanitize` and `ToPlainText`.
5. **Connections:** Tests `HtmlSanitizerService`.
6. **Important notes:** Guards public job descriptions and HR email previews against XSS.

#### `tests/Platform.Api.IntegrationTests/Unit/LinkedInClientsTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying `SvgImageRenderer` produces real PNG bytes (`89 50 4E 47`) and `LinkedInOAuthClient` + `LinkedInPostClient` execute LinkedIn's 3-step media post API and caption escaping correctly.
3. **What it contains:** `LinkedInClientsTests` + inner `StubHandler` with 2 `[Fact]` methods (`Level=Unit`).
4. **How it works:** Renders a sample SVG to PNG and inspects SkiaSharp PNG magic bytes, then stubs LinkedIn OAuth/userinfo/images/posts HTTP requests and confirms `EscapeLittleText` keeps captions with `(JOB0003)` intact while escaping reserved characters cleanly.
5. **Connections:** Tests `SvgImageRenderer`, `LinkedInOAuthClient`, and `LinkedInPostClient`.
6. **Important notes:** Added specifically to verify both Skia PNG rendering and LinkedIn's LittleText escaping fix.

#### `tests/Platform.Api.IntegrationTests/Unit/LocalFileStoreTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying `LocalFileStore` writes under `{root}/tenant-{id}/{purpose}/`, computes matching SHA-256 hashes, reads streams back, and deletes cleanly.
3. **What it contains:** `LocalFileStoreTests` (`IDisposable`, cleans up temp directory, `Level=Unit`).
4. **How it works:** Saves a synthetic payload into an isolated temp folder, reads back bytes, verifies SHA-256 hex digest, and deletes.
5. **Connections:** Tests `LocalFileStore`.
6. **Important notes:** Uses temporary folders cleaned up in `Dispose()`.

#### `tests/Platform.Api.IntegrationTests/Unit/LoginThrottleServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying `LoginThrottleService` blocks after 5 failed attempts for 15 minutes using `FakeClock`.
3. **What it contains:** `LoginThrottleServiceTests` (`Level=Unit`).
4. **How it works:** Records 5 failures, asserts `IsBlocked == true`, advances `FakeClock` past 15 minutes, and confirms unblocking.
5. **Connections:** Tests `LoginThrottleService` and `FakeClock`.
6. **Important notes:** Validates time-window expiration deterministically.

#### `tests/Platform.Api.IntegrationTests/Unit/OutboxEmailProcessorTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying exponential retry backoff timing (`10s`, `20s`, `40s`) on `OutboxEmailProcessor` and tampered-key/ciphertext rejection in `AesGcmEncryptionService`.
3. **What it contains:** `OutboxEmailProcessorTests` with 2 `[Fact]` methods (`Level=Unit`).
4. **How it works:** Calls `OutboxEmailProcessor.ComputeNextAttemptAt` across attempt counts and passes invalid keys / modified ciphertexts to `AesGcmEncryptionService`.
5. **Connections:** Tests `OutboxEmailProcessor` and `AesGcmEncryptionService`.
6. **Important notes:** Fast `Level=Unit` check verifying both email backoff and AES-GCM tamper resistance.

#### `tests/Platform.Api.IntegrationTests/Unit/PasswordHashServiceTests.cs`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying PBKDF2 password hashing creates unique salts for identical inputs and verifies matching vs mismatched passwords.
3. **What it contains:** `PasswordHashServiceTests` (`Level=Unit`).
4. **How it works:** Hashes the same password twice, checks hashes differ, asserts `VerifyPassword` returns `true` for the correct password and `false` otherwise.
5. **Connections:** Tests `PasswordHashService`.
6. **Important notes:** Ensures PBKDF2 configuration works identically on Windows and Linux.

#### `tests/Platform.Api.IntegrationTests/Unit/TenantQueryFilterReflectionTests.cs`

1. **Domain:** Testing
2. **Purpose:** Structural reflection test guaranteeing that **every** entity implementing `ITenantOwned` in `PlatformDbContext` has an active EF Core global query filter.
3. **What it contains:** `TenantQueryFilterReflectionTests` (`Level=Unit`).
4. **How it works:** Inspects EF Core's compiled `IModel` metadata via reflection without connecting to MySQL and asserts every `ITenantOwned` entity has `GetQueryFilter() != null`.
5. **Connections:** Tests `PlatformDbContext.OnModelCreating` and `ITenantOwned`.
6. **Important notes:** Prevents developers from ever adding a new table and forgetting multi-tenant isolation!

### `web/hr-portal` (Angular 21 HR Admin Dashboard — 89 files)

The HR Portal is the **internal recruitment command center** used by HR recruiters and hiring managers at `http://localhost:4300`. Built as an Angular 21 standalone-component Single Page Application (SPA — a web app that loads once and swaps views dynamically without full page reloads) styled with Tailwind CSS v4, it talks to the `.NET 10` backend via HTTP cookies and double-submit CSRF tokens.

#### `web/hr-portal/.editorconfig`

1. **Domain:** Config
2. **Purpose:** Enforces consistent indentation, line endings, and quote styles across developer editors inside the Angular app.
3. **What it contains:** `root = true`, UTF-8 charset, 2-space indentation, LF newline settings, single-quote preference for `*.ts`, and relaxed line rules for `*.md`.
4. **How it works:** IDEs (VS Code, Rider, WebStorm) read `.editorconfig` automatically before saving files.
5. **Connections:** Applies to all source files inside `web/hr-portal/`.
6. **Important notes:** Prevents noisy whitespace diffs in pull requests.

#### `web/hr-portal/.gitignore`

1. **Domain:** Config
2. **Purpose:** Keeps compiled bundles, caches, coverage output, and local dependency installs out of Git version control.
3. **What it contains:** Ignore patterns for `/dist`, `/tmp`, `/out-tsc`, `/node_modules`, `/.angular/cache`, `/coverage`, and selective `.vscode/*` exclusions.
4. **How it works:** Git skips matching files during `git status` and `git commit`.
5. **Connections:** Complements the root `.gitignore`.
6. **Important notes:** Shared VS Code team settings (`settings.json`, `tasks.json`, `launch.json`, `extensions.json`, `mcp.json`) remain tracked.

#### `web/hr-portal/.postcssrc.json`

1. **Domain:** Config
2. **Purpose:** Enables Tailwind CSS v4 processing during Angular stylesheet compilation.
3. **What it contains:** JSON plugin map activating `"@tailwindcss/postcss": {}`.
4. **How it works:** Angular's `@angular/build:application` builder invokes PostCSS, which runs Tailwind v4 to scan templates and emit utility CSS rules.
5. **Connections:** Used when compiling `web/hr-portal/src/styles.css`.
6. **Important notes:** Tailwind v4 uses PostCSS directly rather than an old `tailwind.config.js` file.

#### `web/hr-portal/.prettierrc`

1. **Domain:** Config
2. **Purpose:** Standardizes code formatting across TypeScript and Angular HTML templates.
3. **What it contains:** `printWidth: 100`, `singleQuote: true`, and an override formatting `*.html` files using `"parser": "angular"`.
4. **How it works:** Used by Prettier CLI or IDE format-on-save extensions.
5. **Connections:** Formats `.ts` and `.html` files across `web/hr-portal/`.
6. **Important notes:** Ensures Angular `@if`/`@for` template control-flow syntax formats cleanly.

#### `web/hr-portal/.vscode/extensions.json`

1. **Domain:** Config
2. **Purpose:** Recommends helpful VS Code extensions for Angular template IntelliSense.
3. **What it contains:** Extension recommendation `"angular.ng-template"`.
4. **How it works:** Prompts developers opening `web/hr-portal/` in VS Code to install the official Angular Language Service.
5. **Connections:** VS Code workspace config.
6. **Important notes:** Optional for builds; improves IDE autocomplete.

#### `web/hr-portal/.vscode/launch.json`

1. **Domain:** Config
2. **Purpose:** Configures Chrome browser debugging sessions inside VS Code for dev serving and tests.
3. **What it contains:** Two launch targets: `"ng serve"` (`preLaunchTask: npm: start`, URL `http://localhost:4200/`) and `"ng test"` (`http://localhost:9876/debug.html`).
4. **How it works:** Launches a debuggable Chrome instance attached to VS Code breakpoints.
5. **Connections:** Links to `.vscode/tasks.json`.
6. **Important notes:** `package.json`'s `npm start` actually runs on port `4300`, so update `launch.json` to `4300` if using VS Code F5 debugging.

#### `web/hr-portal/.vscode/mcp.json`

1. **Domain:** Config
2. **Purpose:** Registers the official Angular CLI Model Context Protocol (MCP) server for AI-assisted workspace tools.
3. **What it contains:** `"angular-cli"` server command `npx -y @angular/cli mcp`.
4. **How it works:** Exposes Angular CLI documentation/workspace helpers to MCP-capable editors.
5. **Connections:** Used by IDE AI tooling only; unused at runtime.
6. **Important notes:** Safe to ignore in CI/CD or production deployments.

#### `web/hr-portal/.vscode/tasks.json`

1. **Domain:** Config
2. **Purpose:** Defines background VS Code tasks for starting the dev server and running tests.
3. **What it contains:** `npm` tasks `start` (`isBackground: true`) and `test` using the `$tsc` problem matcher.
4. **How it works:** Allows `launch.json` or VS Code Terminal → Run Task to start `ng serve`.
5. **Connections:** Reads scripts from `web/hr-portal/package.json`.
6. **Important notes:** Terminal `npm start` works identically outside VS Code.

#### `web/hr-portal/angular.json`

1. **Domain:** Config
2. **Purpose:** Master Angular CLI configuration defining how the HR Portal is built, served, and unit-tested.
3. **What it contains:** Workspace config for project `"hr-portal"` (`prefix: "app"`, `sourceRoot: "src"`), configuring `@angular/build:application` (`main.ts`, `tsconfig.app.json`, `public/**/*`, `styles.css`, 500 KB/1 MB production bundle budgets, `outputHashing: "all"`), `@angular/build:dev-server`, and `@angular/build:unit-test` (`setupFiles: ["src/test-setup.ts"]`).
4. **How it works:** Controls dev bundling, production optimization, asset copying, and Vitest test execution.
5. **Connections:** References `src/main.ts`, `src/styles.css`, `src/test-setup.ts`, `tsconfig.app.json`, and `public/`.
6. **Important notes:** Neither `production` nor `development` currently specifies `fileReplacements` between `environment.ts` and `environment.development.ts` (both default to `http://localhost:3100`).

#### `web/hr-portal/package.json`

1. **Domain:** Config
2. **Purpose:** Declares all npm scripts, runtime Angular/RxJS libraries, and build/test devDependencies for the HR Portal.
3. **What it contains:** `"hr-portal"` `1.0.0` (`npm@10.9.3`), scripts (`start: ng serve --port 4300`, `build: ng build`, `test: ng test --watch=false`), runtime packages (`@angular/* ^21.2.0`, `rxjs ~7.8.0`, `tslib ^2.3.0`), and dev tools (`@angular/build` & `@angular/cli ^21.2.31`, `tailwindcss` & `@tailwindcss/postcss ^4.1.0`, `typescript ~5.9.2`, `vitest ^4.0.8`, `@testing-library/angular ^19.6.0`, `@testing-library/dom ^10.4.0`, `jsdom ^28.0.0`, `prettier ^3.8.1`).
4. **How it works:** Defines dependencies installed by `npm install` and commands run locally or in CI.
5. **Connections:** Locked by `package-lock.json`.
6. **Important notes:** Default dev server port is explicitly `4300` (`Cors:PortalOrigin` on the backend expects `http://localhost:4300`).

#### `web/hr-portal/package-lock.json`

1. **Domain:** Config
2. **Purpose:** Exact npm dependency lockfile ensuring every developer and CI build installs identical package versions.
3. **What it contains:** Resolved dependency tree and integrity checksums for Angular 21.2.x, Tailwind CSS 4.1.x, RxJS 7.8.x, and Vitest 4.0.8.
4. **How it works:** Used automatically by `npm ci` and `npm install`.
5. **Connections:** Generated from `web/hr-portal/package.json`.
6. **Important notes:** Auto-generated; never hand-edit.

#### `web/hr-portal/public/favicon.ico`

1. **Domain:** Assets
2. **Purpose:** Browser tab icon shown when HR staff open the HR Portal.
3. **What it contains:** Binary `.ico` icon file.
4. **How it works:** Copied to the root output folder via `angular.json`'s `public/**/*` asset rule and referenced by `src/index.html`.
5. **Connections:** Linked in `web/hr-portal/src/index.html`.
6. **Important notes:** Static binary asset.

#### `web/hr-portal/README.md`

1. **Domain:** Documentation
2. **Purpose:** Default Angular CLI starter README explaining standard `ng serve`, `ng build`, and `ng test` commands.
3. **What it contains:** Quick CLI instructions generated by `@angular/cli` `21.2.31`.
4. **How it works:** Developer reference inside `web/hr-portal/`.
5. **Connections:** Supplements `docs/runbook.md`.
6. **Important notes:** Use `npm start` (port 4300) rather than bare `ng serve` (port 4200) so cookies/CORS match backend defaults.

#### `web/hr-portal/tsconfig.json`

1. **Domain:** Config
2. **Purpose:** Base TypeScript and Angular compiler strictness rules for the HR Portal.
3. **What it contains:** `strict: true`, `noImplicitOverride: true`, `noPropertyAccessFromIndexSignature: true`, `noImplicitReturns: true`, `noFallthroughCasesInSwitch: true`, `target: "ES2022"`, `module: "preserve"`, Angular `strictTemplates: true`, `strictInjectionParameters: true`, and references to `tsconfig.app.json` and `tsconfig.spec.json`.
4. **How it works:** Catches type bugs, missing overrides, and broken HTML template bindings at build time.
5. **Connections:** Extended by `tsconfig.app.json` and `tsconfig.spec.json`.
6. **Important notes:** Strict template checking guarantees component refactoring never silently breaks HTML templates.

#### `web/hr-portal/tsconfig.app.json`

1. **Domain:** Config
2. **Purpose:** TypeScript compiler options specifically for production application source files.
3. **What it contains:** Extends `tsconfig.json`, sets `outDir: "./out-tsc/app"`, includes `src/**/*.ts`, and excludes `src/**/*.spec.ts`.
4. **How it works:** Ensures test files and Vitest globals are never bundled into the production app.
5. **Connections:** Referenced by `angular.json` `build` target.
6. **Important notes:** Add browser-only type roots here if ever needed.

#### `web/hr-portal/tsconfig.spec.json`

1. **Domain:** Testing / Config
2. **Purpose:** TypeScript configuration for Vitest frontend unit tests.
3. **What it contains:** Extends `tsconfig.json`, adds `"types": ["vitest/globals"]`, and includes `src/**/*.d.ts`, `src/**/*.spec.ts`, and `src/test-setup.ts`.
4. **How it works:** Exposes `describe`, `it`, `expect`, and `vi` types inside `.spec.ts` files.
5. **Connections:** Referenced by `angular.json` `test` target.
6. **Important notes:** Separated from `tsconfig.app.json` so test types don't pollute runtime builds.

#### `web/hr-portal/src/index.html`

1. **Domain:** Frontend
2. **Purpose:** Single root HTML page delivered by the dev server or production static host before Angular mounts.
3. **What it contains:** Document title `<title>HrPortal</title>`, `<base href="/">`, favicon tag, and `<app-root></app-root>`.
4. **How it works:** Browser parses this shell, loads compiled JS/CSS bundles, and hands control to `<app-root>`.
5. **Connections:** Entry HTML configured in `angular.json`; mounts `App` from `src/app/app.ts`.
6. **Important notes:** Static hosts serving production builds must fall back all routes to `index.html`.

#### `web/hr-portal/src/main.ts`

1. **Domain:** Frontend
2. **Purpose:** Application startup entry point in the browser.
3. **What it contains:** Calls `bootstrapApplication(App, appConfig).catch((err) => console.error(err))`.
4. **How it works:** Mounts the standalone root component `App` with router and HTTP providers from `appConfig`.
5. **Connections:** Imports `App` (`./app/app`) and `appConfig` (`./app/app.config`).
6. **Important notes:** Uses modern standalone Angular bootstrapping (no `NgModule` boilerplate).

#### `web/hr-portal/src/styles.css`

1. **Domain:** Frontend / Assets
2. **Purpose:** Global Tailwind v4 import, corporate color palette tokens, accessibility focus rings, and reusable UI utility classes.
3. **What it contains:** `@import "tailwindcss";`, CSS custom properties (`--brand: #F26522`, `--navy: #12238F`, `--link: #1D6FE8`, `--success: #1E8E3E`, `--warning: #FFC107`, `--danger: #C0392B`, `--ink: #1F2937`, `--page: #F5F6F8`), `Inter` typography rules, `:focus-visible` orange outline, `.btn*`, `.badge-*`, `.form-input`, and `.panel`.
4. **How it works:** Compiled once into the global stylesheet so every standalone component shares consistent buttons, badges, inputs, and contrast.
5. **Connections:** Loaded globally via `angular.json`.
6. **Important notes:** All brand/status colors adhere to accessible light-theme contrast.

#### `web/hr-portal/src/test-setup.ts`

1. **Domain:** Testing / Config
2. **Purpose:** Global Vitest initialization executed before every Angular component/service spec file.
3. **What it contains:** Calls `vi.setConfig({ testTimeout: 20000 })`.
4. **How it works:** Gives DOM/TestBed rendering sufficient timeout headroom on slower machines.
5. **Connections:** Referenced by `angular.json` and `tsconfig.spec.json`.
6. **Important notes:** Add any global browser API polyfills (e.g., `matchMedia` mocks) here if needed later.

#### `web/hr-portal/src/environments/environment.ts`

1. **Domain:** Config
2. **Purpose:** Default environment configuration holding the Platform API URL and HR Portal version string.
3. **What it contains:** `export const environment = { apiBaseUrl: 'http://localhost:3100', version: '1.0.0' }`.
4. **How it works:** Imported by API interceptor, shell footer, and services building direct file-download URLs.
5. **Connections:** Used by `api.interceptor.ts`, `shell.component.ts`, `posted-jobs-api.service.ts`, `evaluation-onboarding-api.service.ts`, and `setup-api.service.ts`.
6. **Important notes:** Update `apiBaseUrl` (or configure `fileReplacements` in `angular.json`) if deploying the HR Portal to a non-localhost domain.

#### `web/hr-portal/src/environments/environment.development.ts`

1. **Domain:** Config
2. **Purpose:** Development environment constants mirroring `environment.ts`.
3. **What it contains:** `export const environment = { apiBaseUrl: 'http://localhost:3100', version: '1.0.0' }`.
4. **How it works:** Intended as the development-mode override target when `fileReplacements` are enabled in `angular.json`.
5. **Connections:** Parallel file to `environment.ts`.
6. **Important notes:** Currently identical to `environment.ts`.

#### `web/hr-portal/src/app/app.config.ts`

1. **Domain:** Frontend / Config
2. **Purpose:** Supplies root Angular dependency injection providers for error listening, HTTP communication, and routing.
3. **What it contains:** `appConfig: ApplicationConfig` providing `provideBrowserGlobalErrorListeners()`, `provideHttpClient(withInterceptors([apiInterceptor]))`, and `provideRouter(routes)`.
4. **How it works:** Every `HttpClient` call automatically passes through `apiInterceptor` (which prepends the API base URL, attaches cookies, and adds the `x-csrf-token` header).
5. **Connections:** Passed to `bootstrapApplication` in `main.ts`; uses `apiInterceptor` and `routes`.
6. **Important notes:** Uses functional interceptors (`withInterceptors`), avoiding legacy `HTTP_INTERCEPTORS` multi-providers.

#### `web/hr-portal/src/app/app.ts`

1. **Domain:** Frontend
2. **Purpose:** Root Angular standalone component hosting the top-level router outlet.
3. **What it contains:** `App` (`selector: 'app-root'`, imports `RouterOutlet`, inline template `<router-outlet />`).
4. **How it works:** Switches between `/login` (`LoginComponent`) and `/` (`ShellComponent` wrapping all HR pages).
5. **Connections:** Mounted by `main.ts`; uses routes in `app.routes.ts`.
6. **Important notes:** Uses an inline template, so `app.html` and `app.css` are left unused.

#### `web/hr-portal/src/app/app.html`

1. **Domain:** Frontend
2. **Purpose:** Default Angular CLI starter HTML template left over from initial project scaffolding.
3. **What it contains:** Standard Angular welcome page markup (`344` lines).
4. **How it works:** Not rendered at runtime because `app.ts` uses `template: '<router-outlet />'`.
5. **Connections:** Adjacent to `src/app/app.ts`.
6. **Important notes:** Safe to delete cleanly in future cleanup; retained in repo currently.

#### `web/hr-portal/src/app/app.css`

1. **Domain:** Frontend
2. **Purpose:** Default empty stylesheet companion generated alongside `app.ts`.
3. **What it contains:** Empty file (`0` style rules).
4. **How it works:** Not loaded because `app.ts` does not reference `styleUrl`.
5. **Connections:** Adjacent to `src/app/app.ts`.
6. **Important notes:** Global styling lives in `web/hr-portal/src/styles.css`.

#### `web/hr-portal/src/app/app.routes.ts`

1. **Domain:** Frontend
2. **Purpose:** Defines every URL route inside the HR Portal and assigns authentication guards to protect admin screens.
3. **What it contains:** `export const routes: Routes` mapping `/login` (`guestGuard`), `/` (`ShellComponent`, `authGuard`) with 22 child routes (`/jobs`, `/jobs/new`, `/jobs/:id/edit`, `/jobs/:id/preview`, `/jobs/:id/platforms`, `/posted-jobs`, `/posted-jobs/:id/applications`, `/posted-jobs/:id/shortlisted`, `/posted-jobs/:id/shortlisted/email`, `/posted-jobs/:id/shortlisted/interview`, `/applications/:id`, `/interviews`, `/evaluation`, `/evaluation/:jobId`, `/evaluation/:jobId/offer/:applicationId`, `/hr-verification`, `/hr-verification/:id`, `/templates`, `/templates/linkedin`, `/templates/:type`, `/setup`), and wildcard redirect `**` → `'jobs'`.
4. **How it works:** Angular Router resolves the active screen and executes `authGuard` / `guestGuard` before rendering components.
5. **Connections:** Used by `app.config.ts`; imports all route feature components and guards.
6. **Important notes:** Note `/templates/linkedin` is declared **before** `/templates/:type` so Angular matches `linkedin` explicitly instead of treating it as an email template type!

#### `web/hr-portal/src/app/app.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Smoke test confirming the root `App` component compiles and instantiates cleanly under TestBed.
3. **What it contains:** Vitest test configuring `TestBed` with `provideRouter([])` and creating `App`.
4. **How it works:** Verifies dependency injection and standalone component setup.
5. **Connections:** Tests `web/hr-portal/src/app/app.ts`.
6. **Important notes:** Runs as part of `npm test`.

#### `web/hr-portal/src/app/core/auth/auth.models.ts`

1. **Domain:** Frontend / Authentication
2. **Purpose:** TypeScript interfaces matching the backend authentication request and response payloads.
3. **What it contains:** `CurrentUser` (`userId`, `email`, `fullName`, `tenantId`, `tenantSlug`, `companyName`), `LoginPayload`, and `ChangePasswordPayload`.
4. **How it works:** Gives strict compile-time typing to login forms, header display, and auth service calls.
5. **Connections:** Used by `AuthService`, `LoginComponent`, `ShellComponent`, and `SetupComponent`.
6. **Important notes:** Keeps frontend field names synchronized with `AuthDtos.cs`.

#### `web/hr-portal/src/app/core/auth/auth.service.ts`

1. **Domain:** Frontend / Authentication
2. **Purpose:** Manages HR Portal login session state using Angular Signals (reactive state containers that notify templates automatically when updated).
3. **What it contains:** `AuthService` (`providedIn: 'root'`) with signals `user`, `initialized`, `isAuthenticated`, plus `ensureLoaded()`, `login()`, `logout()`, `changePassword()`, and `clearSessionAndRedirect()`.
4. **How it works:** Calls `GET /api/v1/auth/me` once (`ensureLoaded()`) to restore an existing cookie session on browser refresh, posts credentials to `/api/v1/auth/login`, clears state and navigates to `/login` on logout or expired `401` responses.
5. **Connections:** Used by `auth.guard.ts`, `api.interceptor.ts`, `login.component.ts`, `shell.component.ts`, and `setup.component.ts`.
6. **Important notes:** Uses `firstValueFrom` cleanly inside `ensureLoaded()` so guards can await initial session hydration.

#### `web/hr-portal/src/app/core/guards/auth.guard.ts`

1. **Domain:** Frontend / Authentication
2. **Purpose:** Route guards deciding whether a user can open protected HR screens or should be bounced to `/login` (or vice versa).
3. **What it contains:** `authGuard: CanActivateFn` and `guestGuard: CanActivateFn`.
4. **How it works:** Awaits `auth.ensureLoaded()`; `authGuard` redirects unauthenticated visitors to `/login`, while `guestGuard` redirects already-logged-in HR users away from `/login` straight into `/jobs`.
5. **Connections:** Attached to routes in `app.routes.ts`; uses `AuthService`.
6. **Important notes:** Prevents unauthenticated page flashes before session status resolves.

#### `web/hr-portal/src/app/core/interceptors/api.interceptor.ts`

1. **Domain:** Frontend / Authentication / API
2. **Purpose:** Central HTTP middleware running in the browser on every Angular `HttpClient` request to inject base URLs, cookies, CSRF headers, and global `401` handling.
3. **What it contains:** Helper `readCookie(name)` and `apiInterceptor: HttpInterceptorFn`.
4. **How it works:** Prepends `environment.apiBaseUrl` (`http://localhost:3100`) to `/api/...` URLs; sets `withCredentials: true` so the browser sends `platform.session`; copies `platform.csrf` cookie into the `x-csrf-token` header on `POST`, `PUT`, `PATCH`, and `DELETE`; and clears session + redirects to `/login` if an admin API unexpectedly returns `401`.
5. **Connections:** Registered in `app.config.ts`; calls `AuthService.clearSessionAndRedirect()`.
6. **Important notes:** Skips redirecting on `401` from `/api/v1/auth/login` and `/api/v1/auth/me` so invalid passwords show inline login errors rather than looping.

#### `web/hr-portal/src/app/core/interceptors/api.interceptor.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying that `apiInterceptor` attaches `withCredentials`, prepends `apiBaseUrl`, and reads `platform.csrf` into `x-csrf-token`.
3. **What it contains:** Vitest + `HttpTestingController` test setting `document.cookie` and firing a `POST` request.
4. **How it works:** Asserts the intercepted outgoing request URL, credentials flag, and CSRF header match backend expectations.
5. **Connections:** Tests `api.interceptor.ts`.
6. **Important notes:** Protects against CSRF regressions on Angular upgrades.

#### `web/hr-portal/src/app/core/models/api-error.model.ts`

1. **Domain:** Frontend / Utilities
2. **Purpose:** Normalizes backend `ApiErrorResponse` objects and browser network failures into a consistent UI error object.
3. **What it contains:** `ApiErrorDetail`, `ApiErrorResponse`, and `extractApiError(err)`.
4. **How it works:** Unwraps `HttpErrorResponse.error.error` when present, translates browser `status === 0` (API offline or CORS failure) into `NETWORK_ERROR`, or returns `UNKNOWN_ERROR` fallback.
5. **Connections:** Imported across almost every HR Portal component.
6. **Important notes:** Ensures components never crash reading undefined error properties.

#### `web/hr-portal/src/app/layout/shell/shell.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Main application chrome rendering the collapsible left navigation sidebar, top company/user bar, breadcrumb header, router outlet, footer version, and toast container.
3. **What it contains:** `ShellComponent` (`selector: 'app-shell'`) with signals `collapsed`, `expandedGroups` (`recruitment`, `templates`, `setup`), `currentUrl`, and `pageMeta` (`computed`).
4. **How it works:** Listens to Angular `Router.events` (`NavigationEnd`) to highlight active menus and compute section breadcrumbs; triggers `AuthService.logout()` when clicking Sign out.
5. **Connections:** Wraps all authenticated child routes in `app.routes.ts`; uses `AuthService`, `ToastContainerComponent`, and `environment.version`.
6. **Important notes:** Sidebar includes direct navigation to Recruitment (`/jobs`, `/posted-jobs`, `/interviews`, `/evaluation`, `/hr-verification`), Templates (`/templates`, `/templates/offer`, `/templates/linkedin`), and Setup (`/setup`).

#### `web/hr-portal/src/app/shared/data-table/data-table.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Enterprise-grade reusable table component providing search, per-column filters, drag-and-drop column reordering, row grouping, sorting, column hiding, CSV export, and pagination.
3. **What it contains:** `DataTableComponent<T>` (`selector: 'app-data-table'`, imports `@angular/cdk/drag-drop`), `DataTableColumn<T>`, `FilterOperator`, and `TableGroup<T>`.
4. **How it works:** Uses signals and `computed` pipelines to debounce global search (`300ms`), apply column operators (`contains`, `equals`, `startsWith`), sort numerically or alphabetically, group rows by dragged column header, paginate (`10/25/50/100`), render loading/error states, and export filtered rows to CSV (`exportCsv()`).
5. **Connections:** Used by `JobPostingListComponent`, `ApplicationsListComponent`, and `InterviewScheduleComponent`.
6. **Important notes:** Custom row buttons are projected via `@ContentChild('rowActions')`.

#### `web/hr-portal/src/app/shared/data-table/data-table.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests covering sorting, filtering operators, column visibility toggles, row grouping, pagination, and CSV generation inside `DataTableComponent`.
3. **What it contains:** Vitest + Testing Library test suite exercising `DataTableComponent` interactions and `buildCsv()`.
4. **How it works:** Renders sample rows, clicks column headers/filters/column chooser, and asserts visible rows and generated CSV strings.
5. **Connections:** Tests `data-table.component.ts`.
6. **Important notes:** Verifies client-side table logic independently of backend data.

#### `web/hr-portal/src/app/shared/dialog/confirm-dialog.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Accessible modal confirmation popup for destructive or irreversible actions (closing jobs, rejecting or deleting candidates).
3. **What it contains:** `ConfirmDialogComponent` (`selector: 'app-confirm-dialog'`, imports `A11yModule` `cdkTrapFocus`).
4. **How it works:** Traps keyboard focus while open, closes on `Escape` key, and emits `confirmed` or `cancelled` events to the parent page.
5. **Connections:** Used by `JobPostingListComponent`, `CandidateDetailsComponent`, and `EvaluationDetailComponent`.
6. **Important notes:** Supports a `destructive` styling mode for delete/reject confirmations.

#### `web/hr-portal/src/app/shared/job-card/job-card.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Reusable summary card showing a job's code, title, experience, vacancies, posting date, and quick navigation counters.
3. **What it contains:** `JobCardModel` interface and `JobCardComponent` (`selector: 'app-job-card'`, uses `IstDatePipe`).
4. **How it works:** Displays key job stats and provides links to `/posted-jobs/:id/shortlisted` and `/posted-jobs/:id/applications` plus a `viewJd` event.
5. **Connections:** Used by `PostedJobsComponent`.
6. **Important notes:** Formats posting dates in IST automatically via `istDate`.

#### `web/hr-portal/src/app/shared/pipes/ist-date.pipe.ts`

1. **Domain:** Frontend / Utilities
2. **Purpose:** Angular template pipes converting UTC timestamps and ISO dates cleanly into Indian Standard Time (`Asia/Kolkata`, `DD-MM-YYYY` and `hh:mm AM/PM IST`).
3. **What it contains:** `IstDatePipe` (`name: 'istDate'`) and `IstTimePipe` (`name: 'istTime'`).
4. **How it works:** Formats date-only `YYYY-MM-DD` strings directly without timezone shifting, and converts full UTC ISO timestamps via `Intl.DateTimeFormat` with `timeZone: 'Asia/Kolkata'`.
5. **Connections:** Used in `JobPostingListComponent`, `JobPreviewComponent`, `ApplicationsListComponent`, `CandidateDetailsComponent`, `ComposeEmailComponent`, `InterviewScheduleComponent`, `JobCardComponent`, and `SetupComponent`.
6. **Important notes:** Prevents off-by-one-day bugs caused when UTC midnight dates are rendered in local browser timezones.

#### `web/hr-portal/src/app/shared/pipes/ist-date.pipe.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying UTC-to-IST midnight day rollover and 12-hour IST formatting.
3. **What it contains:** Vitest assertions checking cases like `2026-12-04T20:00:00Z` → `05-12-2026`.
4. **How it works:** Invokes `transform()` directly on both pipes.
5. **Connections:** Tests `ist-date.pipe.ts`.
6. **Important notes:** Critical regression guard for IST display accuracy.

#### `web/hr-portal/src/app/shared/placeholder-palette/placeholder-palette.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Clickable palette of dynamic `{{token}}` chips allowing HR users to insert email or LinkedIn template placeholders without typos.
3. **What it contains:** `PlaceholderPaletteComponent` (`selector: 'app-placeholder-palette'`) with signal `placeholders = input.required<PlaceholderInfo[]>()` and `selectToken = output<string>()`.
4. **How it works:** Renders each placeholder badge with tooltip/example and emits `'{{' + p.token + '}}'` when clicked so the active input inserts it at the cursor.
5. **Connections:** Used by `ComposeEmailComponent`, `InterviewEmailComponent`, `OfferLetterComponent`, `EmailTemplatesComponent`, and `LinkedInTemplateComponent`.
6. **Important notes:** Eliminates manual typing mistakes that trigger `400 UNKNOWN_PLACEHOLDER`.

#### `web/hr-portal/src/app/shared/toast/toast.service.ts`

1. **Domain:** Frontend
2. **Purpose:** Global notification manager showing non-blocking success, info, and error alerts across the app.
3. **What it contains:** `ToastMessage` interface and `ToastService` (`providedIn: 'root'`) with `toasts` signal and `show`/`success`/`error`/`info`/`dismiss` methods.
4. **How it works:** Appends a toast with a unique ID and schedules auto-dismiss timers (`4s` for success/info, `6s` for error).
5. **Connections:** Injected across components and rendered by `ToastContainerComponent`.
6. **Important notes:** Uses signals so updates immediately reflect in the UI without Zone change-detection hacks.

#### `web/hr-portal/src/app/shared/toast/toast-container.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Fixed bottom-right overlay rendering active toast notifications cleanly with keyboard-dismiss buttons and screen-reader `aria-live="polite"` support.
3. **What it contains:** `ToastContainerComponent` (`selector: 'app-toast-container'`).
4. **How it works:** Subscribes declaratively to `toastService.toasts()` and renders color-coded alert cards.
5. **Connections:** Embedded in `ShellComponent`; reads `ToastService`.
6. **Important notes:** Dismissible anytime with the × button.

#### `web/hr-portal/src/app/features/applications/applications-list.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Displays all candidate applications received for a job, with channel filter chips (`All`, `Career Website`, `LinkedIn`, `Naukri.com`) and links to individual candidate profiles.
3. **What it contains:** `ApplicationsListComponent` (`selector: 'app-applications-list'`) using `DataTableComponent` and `IstDatePipe`.
4. **How it works:** Reads `:id` from route, reacts to `activeSource` chip clicks by calling `PostedJobsApiService.listJobApplications(jobId, source)`, and links rows to `/applications/:id`.
5. **Connections:** Uses `PostedJobsApiService`, `DataTableComponent`, and `IstDatePipe`.
6. **Important notes:** Lets HR measure exactly how many candidates arrived via `src=linkedin` vs the career page.

#### `web/hr-portal/src/app/features/applications/applications-list.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying initial application loading and `?source=LinkedIn` query filtering on chip click.
3. **What it contains:** Vitest + `HttpTestingController` component spec.
4. **How it works:** Stubs initial applications payload, clicks the `LinkedIn` filter pill, and asserts a second `GET` request with `?source=LinkedIn`.
5. **Connections:** Tests `applications-list.component.ts`.
6. **Important notes:** Verifies source attribution filtering end to end on the frontend.

#### `web/hr-portal/src/app/features/applications/candidate-details.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Detailed candidate profile showing skills, experience, resume & cover-letter download buttons, UTM source tracking metadata, consent proof, full status audit history, and Shortlist / Reject / Delete controls.
3. **What it contains:** `CandidateDetailsComponent` (`selector: 'app-candidate-details'`) using `ConfirmDialogComponent`.
4. **How it works:** Calls `PostedJobsApiService.getCandidateDetails(id)`, opens inline resume/cover-letter PDFs directly from API URLs, executes `shortlist`, `reject` (with note dialog), or hard `delete` (navigating back to applications list).
5. **Connections:** Uses `PostedJobsApiService`, `ToastService`, `ConfirmDialogComponent`, and `IstDatePipe`.
6. **Important notes:** Action buttons disable automatically once the candidate leaves valid transition states (`Applied`, etc.).

#### `web/hr-portal/src/app/features/applications/candidate-details.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying candidate details rendering and triggering `POST /api/v1/admin/applications/9/shortlist`.
3. **What it contains:** Vitest component spec mocking `PostedJobsApiService` HTTP endpoints.
4. **How it works:** Renders candidate detail, clicks Shortlist, and verifies the HTTP `POST` call and toast feedback.
5. **Connections:** Tests `candidate-details.component.ts`.
6. **Important notes:** Confirms action state updates immediately in signals.

#### `web/hr-portal/src/app/features/auth/login.component.ts`

1. **Domain:** Frontend / Authentication
2. **Purpose:** HR Portal sign-in form authenticating company HR users via email and password.
3. **What it contains:** `LoginComponent` (`selector: 'app-login'`) with reactive `form` (`email`, `password`) and `submitting` / `errorMessage` signals.
4. **How it works:** Validates required email/password, posts to `AuthService.login()`, navigates to `/jobs` on success, or displays clear `INVALID_CREDENTIALS`, `RATE_LIMITED`, or `NETWORK_ERROR` alerts.
5. **Connections:** Rendered at `/login` (`guestGuard`); uses `AuthService` and `extractApiError`.
6. **Important notes:** Uses cookie authentication—no tokens stored in `localStorage`.

#### `web/hr-portal/src/app/features/auth/login.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying empty-field validation and `POST /api/v1/auth/login` navigation to `/jobs`.
3. **What it contains:** Vitest + Testing Library component spec.
4. **How it works:** Submits blank form to check validation alert, then enters valid credentials and verifies router navigation.
5. **Connections:** Tests `login.component.ts`.
6. **Important notes:** Guards core login UX.

#### `web/hr-portal/src/app/features/emails/email-api.service.ts`

1. **Domain:** Frontend / Integration / API
2. **Purpose:** Angular API client covering all 12 SMTP setup, checklist, email template, shortlist compose, outbox log, and retry endpoints.
3. **What it contains:** Interfaces (`SmtpSecurityMode`, `EmailTemplateType`, `EmailOutboxStatus`, `EmailConnection`, `SetupChecklist`, `PlaceholderInfo`, `EmailTemplate`, `PreviewEmailResult`, `EmailLogItem`, etc.) and `EmailApiService` (`providedIn: 'root'`).
4. **How it works:** Wraps `HttpClient` calls to `/api/v1/admin/settings/email*`, `/templates*`, `/placeholders`, `/jobs/:id/emails/shortlist*`, and `/emails*`.
5. **Connections:** Used by `SetupComponent`, `EmailTemplatesComponent`, `ComposeEmailComponent`, `InterviewEmailComponent`, and `OfferLetterComponent`.
6. **Important notes:** Centralizes all email API contracts on the frontend.

#### `web/hr-portal/src/app/features/emails/compose-email.component.ts`

1. **Domain:** Frontend / Integration
2. **Purpose:** Lets HR compose and preview personalized bulk emails for selected shortlisted candidates and monitor/retry the Email Log.
3. **What it contains:** `ComposeEmailComponent` (`selector: 'app-compose-email'`) with sandboxed `<iframe [srcdoc]>` preview, placeholder insertion, and email outbox table.
4. **How it works:** Reads `?ids` query params, loads `Shortlist` template defaults, inserts clicked placeholders at cursor, calls `previewShortlistEmail`, sends via `sendShortlistEmails`, catches `409 EMAIL_NOT_CONFIGURED` to show a direct `/setup?tab=email` link, and lets HR retry `Failed` emails.
5. **Connections:** Uses `EmailApiService`, `PostedJobsApiService`, `PlaceholderPaletteComponent`, `ToastService`, and `DomSanitizer`.
6. **Important notes:** Uses `DomSanitizer.bypassSecurityTrustHtml` safely inside a sandboxed `<iframe [srcdoc]>` whose HTML was already sanitized on the backend.

#### `web/hr-portal/src/app/features/emails/compose-email.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying `409 EMAIL_NOT_CONFIGURED` warning banner and `POST /api/v1/admin/emails/77/retry`.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Simulates unconfigured SMTP error response and failed outbox retry call.
5. **Connections:** Tests `compose-email.component.ts`.
6. **Important notes:** Ensures HR gets an actionable link instead of a generic error.

#### `web/hr-portal/src/app/features/evaluation/evaluation-onboarding-api.service.ts`

1. **Domain:** Frontend / API
2. **Purpose:** Angular API client for candidate evaluation scoring, offer previews/hiring, and pre-joining onboarding document verification.
3. **What it contains:** Types (`EvaluationJobCard`, `EvaluationCandidate`, `EvaluationJobDetail`, `HirePayload`, `HireResult`, `OnboardingCaseListItem`, `OnboardingDocument`, `OnboardingCaseDetail`, etc.) and `EvaluationAndOnboardingApiService` (`providedIn: 'root'`).
4. **How it works:** Calls `/api/v1/admin/evaluation/*`, `/applications/:id/hire*`, and `/onboarding*` endpoints including multipart file upload (`FormData`) and file download URL generation.
5. **Connections:** Used by `EvaluationJobsComponent`, `EvaluationDetailComponent`, `OfferLetterComponent`, `HrVerificationListComponent`, and `HrVerificationDetailComponent`.
6. **Important notes:** Download links point straight to `${environment.apiBaseUrl}/api/v1/admin/onboarding/${caseId}/files/${fileId}` using browser session cookies.

#### `web/hr-portal/src/app/features/evaluation/evaluation-jobs.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Landing dashboard for Post-Interview Evaluation showing active jobs with `InterviewScheduled` and `Hired` candidate counts.
3. **What it contains:** `EvaluationJobsComponent` (`selector: 'app-evaluation-jobs'`).
4. **How it works:** Calls `listEvaluationJobs()` and renders job cards linking to `/evaluation/:jobId`.
5. **Connections:** Uses `EvaluationAndOnboardingApiService`.
6. **Important notes:** Lets hiring managers jump straight to pending interview feedback.

#### `web/hr-portal/src/app/features/evaluation/evaluation-detail.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Per-job evaluation board where HR records 1–5 star ratings + interview notes, sees vacancy warnings, hires candidates (opening Offer Composer), or rejects them.
3. **What it contains:** `EvaluationDetailComponent` (`selector: 'app-evaluation-detail'`) with inline rating/note controls and `ConfirmDialogComponent`.
4. **How it works:** Saves ratings/notes via `saveEvaluationNotes`, displays non-blocking vacancy alert when `hiredCount >= vacancies`, navigates to `/evaluation/:jobId/offer/:applicationId` on Hire, or delegates Reject to `PostedJobsApiService.reject`.
5. **Connections:** Uses `EvaluationAndOnboardingApiService`, `PostedJobsApiService`, `ConfirmDialogComponent`, and `ToastService`.
6. **Important notes:** Notes can be saved incrementally without finalizing Hire/Reject immediately.

#### `web/hr-portal/src/app/features/evaluation/offer-letter.component.ts`

1. **Domain:** Frontend / Integration
2. **Purpose:** Offer letter composer allowing HR to set an IST joining date, customize offer email text with placeholders, preview the branded email, and confirm Hiring.
3. **What it contains:** `OfferLetterComponent` (`selector: 'app-offer-letter'`) with reactive form (`joiningDate` default +14 days, `subject`, `bodyHtml`) and sandboxed `<iframe>` preview.
4. **How it works:** Pre-fills default `OfferLetter` template, inserts placeholder chips, previews via `previewOffer`, submits `hire`, displays any vacancy warning toast, and navigates directly to `/hr-verification/:onboardingCaseId`.
5. **Connections:** Uses `EvaluationAndOnboardingApiService`, `EmailApiService`, `PlaceholderPaletteComponent`, `ToastService`, and `DomSanitizer`.
6. **Important notes:** Transitions the candidate to `Hired`, queues their offer letter, and initializes onboarding in one click.

#### `web/hr-portal/src/app/features/evaluation/evaluation-and-offer.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying `EvaluationJobsComponent` card rendering and `OfferLetterComponent` vacancy warning + `POST /api/v1/admin/applications/2/hire`.
3. **What it contains:** Vitest + `HttpTestingController` test file covering both components.
4. **How it works:** Tests evaluation list cards and offer submission payload/redirect.
5. **Connections:** Tests `evaluation-jobs.component.ts` and `offer-letter.component.ts`.
6. **Important notes:** Guards vacancy warning display rules.

#### `web/hr-portal/src/app/features/hr-verification/hr-verification-list.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Lists all hired employees currently in HR Verification / Pre-Joining Onboarding along with joining date, verified document progress (`X of 3`), and status badges.
3. **What it contains:** `HrVerificationListComponent` (`selector: 'app-hr-verification-list'`).
4. **How it works:** Fetches `listOnboardingCases()`, formats IST joining date via `IstDatePipe`, displays progress counts, and links to `/hr-verification/:id`.
5. **Connections:** Uses `EvaluationAndOnboardingApiService` and `IstDatePipe`.
6. **Important notes:** Separates `InProgress` vs `Completed` onboarding cases cleanly.

#### `web/hr-portal/src/app/features/hr-verification/hr-verification-detail.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Checklist console for a hired candidate's three verification documents (`ID_PROOF`, `EDUCATION`, `PREV_EMPLOYMENT`): upload/download files, verify/reject with remark/mark N/A, and complete onboarding.
3. **What it contains:** `HrVerificationDetailComponent` (`selector: 'app-hr-verification-detail'`) with computed `verifiedCount` and per-document file uploaders/status buttons.
4. **How it works:** Uploads up to 5 PDF/PNG/JPEG files via `uploadOnboardingFile`, saves `Verified` / `NotApplicable` / `Rejected` (with required remark) via `updateDocumentStatus`, and enables "Mark Onboarding Complete" once `detail.canComplete` becomes `true`.
5. **Connections:** Uses `EvaluationAndOnboardingApiService`, `ToastService`, and `IstDatePipe`.
6. **Important notes:** Mirrors backend rules: uploading a new file resets a `Rejected` document back to `Pending`.

#### `web/hr-portal/src/app/features/hr-verification/hr-verification.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying onboarding list progress formatting and enabling `Mark Onboarding Complete` after verifying documents.
3. **What it contains:** Vitest component specs for `HrVerificationListComponent` and `HrVerificationDetailComponent`.
4. **How it works:** Mocks onboarding case API payloads and verifies button state transitions.
5. **Connections:** Tests `hr-verification-list.component.ts` and `hr-verification-detail.component.ts`.
6. **Important notes:** Prevents regressions in completion gating UI.

#### `web/hr-portal/src/app/features/interviews/interviews-api.service.ts`

1. **Domain:** Frontend / Integration / API
2. **Purpose:** Angular HTTP client for Google Calendar OAuth connection/disconnection, interview invitation previews, interview scheduling, and schedule listing.
3. **What it contains:** Types (`InterviewMode`, `GoogleConnectionStatus`, `ScheduleInterviewPayload`, `ScheduleInterviewResult`, `InterviewScheduleItem`, etc.) and `InterviewsApiService` (`providedIn: 'root'`).
4. **How it works:** Wraps `GET/DELETE /api/v1/admin/settings/google*`, `POST /jobs/:id/interviews/preview`, `POST /jobs/:id/interviews`, and `GET /api/v1/admin/interviews`.
5. **Connections:** Used by `InterviewEmailComponent`, `InterviewScheduleComponent`, and `SetupComponent`.
6. **Important notes:** Notice `oauthConfigured` property matches the `[JsonPropertyName("oauthConfigured")]` backend fix.

#### `web/hr-portal/src/app/features/interviews/interview-email.component.ts`

1. **Domain:** Frontend / Integration
2. **Purpose:** Combined Interview Scheduler & Email Composer letting HR pick Online (Google Meet or custom link) vs Offline (office address prefilled from Company Setup), IST date/times, preview HTML, and send invites to one or more candidates.
3. **What it contains:** `InterviewEmailComponent` (`selector: 'app-interview-email'`) with reactive form, eligible candidates checklist, Google connection indicator, and sandboxed `<iframe>` preview.
4. **How it works:** Filters candidates to `Shortlisted` or `InterviewScheduled` (allowing rescheduling), pre-populates `Interview` email template and `TenantSetting.address` from `SetupApiService`, calls `previewInterviewEmail` and `scheduleInterview`, and shows actionable `/setup?tab=google` banners on `GOOGLE_NOT_CONNECTED` or `GOOGLE_CALENDAR_ERROR`.
5. **Connections:** Uses `InterviewsApiService`, `EmailApiService`, `PostedJobsApiService`, `SetupApiService`, `PlaceholderPaletteComponent`, `ToastService`, and `DomSanitizer`.
6. **Important notes:** Supports manual meeting URL fallback even if Google Calendar is disconnected.

#### `web/hr-portal/src/app/features/interviews/interview-email.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying `409 GOOGLE_NOT_CONNECTED` fallback guidance and automatic company address prefill when switching mode to `Offline`.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Switches radio mode to `Offline` and asserts address binds to company profile address, and tests error banner rendering.
5. **Connections:** Tests `interview-email.component.ts`.
6. **Important notes:** Protects Google Meet error recovery UX.

#### `web/hr-portal/src/app/features/interviews/interview-schedule.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Displays all upcoming and scheduled interviews across jobs in IST with mode badges, candidate lists, and clickable `Join Meet` or office address info.
3. **What it contains:** `InterviewScheduleComponent` (`selector: 'app-interview-schedule'`) using `DataTableComponent`.
4. **How it works:** Calls `InterviewsApiService.listSchedule()` and renders sortable/searchable schedule rows with external Meet links.
5. **Connections:** Uses `InterviewsApiService` and `DataTableComponent`.
6. **Important notes:** Dates and times are pre-formatted in IST (`DD-MM-YYYY`, `hh:mm AM to hh:mm PM IST`) by the backend.

#### `web/hr-portal/src/app/features/interviews/interview-schedule.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit test confirming schedule table rendering with IST timestamps and external `Join Meet` anchor tags.
3. **What it contains:** Vitest component test for `InterviewScheduleComponent`.
4. **How it works:** Stubs `GET /api/v1/admin/interviews` and inspects rendered DOM cells/links.
5. **Connections:** Tests `interview-schedule.component.ts`.
6. **Important notes:** Confirms online vs offline column rendering.

#### `web/hr-portal/src/app/features/jobs/jobs-api.service.ts`

1. **Domain:** Frontend / API
2. **Purpose:** Angular HTTP client for managing jobs (`next-id`, list, detail, preview, create draft, update, confirm, close).
3. **What it contains:** Types (`JobStatus`, `JobPlatform`, `NextJobIdResponse`, `JobSummaryAdmin`, `JobDetailAdmin`, `CreateOrUpdateJobPayload`) and `JobsApiService` (`providedIn: 'root'`).
4. **How it works:** Sends authenticated calls to `/api/v1/admin/jobs*`.
5. **Connections:** Used by `JobPostingListComponent`, `PostJobComponent`, and `JobPreviewComponent`.
6. **Important notes:** Central type definition for `JobPlatform = 'CAREER_PAGE' | 'LINKEDIN' | 'NAUKRI'`.

#### `web/hr-portal/src/app/features/jobs/job-posting-list.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Primary Recruitment job list grid showing all `DRAFT`, `OPEN`, and `CLOSED` job requisitions with an actions dropdown.
3. **What it contains:** `JobPostingListComponent` (`selector: 'app-job-posting-list'`) using `DataTableComponent`, `ConfirmDialogComponent`, and `IstDatePipe`.
4. **How it works:** Fetches `listJobs()` and lets HR jump to Preview (`/jobs/:id/preview`), Edit (`/jobs/:id/edit`), Platform Posting (`/jobs/:id/platforms`), or Close an `OPEN` job (`closeJob`).
5. **Connections:** Uses `JobsApiService`, `DataTableComponent`, `ConfirmDialogComponent`, `IstDatePipe`, and `ToastService`.
6. **Important notes:** Default landing route (`/jobs`) after HR login.

#### `web/hr-portal/src/app/features/jobs/job-posting-list.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying `GET /api/v1/admin/jobs` table rendering and department filtering.
3. **What it contains:** Vitest + `HttpTestingController` spec.
4. **How it works:** Supplies two sample jobs and checks filter narrowing in `DataTableComponent`.
5. **Connections:** Tests `job-posting-list.component.ts`.
6. **Important notes:** Fast verification of grid column definitions.

#### `web/hr-portal/src/app/features/jobs/post-job.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Form for creating a new job draft or editing an existing `DRAFT`/`OPEN` job, selecting publishing platforms (`CAREER_PAGE`, `LINKEDIN`, `NAUKRI`), and formatting rich HTML job descriptions.
3. **What it contains:** `PostJobComponent` (`selector: 'app-post-job'`) with reactive form (`postingDate` defaulting to IST today, `title`, `department`, `designation`, `location`, `yearsOfExperience`, `vacancies`, `skillsText`, `descriptionHtml`) and platform checkboxes.
4. **How it works:** Peeks `getNextJobId()` for new jobs (read-only preview) or calls `getJob(id)` when editing; provides quick HTML snippet buttons (`<strong>`, `<ul>`, `<p>`); splits comma-separated skills; calls `createDraft` or `updateJob`; and opens `/jobs/:id/preview`.
5. **Connections:** Uses `JobsApiService` and `ToastService`.
6. **Important notes:** Checking "LinkedIn" here flags the job for automated LinkedIn posting when confirmed on the preview screen.

#### `web/hr-portal/src/app/features/jobs/post-job.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests checking read-only Job ID prefill, IST default posting date, validation messages, `POST /api/v1/admin/jobs`, and navigation to `/jobs/11/preview`.
3. **What it contains:** Vitest + `HttpTestingController` spec.
4. **How it works:** Fills out the job creation form and asserts exact JSON body and route navigation.
5. **Connections:** Tests `post-job.component.ts`.
6. **Important notes:** Confirms comma-separated skills convert into a trimmed array.

#### `web/hr-portal/src/app/features/jobs/job-preview.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Review screen showing how a job description looks before confirming it live (publishing to Career Website and triggering LinkedIn auto-post).
3. **What it contains:** `JobPreviewComponent` (`selector: 'app-job-preview'`) displaying metadata, skill badges, rendered `[innerHTML]="j.descriptionHtml"`, "Back to edit", and "Confirm and Post".
4. **How it works:** Calls `getPreview(id)`; clicking "Confirm and Post" on a `DRAFT` job calls `confirmJob(id)`, shows toast feedback, and navigates to `/jobs`.
5. **Connections:** Uses `JobsApiService`, `IstDatePipe`, and `ToastService`.
6. **Important notes:** Confirmation transitions the job from `DRAFT` → `OPEN` and immediately executes backend publishing steps.

#### `web/hr-portal/src/app/features/linkedin/linkedin-api.service.ts`

1. **Domain:** Frontend / Integration / API
2. **Purpose:** Angular API client for LinkedIn OAuth status/connect/disconnect, placeholder chips, template customization/PNG preview, per-job PNG card fetch, and direct "Publish to LinkedIn".
3. **What it contains:** Interfaces (`LinkedInConnectionStatus`, `LinkedInVisualConfig`, `LinkedInPostTemplate`, `PreviewLinkedInTemplateResult`, `LinkedInPublishJobResult`) and `LinkedInApiService` (`providedIn: 'root'`).
4. **How it works:** Calls all 9 endpoints in `AdminLinkedInController`, including fetching `image/png` blobs (`responseType: 'blob'`) for Platform Posting cards.
5. **Connections:** Used by `SetupComponent`, `LinkedInTemplateComponent`, and `PlatformPostingComponent`.
6. **Important notes:** Shares `[JsonPropertyName("oauthConfigured")]` naming (`oauthConfigured`) with the backend DTO.

#### `web/hr-portal/src/app/features/linkedin/linkedin-template.component.ts`

1. **Domain:** Frontend / Integration
2. **Purpose:** Visual LinkedIn Post Designer screen (`/templates/linkedin`) where HR customizes the automated 1200×627 image card (colors, badge, footer CTA, optional department/skills, or custom SVG) and caption template using clickable `{{placeholder}}` chips with live PNG preview.
3. **What it contains:** `LinkedInTemplateComponent` (`selector: 'app-linkedin-template'`) with reactive form, color pickers, caption editor, `PlaceholderPaletteComponent`, and live `Base64` PNG image + caption preview panel.
4. **How it works:** Loads `getPlaceholders()` and `getTemplate()`, auto-triggers `previewTemplate()` to display the exact SkiaSharp-rendered PNG card and caption with sample job details (`JOB0042` / `src=linkedin`), and saves via `updateTemplate()`.
5. **Connections:** Uses `LinkedInApiService`, `PlaceholderPaletteComponent`, and `ToastService`.
6. **Important notes:** Any changes saved here apply immediately to subsequent LinkedIn auto-posts and manual publishes.

#### `web/hr-portal/src/app/features/linkedin/linkedin-template.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit test verifying LinkedIn template designer load, live preview call, and saving updated template settings via `PUT /api/v1/admin/linkedin/template`.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Stubs placeholder, template, and preview API responses, modifies the template, clicks Save, and checks the `PUT` payload and refresh preview.
5. **Connections:** Tests `linkedin-template.component.ts`.
6. **Important notes:** Verifies the added LinkedIn designer UI end to end.

#### `web/hr-portal/src/app/features/platform-posting/platform-posting-api.service.ts`

1. **Domain:** Frontend / Integration / API
2. **Purpose:** Angular HTTP client for inspecting per-job distribution channel statuses (`CAREER_PAGE`, `LINKEDIN`, `NAUKRI`), marking platforms manually posted, and reading tenant audit logs.
3. **What it contains:** Types (`PlatformPostStatus`, `PlatformPostItem`, `JobPlatformPosts`, `AuditLogItem`) and `PlatformPostingApiService` (`providedIn: 'root'`).
4. **How it works:** Calls `/api/v1/admin/jobs/:id/platform-posts`, `/mark-posted`, and `/api/v1/admin/audit-logs`.
5. **Connections:** Used by `PlatformPostingComponent` and `SetupComponent` (Audit log tab).
6. **Important notes:** Includes `lastError` on `PlatformPostItem` so failed LinkedIn auto-posts show diagnostic messages right inside the card.

#### `web/hr-portal/src/app/features/platform-posting/platform-posting.component.ts`

1. **Domain:** Frontend / Integration
2. **Purpose:** Multi-channel publishing hub (`/jobs/:id/platforms`) showing tracked apply URLs, generated copy-paste listings, live/posted/failed badges, LinkedIn generated PNG preview & download, one-click "Publish to LinkedIn now", and manual "Mark as Posted".
3. **What it contains:** `PlatformPostingComponent` (`selector: 'app-platform-posting'`) with blob URL lifecycle cleanup (`URL.revokeObjectURL`).
4. **How it works:** Loads `getJobPlatformPosts(jobId)`; if `LINKEDIN` is selected, fetches the job's customized PNG card via `LinkedInApiService.getJobImageBlob(jobId)` for preview/download; allows triggering `publishJob(jobId)` directly or saving external post URLs via `markAsPosted`.
5. **Connections:** Uses `PlatformPostingApiService`, `LinkedInApiService`, `ToastService`, and `IstDatePipe`.
6. **Important notes:** Revokes temporary `blob:` URLs on component destruction to prevent browser memory leaks.

#### `web/hr-portal/src/app/features/platform-posting/platform-posting.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying platform card loading, LinkedIn image blob fetch, entering an external post URL, and submitting `POST .../LINKEDIN/mark-posted`.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Mocks platform posts + binary blob response and simulates clicking Mark as Posted.
5. **Connections:** Tests `platform-posting.component.ts`.
6. **Important notes:** Verifies both auto-post UI integration and manual fallback flow.

#### `web/hr-portal/src/app/features/posted-jobs/posted-jobs-api.service.ts`

1. **Domain:** Frontend / API
2. **Purpose:** Angular HTTP client for posted job cards, per-job applicant lists, candidate details, resume/cover-letter download URLs, and shortlist/reject/delete actions.
3. **What it contains:** Types (`ApplicationStatus`, `PostedJobCard`, `ApplicationRow`, `JobApplicationsList`, `StatusHistoryItem`, `CandidateDetail`, `ShortlistedCandidate`) and `PostedJobsApiService` (`providedIn: 'root'`).
4. **How it works:** Wraps 7 admin application endpoints and exposes direct download URL helpers pointing at `${environment.apiBaseUrl}/api/v1/admin/applications/${id}/resume` and `/cover-letter`.
5. **Connections:** Used by `PostedJobsComponent`, `ApplicationsListComponent`, `CandidateDetailsComponent`, `ShortlistedCandidatesComponent`, `ComposeEmailComponent`, `InterviewEmailComponent`, and `EvaluationDetailComponent`.
6. **Important notes:** Always converts `Date`/status filters cleanly when talking to `AdminApplicationsController`.

#### `web/hr-portal/src/app/features/posted-jobs/posted-jobs.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Card grid (`/posted-jobs`) showing every confirmed/closed job alongside live Total Applications and Shortlisted counts plus a quick "View JD" modal.
3. **What it contains:** `PostedJobsComponent` (`selector: 'app-posted-jobs'`) rendering `JobCardComponent` cards and a focus-trapped JD modal (`Escape` closes).
4. **How it works:** Calls `listPostedJobs()`, passes cards to `JobCardComponent`, and opens `selectedJd` modal without leaving the page.
5. **Connections:** Uses `PostedJobsApiService`, `JobCardComponent`, and `A11yModule`.
6. **Important notes:** Draft jobs never appear here because drafts cannot receive applications.

#### `web/hr-portal/src/app/features/posted-jobs/posted-jobs.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests checking `GET /api/v1/admin/posted-jobs`, card count badges, and opening/closing the `View JD` modal.
3. **What it contains:** Vitest component test suite.
4. **How it works:** Renders `PostedJobsComponent`, clicks `View JD`, and verifies job description modal text.
5. **Connections:** Tests `posted-jobs.component.ts`.
6. **Important notes:** Verifies keyboard/click accessibility on the JD dialog.

#### `web/hr-portal/src/app/features/setup/setup-api.service.ts`

1. **Domain:** Frontend / Config / API
2. **Purpose:** Angular HTTP client for company branding settings, logo upload/cache-busted URLs, and allowed Career Website CORS origins.
3. **What it contains:** `CompanyProfile`, `UpdateCompanyProfilePayload`, `OriginsResponse`, and `SetupApiService` (`providedIn: 'root'`).
4. **How it works:** Sends requests to `/api/v1/admin/settings/company`, `/logo`, and `/origins`, appending `?v=${cacheBust}` to force browser refresh when a new logo is uploaded.
5. **Connections:** Used by `SetupComponent` and `InterviewEmailComponent`.
6. **Important notes:** Exposes `careerSiteBaseUrl` and `jobIdPadWidth` controls.

#### `web/hr-portal/src/app/features/setup/setup.component.ts`

1. **Domain:** Frontend / Config / Integration
2. **Purpose:** Unified 6-tab Settings console (`/setup`): Company Profile & Logo/Password, Email (SMTP), Google Calendar & Meet OAuth, LinkedIn OAuth, Website CORS Origins, and Audit Log.
3. **What it contains:** `SetupComponent` (`selector: 'app-setup'`) with signals, reactive forms (`companyForm`, `passwordForm`, `emailForm`), setup checklist pill bar, OAuth connect/disconnect handlers, and `?tab=` / OAuth callback query parameter banners.
4. **How it works:** Loads Company + Origins + Checklist immediately, lazy-loads Email/Google/LinkedIn/Audit tabs when opened (or when redirected back via `?tab=google&google=connected` or `?tab=linkedin&linkedin=connected`), navigates browser via `window.location.assign(authorizationUrl)` for OAuth flows, and saves password updates via `AuthService`.
5. **Connections:** Uses `SetupApiService`, `EmailApiService`, `InterviewsApiService`, `LinkedInApiService`, `PlatformPostingApiService`, `AuthService`, `ToastService`, and `IstDatePipe`.
6. **Important notes:** Central hub HR admins visit first to connect SMTP, Google Meet, LinkedIn, and the Career Website domain.

#### `web/hr-portal/src/app/features/setup/setup.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying Setup Company tab loading, live `JOB0001` ID preview formatting, and adding/saving CORS origins.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Stubs company, checklist, and origins endpoints, adds a new origin URL, and asserts the `PUT /api/v1/admin/settings/origins` body.
5. **Connections:** Tests `setup.component.ts`.
6. **Important notes:** Guards core tenant configuration screen.

#### `web/hr-portal/src/app/features/setup/setup-email.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying the Setup Email tab: loading connection settings, saving SMTP config (`PUT /settings/email`), refreshing the setup checklist, and sending a test email (`POST /settings/email/test`).
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Switches to the Email tab, fills Gmail/Mailpit SMTP fields, saves, and triggers Test Email.
5. **Connections:** Tests `setup.component.ts` (Email tab).
6. **Important notes:** Verifies password-preservation behavior when password input is left blank.

#### `web/hr-portal/src/app/features/setup/setup-google.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying the Setup Google tab: showing `?google=connected` success banner and disconnecting via `DELETE /api/v1/admin/settings/google`.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Boots `SetupComponent` with OAuth callback query params and tests disconnect cleanup.
5. **Connections:** Tests `setup.component.ts` (Google tab).
6. **Important notes:** Confirms callback banner feedback works reliably.

#### `web/hr-portal/src/app/features/shortlist/shortlisted-candidates.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Lists all `Shortlisted` candidates for a job with checkboxes so HR can select a batch to either email (`Compose Email`) or schedule for interviews (`Schedule Interview`).
3. **What it contains:** `ShortlistedCandidatesComponent` (`selector: 'app-shortlisted-candidates'`) with `selectedIds` and `allSelected` (`computed`).
4. **How it works:** Loads `listShortlisted(jobId)`, supports Select All / per-row toggles, and navigates with `?ids=1,2,3` to `/posted-jobs/:id/shortlisted/email` or `/posted-jobs/:id/shortlisted/interview`.
5. **Connections:** Uses `PostedJobsApiService`.
6. **Important notes:** Separates email outreach from interview scheduling as requested in HR workflows.

#### `web/hr-portal/src/app/features/templates/email-templates.component.ts`

1. **Domain:** Frontend
2. **Purpose:** Rich editor (`/templates` & `/templates/:type`) for the 4 automated candidate email templates (`ApplicantConfirmation`, `Shortlist`, `Interview`, `OfferLetter`) with clickable `{{placeholder}}` insertion and live branded preview.
3. **What it contains:** `EmailTemplatesComponent` (`selector: 'app-email-templates'`) with reactive form, template tabs, `PlaceholderPaletteComponent`, and sandboxed `<iframe>` preview.
4. **How it works:** Reads `:type` route param, loads templates and allowed placeholders, inserts tokens into whichever input (`subject` or `bodyHtml`) last had focus, previews with sample candidate data (`previewTemplate`), and persists via `updateTemplate()`.
5. **Connections:** Uses `EmailApiService`, `PlaceholderPaletteComponent`, `ToastService`, `IstDatePipe`, and `DomSanitizer`.
6. **Important notes:** Rejects unknown `{{tokens}}` visually if the API returns `400 UNKNOWN_PLACEHOLDER`.

#### `web/hr-portal/src/app/features/templates/email-templates.component.spec.ts`

1. **Domain:** Testing
2. **Purpose:** Unit tests verifying placeholder token insertion, displaying `400 UNKNOWN_PLACEHOLDER` validation errors on `PUT`, and live HTML preview rendering.
3. **What it contains:** Vitest + `HttpTestingController` test spec.
4. **How it works:** Clicks placeholder chip, types an invalid token, tests `PUT` rejection banner, and tests valid preview response.
5. **Connections:** Tests `email-templates.component.ts`.
6. **Important notes:** Ensures template editors fail loudly on typoed placeholders.

---

## PART 2: CONNECTIVITY AND DATA FLOW

### 2.1 How the Whole System Connects

Imagine the platform as a **busy modern restaurant with two entrances and a central kitchen**:

1. **Staff Entrance — HR Portal (`http://localhost:4300`):** Used by HR staff. It sends requests over HTTP to `/api/v1/auth/*` and `/api/v1/admin/*` on the `.NET 10` backend (`http://localhost:3100`). Security works via two matched wristbands: an `HttpOnly` login cookie (`platform.session`) and an anti-forgery CSRF cookie/header pair (`platform.csrf` + `x-csrf-token`).
2. **Public Entrance — Career Website (`http://localhost:4000` local or `https://pravion-web.akshmistry00.workers.dev` live):** Used by job seekers. It sits in an external project (`Pravion technologies/apps/web`) and reaches `/api/v1/public/*` via HTTPS (through a Cloudflare Quick Tunnel when deployed to Cloudflare Workers), identifying which company it represents using the header `x-tenant-slug: pravion` and passing dynamic **CORS** (Cross-Origin Resource Sharing — browser rules saying which external websites are allowed to ask the API for data).
3. **The Kitchen & Ledger — Platform API + MySQL 8 + Local File Store:** Controllers hand work to Application services, which validate inputs, isolate every database read/write by `TenantId`, write files to tenant folders on disk, and record changes in MySQL (`127.0.0.1:3308`).
4. **Delivery Windows — Background Worker & Third-Party APIs:** `OutboxEmailBackgroundService` wakes up every 3 seconds to drain queued emails via MailKit SMTP (Mailpit locally on `127.0.0.1:1025`, or Gmail/company SMTP). Meanwhile, Google Calendar APIs generate Google Meet links, and LinkedIn REST APIs receive PNG job cards + captions.

---

### 2.2 Complete Table of All Built APIs

There are **63 HTTP endpoints** across 13 controllers in `src/Platform.Api/Controllers/`. In the table below, "CSRF" means state-changing (`POST`, `PUT`, `DELETE`) authenticated requests also require matching `platform.csrf` cookie + `x-csrf-token` header.

| # | Method | Endpoint URL | Purpose | Request Data (Body / Query / Route / Headers) | Response Data | Auth Required | Backend Controller File | Called From HR Portal / Consumer |
|---:|---|---|---|---|---|---|---|---|
| 1 | `POST` | `/api/v1/auth/login` | Sign in HR user & issue session + CSRF cookies | Body: `{ email, password }` | `200 CurrentUserDto`; `401`; `429` | No (`[AllowAnonymous]`) | `AuthController.cs` | `auth.service.ts` (`LoginComponent`) |
| 2 | `POST` | `/api/v1/auth/logout` | Clear session & CSRF cookies | None (+ Auth cookie & CSRF) | `204 NoContent` | Yes + CSRF | `AuthController.cs` | `auth.service.ts` (`ShellComponent`) |
| 3 | `GET` | `/api/v1/auth/me` | Get signed-in HR user & refresh CSRF cookie if absent | Session cookie | `200 CurrentUserDto`; `401` | Yes | `AuthController.cs` | `auth.service.ts` (`authGuard` / `guestGuard`) |
| 4 | `POST` | `/api/v1/auth/change-password` | Change current HR user's password | Body: `{ currentPassword, newPassword }` | `204 NoContent`; `400`; `401` | Yes + CSRF | `AuthController.cs` | `auth.service.ts` (`SetupComponent`) |
| 5 | `GET` | `/api/v1/admin/settings/company` | Fetch company profile & Job ID width | Auth cookie | `200 CompanyProfileDto` | Yes | `AdminSettingsController.cs` | `setup-api.service.ts` (`SetupComponent`, `InterviewEmailComponent`) |
| 6 | `PUT` | `/api/v1/admin/settings/company` | Update company profile & `jobIdPadWidth` | Body: `UpdateCompanyProfileRequest` | `200 CompanyProfileDto` | Yes + CSRF | `AdminSettingsController.cs` | `setup-api.service.ts` (`SetupComponent`) |
| 7 | `POST` | `/api/v1/admin/settings/logo` | Upload PNG/JPEG company logo (<= 1 MB app limit, 2 MB req cap) | Form `multipart/form-data`: `file` | `200 CompanyProfileDto`; `413`; `415` | Yes + CSRF | `AdminSettingsController.cs` | `setup-api.service.ts` (`SetupComponent`) |
| 8 | `GET` | `/api/v1/admin/settings/logo` | Stream current company logo inline (`nosniff`) | Auth cookie | `200 image/png\|jpeg`; `404` | Yes | `AdminSettingsController.cs` | `<img [src]>` via `setup-api.service.ts` (`SetupComponent`) |
| 9 | `GET` | `/api/v1/admin/settings/origins` | List allowed public Career Website CORS origins | Auth cookie | `200 OriginsDto` | Yes | `AdminSettingsController.cs` | `setup-api.service.ts` (`SetupComponent`) |
| 10 | `PUT` | `/api/v1/admin/settings/origins` | Replace allowed public Career Website CORS origins | Body: `{ origins: string[] }` | `200 OriginsDto`; `400` | Yes + CSRF | `AdminSettingsController.cs` | `setup-api.service.ts` (`SetupComponent`) |
| 11 | `GET` | `/api/v1/admin/jobs/next-id` | Peek next formatted `JOB` code (non-incrementing) | Auth cookie | `200 NextJobIdDto` | Yes | `AdminJobsController.cs` | `jobs-api.service.ts` (`PostJobComponent`) |
| 12 | `GET` | `/api/v1/admin/jobs` | List all tenant jobs (`DRAFT`, `OPEN`, `CLOSED`) | Auth cookie | `200 JobSummaryAdminDto[]` | Yes | `AdminJobsController.cs` | `jobs-api.service.ts` (`JobPostingListComponent`) |
| 13 | `GET` | `/api/v1/admin/jobs/{id}` | Get full job detail for editing | Route: `long id` | `200 JobDetailAdminDto`; `404` | Yes | `AdminJobsController.cs` | `jobs-api.service.ts` (`PostJobComponent`) |
| 14 | `GET` | `/api/v1/admin/jobs/{id}/preview` | Get full job detail for preview page | Route: `long id` | `200 JobDetailAdminDto`; `404` | Yes | `AdminJobsController.cs` | `jobs-api.service.ts` (`JobPreviewComponent`) |
| 15 | `POST` | `/api/v1/admin/jobs` | Create new `DRAFT` job & allocate sequential `JobCode` | Body: `CreateOrUpdateJobRequest` | `201 JobDetailAdminDto`; `400` | Yes + CSRF | `AdminJobsController.cs` | `jobs-api.service.ts` (`PostJobComponent`) |
| 16 | `PUT` | `/api/v1/admin/jobs/{id}` | Update `DRAFT` or `OPEN` job | Route: `id`; Body: `CreateOrUpdateJobRequest` | `200 JobDetailAdminDto`; `409` if `CLOSED` | Yes + CSRF | `AdminJobsController.cs` | `jobs-api.service.ts` (`PostJobComponent`) |
| 17 | `POST` | `/api/v1/admin/jobs/{id}/confirm` | Confirm `DRAFT` → `OPEN`, create platform rows & trigger LinkedIn auto-post | Route: `long id` | `200 JobDetailAdminDto`; `409` | Yes + CSRF | `AdminJobsController.cs` | `jobs-api.service.ts` (`JobPreviewComponent`) |
| 18 | `POST` | `/api/v1/admin/jobs/{id}/close` | Close `OPEN` job (`CLOSED`) | Route: `long id` | `200 JobDetailAdminDto`; `409` | Yes + CSRF | `AdminJobsController.cs` | `jobs-api.service.ts` (`JobPostingListComponent`) |
| 19 | `GET` | `/api/v1/admin/jobs/{id}/platform-posts` | Get tracked links, captions & posting statuses per platform | Route: `long id` | `200 JobPlatformPostsDto`; `409` if `DRAFT` | Yes | `AdminPlatformPostingController.cs` | `platform-posting-api.service.ts` (`PlatformPostingComponent`) |
| 20 | `POST` | `/api/v1/admin/jobs/{id}/platform-posts/{platform}/mark-posted` | Manually mark external platform (`LINKEDIN`/`NAUKRI`) posted with optional URL | Route: `id`, `platform`; Body?: `{ externalUrl }` | `200 PlatformPostItemDto`; `400`; `404` | Yes + CSRF | `AdminPlatformPostingController.cs` | `platform-posting-api.service.ts` (`PlatformPostingComponent`) |
| 21 | `GET` | `/api/v1/admin/audit-logs` | View recent HR action audit logs | Query: `take` (`1..200`, default `100`) | `200 AuditLogItemDto[]` | Yes | `AdminPlatformPostingController.cs` | `platform-posting-api.service.ts` (`SetupComponent`) |
| 22 | `GET` | `/api/v1/admin/posted-jobs` | List confirmed/closed jobs with application & shortlisted counts | Auth cookie | `200 PostedJobCardDto[]` | Yes | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`PostedJobsComponent`) |
| 23 | `GET` | `/api/v1/admin/jobs/{id}/applications` | List candidates who applied to a job (filterable by channel) | Route: `id`; Query?: `source` | `200 JobApplicationsListDto` | Yes | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`ApplicationsListComponent`, `InterviewEmailComponent`) |
| 24 | `GET` | `/api/v1/admin/jobs/{id}/shortlisted` | List shortlisted candidates for a job | Route: `long id` | `200 ShortlistedCandidateDto[]` | Yes | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`ShortlistedCandidatesComponent`, `ComposeEmailComponent`) |
| 25 | `GET` | `/api/v1/admin/applications/{id}` | Get full candidate profile, UTM tags & status timeline | Route: `long id` | `200 CandidateDetailDto`; `404` | Yes | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`CandidateDetailsComponent`) |
| 26 | `GET` | `/api/v1/admin/applications/{id}/resume` | Download candidate resume PDF inline (`nosniff`) | Route: `long id` | `200 application/pdf`; `404` | Yes | `AdminApplicationsController.cs` | Direct browser link via `posted-jobs-api.service.ts` (`CandidateDetailsComponent`) |
| 27 | `GET` | `/api/v1/admin/applications/{id}/cover-letter` | Download candidate cover letter PDF inline (`nosniff`) | Route: `long id` | `200 application/pdf`; `404` | Yes | `AdminApplicationsController.cs` | Direct browser link via `posted-jobs-api.service.ts` (`CandidateDetailsComponent`) |
| 28 | `POST` | `/api/v1/admin/applications/{id}/shortlist` | Move `Applied` candidate → `Shortlisted` | Route: `long id` | `200 CandidateDetailDto`; `409` | Yes + CSRF | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`CandidateDetailsComponent`) |
| 29 | `POST` | `/api/v1/admin/applications/{id}/reject` | Reject candidate (from non-terminal state) with optional note | Route: `id`; Body?: `{ note }` | `200 CandidateDetailDto`; `409` | Yes + CSRF | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`CandidateDetailsComponent`, `EvaluationDetailComponent`) |
| 30 | `DELETE` | `/api/v1/admin/applications/{id}` | Permanently delete application + resume/cover letter files | Route: `long id` | `204 NoContent`; `404` | Yes + CSRF | `AdminApplicationsController.cs` | `posted-jobs-api.service.ts` (`CandidateDetailsComponent`) |
| 31 | `GET` | `/api/v1/admin/settings/email` | Read configured SMTP host/port/from (never exposes password) | Auth cookie | `200 EmailConnectionDto` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`SetupComponent`) |
| 32 | `PUT` | `/api/v1/admin/settings/email` | Save & AES-GCM encrypt SMTP connection credentials | Body: `UpsertEmailConnectionRequest` | `200 EmailConnectionDto`; `400` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`SetupComponent`) |
| 33 | `POST` | `/api/v1/admin/settings/email/test` | Send test email synchronously via configured SMTP | Auth cookie + CSRF | `200 SendTestEmailResultDto`; `409` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`SetupComponent`) |
| 34 | `GET` | `/api/v1/admin/settings/checklist` | Check setup progress (`email`, `templates`, `google`) | Auth cookie | `200 SetupChecklistDto` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`SetupComponent`) |
| 35 | `GET` | `/api/v1/admin/placeholders` | List all 16 allowed email `{{placeholder}}` tokens | Auth cookie | `200 PlaceholderInfoDto[]` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`EmailTemplatesComponent`, `ComposeEmailComponent`, `InterviewEmailComponent`, `OfferLetterComponent`) |
| 36 | `GET` | `/api/v1/admin/templates` | List (and lazily seed) all 4 tenant email templates | Auth cookie | `200 EmailTemplateDto[]` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`EmailTemplatesComponent`, `ComposeEmailComponent`, `InterviewEmailComponent`, `OfferLetterComponent`) |
| 37 | `GET` | `/api/v1/admin/templates/{type}` | Get single email template by `EmailTemplateType` | Route: `EmailTemplateType type` | `200 EmailTemplateDto` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` |
| 38 | `PUT` | `/api/v1/admin/templates/{type}` | Validate tokens, sanitize HTML & save email template | Route: `type`; Body: `UpdateEmailTemplateRequest` | `200 EmailTemplateDto`; `400 UNKNOWN_PLACEHOLDER` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`EmailTemplatesComponent`) |
| 39 | `POST` | `/api/v1/admin/templates/{type}/preview` | Render email template (or unsaved draft) with sample data | Route: `type`; Body?: `UpdateEmailTemplateRequest` | `200 PreviewEmailResultDto`; `400` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`EmailTemplatesComponent`) |
| 40 | `POST` | `/api/v1/admin/jobs/{id}/emails/shortlist/preview` | Preview personalized shortlist email for 1 candidate | Route: `id`; Body: `PreviewBulkEmailRequest` | `200 PreviewEmailResultDto` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`ComposeEmailComponent`) |
| 41 | `POST` | `/api/v1/admin/jobs/{id}/emails/shortlist` | Queue bulk shortlist emails (`IdempotencyKey` protected) | Route: `id`; Body: `SendShortlistEmailRequest` | `202 Accepted` (`EmailLogItemDto[]`); `409` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`ComposeEmailComponent`) |
| 42 | `GET` | `/api/v1/admin/emails` | List latest 200 outbox email logs (`Queued`/`Sent`/`Failed`) | Auth cookie | `200 EmailLogItemDto[]` | Yes | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`ComposeEmailComponent`) |
| 43 | `POST` | `/api/v1/admin/emails/{id}/retry` | Re-queue a `Failed` outbox email | Route: `long id` | `200 EmailLogItemDto`; `409` | Yes + CSRF | `AdminEmailAndTemplatesController.cs` | `email-api.service.ts` (`ComposeEmailComponent`) |
| 44 | `GET` | `/api/v1/admin/settings/google` | Check whether Google OAuth env keys exist & tenant is linked | Auth cookie | `200 GoogleConnectionStatusDto` (`oauthConfigured`) | Yes | `AdminGoogleController.cs` | `interviews-api.service.ts` (`SetupComponent`, `InterviewEmailComponent`) |
| 45 | `GET` | `/api/v1/admin/settings/google/connect` | Mint encrypted-`state` Google OAuth authorization URL | Auth cookie | `200 GoogleConnectUrlDto`; `409` | Yes | `AdminGoogleController.cs` | `interviews-api.service.ts` (`SetupComponent`) |
| 46 | `GET` | `/api/v1/admin/settings/google/callback` | Handle Google OAuth redirect, store encrypted refresh token, redirect to Setup | Query: `code`, `state`, `error` | `302 Redirect` → `{PortalOrigin}/setup?tab=google&...` | No (`[AllowAnonymous]`, encrypted `state`) | `AdminGoogleController.cs` | Browser redirect from `accounts.google.com` |
| 47 | `DELETE` | `/api/v1/admin/settings/google` | Disconnect Google Calendar/Meet link for tenant | Auth cookie + CSRF | `204 NoContent` | Yes + CSRF | `AdminGoogleController.cs` | `interviews-api.service.ts` (`SetupComponent`) |
| 48 | `POST` | `/api/v1/admin/jobs/{id}/interviews/preview` | Preview IST interview invite email with sample Meet/address link | Route: `id`; Body: `PreviewInterviewEmailRequest` | `200 PreviewInterviewResultDto`; `400` | Yes + CSRF | `AdminInterviewsController.cs` | `interviews-api.service.ts` (`InterviewEmailComponent`) |
| 49 | `POST` | `/api/v1/admin/jobs/{id}/interviews` | Schedule batch interview, mint Google Meet link (if Online), queue emails | Route: `id`; Body: `ScheduleInterviewRequest` | `202 Accepted` (`ScheduleInterviewResultDto`) | Yes + CSRF | `AdminInterviewsController.cs` | `interviews-api.service.ts` (`InterviewEmailComponent`) |
| 50 | `GET` | `/api/v1/admin/interviews` | List scheduled interviews formatted in IST | Auth cookie | `200 InterviewScheduleItemDto[]` | Yes | `AdminInterviewsController.cs` | `interviews-api.service.ts` (`InterviewScheduleComponent`) |
| 51 | `GET` | `/api/v1/admin/evaluation/jobs` | List jobs with `InterviewScheduled` / `Hired` counts | Auth cookie | `200 EvaluationJobCardDto[]` | Yes | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`EvaluationJobsComponent`) |
| 52 | `GET` | `/api/v1/admin/jobs/{id}/evaluation` | List candidates in evaluation stage & vacancy warning state | Route: `long id` | `200 EvaluationJobDetailDto` | Yes | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`EvaluationDetailComponent`, `OfferLetterComponent`) |
| 53 | `PUT` | `/api/v1/admin/applications/{id}/evaluation` | Save 1–5 star evaluation rating and interview notes | Route: `id`; Body: `{ rating, note }` | `200 EvaluationCandidateDto`; `400` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`EvaluationDetailComponent`) |
| 54 | `POST` | `/api/v1/admin/applications/{id}/hire/preview` | Preview personalized offer letter email with IST `joiningDate` | Route: `id`; Body: `PreviewOfferRequest` | `200 PreviewOfferResultDto`; `400` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`OfferLetterComponent`) |
| 55 | `POST` | `/api/v1/admin/applications/{id}/hire` | Mark `Hired`, queue offer email & create 3-doc Onboarding Case | Route: `id`; Body: `HireRequest` | `200 HireResultDto`; `409` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`OfferLetterComponent`) |
| 56 | `GET` | `/api/v1/admin/onboarding` | List onboarding cases & verification progress | Auth cookie | `200 OnboardingCaseListItemDto[]` | Yes | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`HrVerificationListComponent`) |
| 57 | `GET` | `/api/v1/admin/onboarding/{id}` | Get full 3-document onboarding checklist detail | Route: `long id` | `200 OnboardingCaseDetailDto`; `404` | Yes | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`HrVerificationDetailComponent`) |
| 58 | `POST` | `/api/v1/admin/onboarding/{id}/documents/{type}/files` | Upload verification file (PDF/PNG/JPEG, <= 5 MB, max 5/doc) | Route: `id`, `type`; Multipart: `file` (6 MB cap) | `200 OnboardingDocumentDto`; `409`; `413`; `415` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`HrVerificationDetailComponent`) |
| 59 | `PUT` | `/api/v1/admin/onboarding/{id}/documents/{type}/status` | Set document `Verified` / `NotApplicable` / `Rejected` (remark req'd) | Route: `id`, `type`; Body: `UpdateOnboardingDocStatusRequest` | `200 OnboardingDocumentDto`; `400` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`HrVerificationDetailComponent`) |
| 60 | `GET` | `/api/v1/admin/onboarding/{id}/files/{fileId}` | Stream onboarding verification document inline (`nosniff`) | Route: `id`, `fileId` | `200 file stream`; `404` | Yes | `AdminEvaluationAndOnboardingController.cs` | Direct browser link via `evaluation-onboarding-api.service.ts` (`HrVerificationDetailComponent`) |
| 61 | `POST` | `/api/v1/admin/onboarding/{id}/complete` | Complete onboarding case (requires all 3 docs Verified or N/A) | Route: `long id` | `200 OnboardingCaseDetailDto`; `409` | Yes + CSRF | `AdminEvaluationAndOnboardingController.cs` | `evaluation-onboarding-api.service.ts` (`HrVerificationDetailComponent`) |
| 62 | `GET` | `/api/v1/admin/settings/linkedin` | Check LinkedIn OAuth env readiness & connected member profile | Auth cookie | `200 LinkedInConnectionStatusDto` (`oauthConfigured`) | Yes | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`SetupComponent`) |
| 63 | `GET` | `/api/v1/admin/settings/linkedin/connect` | Mint encrypted-`state` LinkedIn OAuth authorization URL | Auth cookie | `200 LinkedInConnectUrlDto`; `409` | Yes | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`SetupComponent`) |
| 64 | `GET` | `/api/v1/admin/settings/linkedin/callback` | Handle LinkedIn OAuth callback, encrypt & save access/refresh tokens | Query: `code`, `state`, `error`, `error_description` | `302 Redirect` → `{PortalOrigin}/setup?tab=linkedin&...` | No (`[AllowAnonymous]`, encrypted `state`) | `AdminLinkedInController.cs` | Browser redirect from `linkedin.com` |
| 65 | `DELETE` | `/api/v1/admin/settings/linkedin` | Disconnect LinkedIn account | Auth cookie + CSRF | `204 NoContent` | Yes + CSRF | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`SetupComponent`) |
| 66 | `GET` | `/api/v1/admin/linkedin/placeholders` | List all 10 allowed LinkedIn template tokens | Auth cookie | `200 PlaceholderInfoDto[]` | Yes | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`LinkedInTemplateComponent`) |
| 67 | `GET` | `/api/v1/admin/linkedin/template` | Get tenant LinkedIn caption + SVG + visual config template | Auth cookie | `200 LinkedInPostTemplateDto` | Yes | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`LinkedInTemplateComponent`) |
| 68 | `PUT` | `/api/v1/admin/linkedin/template` | Validate tokens + test-render PNG & save LinkedIn template | Body: `UpdateLinkedInTemplateRequest` | `200 LinkedInPostTemplateDto`; `400` | Yes + CSRF | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`LinkedInTemplateComponent`) |
| 69 | `POST` | `/api/v1/admin/linkedin/template/preview` | Render sample LinkedIn caption, SVG & Base64 PNG | Body?: `PreviewLinkedInTemplateRequest` | `200 PreviewLinkedInTemplateResultDto` | Yes + CSRF | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`LinkedInTemplateComponent`) |
| 70 | `GET` | `/api/v1/admin/jobs/{id}/linkedin/image` | Render real job's 1200×627 LinkedIn PNG card | Route: `long id` | `200 image/png`; `404` | Yes | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`PlatformPostingComponent`) |
| 71 | `POST` | `/api/v1/admin/jobs/{id}/linkedin/publish` | Manually trigger/retry publishing job image + caption to LinkedIn | Route: `long id` | `200 LinkedInPublishJobResultDto`; `409`; `502` | Yes + CSRF | `AdminLinkedInController.cs` | `linkedin-api.service.ts` (`PlatformPostingComponent`) |
| 72 | `GET` | `/health` | Check API process, MySQL connectivity & outbox queue health | None | `200` / `503` `{ status, database, queue, outbox }` | No (`[AllowAnonymous]`) | `HealthController.cs` | Monitoring / `docs/runbook.md` / tests |
| 73 | `GET` | `/api/v1/public/jobs` | Search & paginate open career-page jobs (`Cache-Control: 60s`) | Header: `x-tenant-slug`; Query: `q`, `department`, `location`, `page`, `pageSize` | `200 PublicJobListResponseDto` | No (Tenant CORS + slug) | `PublicJobsController.cs` | Companion Career Site `http-jobs-api.ts` |
| 74 | `GET` | `/api/v1/public/jobs/{jobId}` | Fetch single open/closed career-page job detail (`Cache-Control: 60s`) | Header: `x-tenant-slug`; Route: `jobId` | `200 PublicJobDetailDto`; `404` | No (Tenant CORS + slug) | `PublicJobsController.cs` | Companion Career Site `http-jobs-api.ts` |
| 75 | `GET` | `/api/v1/public/sitemap-data` | Return open job IDs & `updatedAt` timestamps for `sitemap.xml` | Header: `x-tenant-slug` | `200 PublicSitemapResponseDto` | No (Tenant CORS + slug) | `PublicJobsController.cs` | Companion Career Site `server.ts` & `server.cloudflare.ts` |
| 76 | `POST` | `/api/v1/public/jobs/{jobId}/applications` | Submit public job application + Resume & Cover Letter PDFs | Header: `x-tenant-slug`; Multipart `PublicApplyForm` (15 MB cap) | `201 PublicApplyResultDto`; `400`; `409`; `413`; `415`; `429` | No (Tenant CORS + rate limit + honeypot) | `PublicApplyController.cs` | Companion Career Site `http-jobs-api.ts` |

*(Count note: **76 total HTTP endpoints** across all 13 controllers—every route method from `AuthController` (4), `AdminSettingsController` (6), `AdminJobsController` (8), `AdminPlatformPostingController` (3), `AdminApplicationsController` (9), `AdminEmailAndTemplatesController` (13), `AdminGoogleController` (4), `AdminInterviewsController` (3), `AdminEvaluationAndOnboardingController` (11), `AdminLinkedInController` (10), `HealthController` (1), `PublicJobsController` (3), and `PublicApplyController` (1) is listed above.)*

---

### 2.3 External & Third-Party APIs and Services

| Service Name | Why It Is Used | Where Called in Code | How Authentication / Keys Are Handled (Variable Names Only) |
|---|---|---|---|
| **MySQL 8.0** (Docker `mysql:8.0`) | Primary multi-tenant relational database storing all 23 tables with `utf8mb4` & row-level counter locks | `DependencyInjection.cs`, `PlatformDbContext.cs`, `PlatformDbContextFactory.cs`, `CounterService.cs`, `OutboxEmailProcessor.cs`, all 14 repositories | `ConnectionStrings__Default` (config `ConnectionStrings:Default`). Docker dev credentials live in `docker-compose.yml` (`MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`). |
| **SMTP Server / Mailpit** (`axllent/mailpit:latest` in dev, Gmail/SMTP in prod) | Captures all dev emails locally without spamming candidates; delivers live candidate/offer/interview emails in prod | `MailKitEmailSender.cs` (called by `OutboxEmailProcessor.cs` & `EmailService.SendTestEmailAsync`) | Per-tenant host/port/username/password entered in HR Portal `/setup` Email tab; password AES-256-GCM encrypted using `Encryption__Key` (`Encryption:Key`) inside `email_connections.encrypted_password`. |
| **Google OAuth 2.0 & Calendar API v3** | Authorizes HR's Google account and automatically creates Google Meet links for Online interviews | `GoogleOAuthClient.cs` (`accounts.google.com/o/oauth2/v2/auth`, `oauth2.googleapis.com/token`, `googleapis.com/oauth2/v3/userinfo`), `GoogleCalendarService.cs` (`googleapis.com/calendar/v3/calendars/primary/events?conferenceDataVersion=1&sendUpdates=none`) | Server keys `Google__ClientId`, `Google__ClientSecret`, `Google__RedirectUri` in `.env`; per-tenant refresh token encrypted via `Encryption__Key` into `google_connections.encrypted_refresh_token`; OAuth `state` signed/encrypted with `Encryption__Key`. |
| **LinkedIn OAuth 2.0 & REST API (`202610`)** | Authorizes HR's LinkedIn account (`openid profile email w_member_social`), uploads PNG job cards, and publishes feed posts | `LinkedInOAuthClient.cs` (`linkedin.com/oauth/v2/*`, `api.linkedin.com/v2/userinfo`), `LinkedInPostClient.cs` (`api.linkedin.com/rest/images?action=initializeUpload`, signed `uploadUrl` PUT, `api.linkedin.com/rest/posts`) | Server keys `LinkedIn__ClientId`, `LinkedIn__ClientSecret`, `LinkedIn__RedirectUri`, `LinkedIn__ApiVersion` in `.env`; per-tenant access & refresh tokens encrypted via `Encryption__Key` into `linkedin_connections`; OAuth `state` encrypted with `Encryption__Key`. |
| **Cloudflare Workers & Cloudflare Tunnel (`cloudflared`)** | Hosts the SSR Angular Career Website (`pravion-web.akshmistry00.workers.dev`) globally and tunnels HTTPS traffic to local API (`http://localhost:3100`) | External project `Pravion technologies/apps/web` (`wrangler.jsonc`, `server.cloudflare.ts`, `runtime-config.service.ts`); backend `DatabaseSeeder.cs` seeds Workers origin in `tenant_origins` | No API keys in code; configured via `wrangler.jsonc` vars (`TENANT_SLUG`, `SSR_PLATFORM_API_BASE_URL`, `PUBLIC_PLATFORM_API_BASE_URL`) and `wrangler login` CLI session + dynamic CORS (`tenant_origins`). |

---

### 2.4 Step-by-Step User Journeys & Sequence Diagrams

#### Journey 1: HR Sign-In & Authenticated Requests (Cookie + Double-Submit CSRF)

```mermaid
sequenceDiagram
    actor HR as HR User (Browser)
    participant UI as Angular HR Portal (:4300)
    participant API as Platform.Api (:3100)
    participant Auth as AuthService + Throttle
    participant DB as MySQL (users, audit_logs)

    HR->>UI: Enter email & password, click Sign in
    UI->>API: POST /api/v1/auth/login { email, password }
    API->>Auth: LoginAsync(request, ip)
    Auth->>Auth: LoginThrottleService.IsBlocked(ip, email)?
    Auth->>DB: FindByEmailAsync (.IgnoreQueryFilters)
    Auth->>Auth: PasswordHashService.VerifyPassword()
    Auth->>DB: Update LastLoginAt + Insert AuditLog ("AUTH_LOGIN")
    API-->>UI: 200 OK + Set-Cookie: platform.session (HttpOnly) + platform.csrf (JS-readable)
    HR->>UI: Click "Save Company Profile"
    UI->>UI: apiInterceptor copies cookie platform.csrf -> Header x-csrf-token
    UI->>API: PUT /api/v1/admin/settings/company (cookies + x-csrf-token)
    API->>API: TenantAndCsrfMiddleware checks FixedTimeEquals(cookie, header)
    API->>DB: SaveChanges (scoped by TenantContext.TenantId)
    API-->>UI: 200 OK (CompanyProfileDto)
```

#### Journey 2: Creating, Confirming & Auto-Posting a Job (Including LinkedIn PNG + `src=linkedin`)

```mermaid
sequenceDiagram
    actor HR as HR Recruiter
    participant UI as HR Portal (PostJob / JobPreview)
    participant API as AdminJobsController + JobService
    participant Counter as CounterService (FOR UPDATE)
    participant LI as LinkedInAutoPostService + Skia + LinkedIn API
    participant DB as MySQL

    HR->>UI: Open /jobs/new -> Select platforms incl. CAREER_PAGE & LINKEDIN
    UI->>API: POST /api/v1/admin/jobs (Draft payload)
    API->>Counter: NextAsync(tenantId, "JOB")
    Counter->>DB: SELECT ... FOR UPDATE -> increment -> e.g. JOB0003
    API->>DB: Insert Job (Status = DRAFT) + AuditLog
    API-->>UI: 201 Created -> navigate /jobs/:id/preview
    HR->>UI: Click "Confirm and Post"
    UI->>API: POST /api/v1/admin/jobs/:id/confirm
    API->>DB: Job.Confirm() -> OPEN, insert JobPlatformPost (CAREER_PAGE=LIVE, LINKEDIN=READY_TO_POST)
    API->>LI: TryAutoPostOnConfirmAsync(job.Id)
    LI->>DB: Load LinkedInConnection + LinkedInPostTemplate + TenantSetting
    LI->>LI: Build "{CareerSiteBaseUrl}/careers/{jobCode}/apply?src=linkedin&utm_source=linkedin"
    LI->>LI: SvgImageRenderer renders 1200x627 SVG -> PNG bytes
    LI->>LI: LinkedInPostClient: 1. initializeUpload -> 2. PUT PNG -> 3. POST /rest/posts (EscapeLittleText)
    LI->>DB: Update JobPlatformPost LINKEDIN -> POSTED + ExternalUrl
    API-->>UI: 200 OK (JobDetailAdminDto)
```

#### Journey 3: Public Candidate Applies via Tracked LinkedIn Link (`src=linkedin`) & Confirmation Email

```mermaid
sequenceDiagram
    actor Cand as Candidate (Clicked LinkedIn Link)
    participant Web as Pravion Career Site (Cloudflare / :4000)
    participant PubAPI as PublicApplyController + PublicApplyService
    participant Disk as LocalFileStore (storage/)
    participant DB as MySQL (applications, email_outbox)
    participant BG as OutboxEmailBackgroundService
    participant SMTP as SMTP / Mailpit

    Cand->>Web: Visit /careers/JOB0003/apply?src=linkedin&utm_source=linkedin
    Web->>Web: AttributionService stores utmSource="linkedin" in sessionStorage
    Cand->>Web: Fill form + attach Resume.pdf & CoverLetter.pdf -> Submit
    Web->>PubAPI: POST /api/v1/public/jobs/JOB0003/applications (Header: x-tenant-slug: pravion)
    PubAPI->>PubAPI: PublicTenantCorsPolicyProvider + ApplyRateLimiter (20/15m) + Honeypot check
    PubAPI->>PubAPI: FileSignatureChecker checks %PDF- magic bytes & <= 5 MB
    PubAPI->>Disk: SaveAsync (SHA-256 + tenant-1/resume/guid & cover_letter/guid)
    PubAPI->>DB: Insert Files + Application (SourceLabel="LinkedIn") + StatusHistory
    PubAPI->>DB: Enqueue EmailOutbox (Status=Queued, IdempotencyKey="confirm:{tid}:{appId}")
    PubAPI-->>Web: 201 Created { applicationReference: "APP-2026-0001" }
    loop Every 3 seconds
        BG->>DB: Claim queued rows (FOR UPDATE SKIP LOCKED)
        BG->>SMTP: Decrypt SMTP password & send HTML email via MailKit
        BG->>DB: Mark EmailOutbox Sent (or backoff retry up to 3 attempts)
    end
```

#### Journey 4: Connecting Google & Scheduling a Batch Online Interview (IST → UTC)

```mermaid
sequenceDiagram
    actor HR as HR Coordinator
    participant UI as HR Portal (Setup / InterviewEmail)
    participant API as AdminGoogle / AdminInterviews Controllers
    participant Google as Google OAuth / Calendar v3
    participant DB as MySQL

    HR->>UI: Setup -> Google tab -> Click "Connect with Google"
    UI->>API: GET /api/v1/admin/settings/google/connect
    API-->>UI: { authorizationUrl } (state = AES-GCM encrypted "tenantId|actor|ticks")
    HR->>Google: Approve calendar.events & userinfo.email
    Google-->>API: GET /api/v1/admin/settings/google/callback?code=...&state=...
    API->>Google: Exchange code for tokens + userinfo email
    API->>DB: Store AES-GCM encrypted refresh token in google_connections
    API-->>UI: 302 Redirect -> /setup?tab=google&google=connected
    HR->>UI: Pick shortlisted candidates -> Mode=Online, IST slot -> Send Interview Email
    UI->>API: POST /api/v1/admin/jobs/:id/interviews
    API->>Google: Refresh access token -> POST /calendar/v3/calendars/primary/events (conferenceData)
    Google-->>API: 1 Google EventId + MeetLink
    API->>DB: Insert 1 Interview + N InterviewCandidates + N EmailOutbox rows + Update status InterviewScheduled
    API-->>UI: 202 Accepted (ScheduleInterviewResultDto)
```

#### Journey 5: Post-Interview Evaluation, Hiring & 3-Document Onboarding Verification

```mermaid
sequenceDiagram
    actor HR as HR Manager
    participant UI as HR Portal (Evaluation / Offer / Verification)
    participant API as EvaluationService & OnboardingService
    participant DB as MySQL & LocalFileStore

    HR->>UI: Evaluation -> Save rating (1-5) & note
    UI->>API: PUT /api/v1/admin/applications/:id/evaluation
    HR->>UI: Click Hire -> Choose IST joiningDate -> Confirm Offer
    UI->>API: POST /api/v1/admin/applications/:id/hire
    API->>DB: Application -> Hired + Insert Offer + Queue OfferLetter EmailOutbox + Create OnboardingCase (InProgress) + 3 Docs (Pending)
    HR->>UI: Navigate /hr-verification/:caseId -> Upload PDFs/PNGs/JPEGs for ID_PROOF, EDUCATION, PREV_EMPLOYMENT
    UI->>API: POST /api/v1/admin/onboarding/:id/documents/:type/files
    API->>DB: Save file via LocalFileStore (reset Rejected -> Pending)
    HR->>UI: Verify / Mark N/A for all 3 docs -> Click "Mark Onboarding Complete"
    UI->>API: POST /api/v1/admin/onboarding/:id/complete
    API->>DB: OnboardingCase.Complete() -> Completed + CompletedAt
```

---

### 2.5 Database Schema, Relationships & ER Diagram

All 23 tables live inside the `job_platform` MySQL 8 schema (`utf8mb4`). Every table uses an auto-incrementing `BIGINT Id` primary key, and 22 of 23 tables carry `tenant_id` guarded automatically by EF Core's global query filter (`CurrentTenantId`).

#### Entity-Relationship Diagram

```mermaid
erDiagram
    tenants ||--|| tenant_settings : "has profile"
    tenants ||--o{ tenant_origins : "allows CORS"
    tenants ||--o{ users : "has HR staff"
    tenants ||--o{ counters : "tracks sequences"
    tenants ||--o{ audit_logs : "records actions"
    tenants ||--o{ files : "owns uploads"
    tenants ||--o{ jobs : "posts"
    tenants ||--o| email_connections : "configures SMTP"
    tenants ||--o{ email_templates : "customizes"
    tenants ||--o{ email_outbox : "queues"
    tenants ||--o| google_connections : "links Google"
    tenants ||--o| linkedin_connections : "links LinkedIn"
    tenants ||--o| linkedin_post_templates : "designs card"

    jobs ||--o{ job_platform_posts : "publishes to"
    jobs ||--o{ applications : "receives"
    jobs ||--o{ interviews : "schedules"

    applications ||--o{ application_status_history : "logs transitions"
    applications ||--o{ interview_candidates : "attends"
    applications ||--o| offers : "receives"
    applications ||--o| onboarding_cases : "starts"
    applications ||--o{ email_outbox : "notifies"

    interviews ||--o{ interview_candidates : "groups"
    onboarding_cases ||--o{ onboarding_documents : "requires 3 docs"
    onboarding_documents ||--o{ onboarding_document_files : "attaches"
    files ||--o{ onboarding_document_files : "stores binary ref"
```

#### All 23 Tables — Columns, Key Types, Relationships & Readers/Writers

| # | Table Name | Key Columns & MySQL Types | Unique / Foreign Constraints | Written By | Read By |
|---:|---|---|---|---|---|
| 1 | `tenants` | `Id` (`bigint` PK), `slug` (`varchar(64)`), `name` (`varchar(200)`), `is_active` (`tinyint(1)`), `job_id_pad_width` (`int`) | Unique: `(slug)` | `DatabaseSeeder`, `SetupService` | `TenantRepository`, `AuthRepository`, `JobRepository`, `SetupRepository` |
| 2 | `tenant_settings` | `Id`, `tenant_id`, `company_name` (`varchar(200)`), `address` (`varchar(500)`), `contact_email` (`varchar(255)`), `hr_name` (`varchar(150)`), `hr_email` (`varchar(255)`), `logo_file_id` (`bigint?`), `career_site_base_url` (`varchar(500)`) | Unique `(tenant_id)`, FK → `tenants` Cascade | `DatabaseSeeder`, `SetupService` | `SetupService`, `EmailService`, `InterviewService`, `EvaluationService`, `PlatformPostingService`, `LinkedInTemplateService` |
| 3 | `tenant_origins` | `Id`, `tenant_id`, `origin` (`varchar(255)`) | Unique `(tenant_id, origin)`, FK → `tenants` Cascade | `DatabaseSeeder`, `SetupRepository.ReplaceOriginsAsync` | `TenantRepository` (`PublicTenantCorsPolicyProvider`), `SetupService` |
| 4 | `users` | `Id`, `tenant_id`, `email` (`varchar(255)`), `password_hash` (`varchar(512)`), `full_name` (`varchar(150)`), `is_active` (`tinyint(1)`), `last_login_at` (`datetime(6)?`) | Unique `(tenant_id, email)`, FK → `tenants` Cascade | `DatabaseSeeder`, `AuthService` | `AuthRepository` (`AuthService`) |
| 5 | `counters` | `Id`, `tenant_id`, `counter_key` (`varchar(32)`), `value` (`bigint`) | Unique `(tenant_id, counter_key)`, FK → `tenants` Cascade | `CounterService.NextAsync` | `JobRepository.PeekCurrentCounterAsync`, `CounterService` |
| 6 | `audit_logs` | `Id`, `tenant_id`, `actor` (`varchar(100)`), `action` (`varchar(100)`), `entity_type` (`varchar(100)`), `entity_id` (`varchar(100)`), `details_json` (`json?`), `ip` (`varchar(64)?`), `created_at` (`datetime(6)`) | Index `(tenant_id, created_at)`, FK → `tenants` Cascade | `AuditLogger.LogAsync` (all features) | `PlatformPostingRepository.ListRecentAuditLogsAsync` |
| 7 | `files` | `Id`, `tenant_id`, `purpose` (`varchar(32)`), `storage_key` (`varchar(255)`), `original_name` (`varchar(255)`), `mime_type` (`varchar(100)`), `size_bytes` (`bigint`), `sha256` (`varchar(64)`), `created_at` (`datetime(6)`) | Index `(tenant_id, purpose)`, FK → `tenants` Cascade | `SetupService`, `PublicApplyService`, `OnboardingService`, `AdminApplicationsService` (delete) | `SetupService`, `AdminApplicationsService`, `EvaluationAndOnboardingRepository` |
| 8 | `jobs` | `Id`, `tenant_id`, `job_code` (`varchar(32)`), `title` (`varchar(200)`), `department` (`varchar(100)`), `designation` (`varchar(100)`), `location` (`varchar(150)`), `years_experience_text` (`varchar(64)`), `exp_min` (`int?`), `exp_max` (`int?`), `vacancies` (`int`), `skills_json` (`json`), `description_html` (`longtext`), `description_text` (`longtext`), `platforms_json` (`json`), `posting_date` (`date`), `status` (`varchar(24)`), `confirmed_at` (`datetime(6)?`), `closed_at` (`datetime(6)?`), `updated_at` (`datetime(6)`) | Unique `(tenant_id, job_code)`, Index `(tenant_id, status, posting_date)`, FK → `tenants` Cascade | `JobService` | `JobService`, `PublicJobsService`, `PublicApplyService`, `AdminApplicationsService`, `EmailService`, `InterviewService`, `EvaluationService`, `PlatformPostingService`, `LinkedIn*Service` |
| 9 | `job_platform_posts` | `Id`, `tenant_id`, `job_id`, `platform` (`varchar(32)`), `status` (`varchar(32)`), `external_url` (`varchar(500)?`), `last_error` (`varchar(2000)?`), `posted_at` (`datetime(6)?`) | Unique `(tenant_id, job_id, platform)`, FK → `jobs` Cascade | `JobService`, `PlatformPostingService`, `LinkedInAutoPostService` | `PlatformPostingService`, `LinkedInAutoPostService` |
| 10 | `applications` | `Id`, `tenant_id`, `job_id`, `application_code` (`varchar(32)`), `full_name` (`varchar(150)`), `email` (`varchar(255)`), `email_normalized` (`varchar(255)`), `total_experience_years` (`decimal(4,1)`), `skills_text` (`varchar(500)`), `resume_file_id` (`bigint`), `cover_letter_file_id` (`bigint`), `consent_accepted_at` (`datetime(6)`), `status` (`varchar(32)`), `source_label` (`varchar(40)`), `utm_source` (`varchar(128)?`), `utm_medium` (`varchar(128)?`), `utm_campaign` (`varchar(128)?`), `evaluation_rating` (`int?`), `evaluation_note` (`varchar(1000)?`), `created_at` (`datetime(6)`) | Unique `(tenant_id, job_id, email_normalized)` & `(tenant_id, application_code)`, Index `(tenant_id, job_id, status, source_label)`, FK → `jobs` Cascade | `PublicApplyService`, `AdminApplicationsService`, `InterviewService`, `EvaluationService` | `AdminApplicationsService`, `EmailService`, `InterviewService`, `EvaluationService`, `OnboardingService` |
| 11 | `application_status_history` | `Id`, `tenant_id`, `application_id`, `from_status` (`varchar(32)?`), `to_status` (`varchar(32)`), `note` (`varchar(500)?`), `changed_by` (`varchar(100)`), `changed_at` (`datetime(6)`) | Index `(tenant_id, application_id, changed_at)`, FK → `applications` Cascade | `PublicApplyService`, `AdminApplicationsService`, `InterviewService`, `EvaluationService` | `AdminApplicationsRepository` (`CandidateDetailDto`) |
| 12 | `email_connections` | `Id`, `tenant_id`, `host` (`varchar(255)`), `port` (`int`), `security` (`varchar(20)`), `username` (`varchar(255)`), `encrypted_password` (`varchar(1024)`), `from_name` (`varchar(200)`), `from_address` (`varchar(255)`), `last_test_at` (`datetime(6)?`), `last_test_ok` (`tinyint(1)?`) | Unique `(tenant_id)` | `EmailService` | `EmailService`, `InterviewService`, `EvaluationService`, `OutboxEmailProcessor` |
| 13 | `email_templates` | `Id`, `tenant_id`, `template_type` (`varchar(40)`), `name` (`varchar(120)`), `subject` (`varchar(255)`), `body_html` (`longtext`), `updated_at` (`datetime(6)`) | Unique `(tenant_id, template_type)` | `EmailService` (lazy seed + edit) | `EmailService` |
| 14 | `email_outbox` | `Id`, `tenant_id`, `email_type` (`varchar(40)`), `application_id` (`bigint?`), `to_email` (`varchar(255)`), `subject` (`varchar(255)`), `body_html` (`longtext`), `status` (`varchar(24)`), `attempts` (`int`), `last_error` (`varchar(2000)?`), `queued_at` (`datetime(6)`), `next_attempt_at` (`datetime(6)`), `sent_at` (`datetime(6)?`), `idempotency_key` (`varchar(160)`) | Unique `(tenant_id, idempotency_key)`, Indexes `(status, next_attempt_at, queued_at)` & `(tenant_id, queued_at)` | `EmailService`, `InterviewService`, `EvaluationService`, `OutboxEmailProcessor` | `OutboxEmailProcessor`, `EmailService`, `HealthController` |
| 15 | `google_connections` | `Id`, `tenant_id`, `account_email` (`varchar(255)`), `encrypted_refresh_token` (`varchar(2048)`), `connected_at` (`datetime(6)`) | Unique `(tenant_id)` | `GoogleConnectionService` | `GoogleConnectionService`, `InterviewService`, `EmailService` (checklist) |
| 16 | `linkedin_connections` | `Id`, `tenant_id`, `member_id` (`varchar(128)`), `display_name` (`varchar(200)`), `account_email` (`varchar(255)?`), `encrypted_access_token` (`varchar(4096)`), `encrypted_refresh_token` (`varchar(4096)?`), `access_token_expires_at` (`datetime(6)`), `connected_at` (`datetime(6)`) | Unique `(tenant_id)` | `LinkedInConnectionService`, `LinkedInAutoPostService` (token refresh) | `LinkedInConnectionService`, `LinkedInAutoPostService` |
| 17 | `linkedin_post_templates` | `Id`, `tenant_id`, `name` (`varchar(120)`), `caption_template` (`longtext`), `image_svg_template` (`longtext`), `visual_config_json` (`longtext`), `updated_at` (`datetime(6)`) | Unique `(tenant_id)` | `LinkedInTemplateService` | `LinkedInTemplateService` |
| 18 | `interviews` | `Id`, `tenant_id`, `job_id`, `mode` (`varchar(20)`), `starts_at_utc` (`datetime(6)`), `ends_at_utc` (`datetime(6)`), `address` (`varchar(500)?`), `meeting_link` (`varchar(500)?`), `google_event_id` (`varchar(200)?`), `created_at` (`datetime(6)`) | Index `(tenant_id, job_id, starts_at_utc)`, FK → `jobs` Cascade | `InterviewService` | `GoogleAndInterviewRepository` (`InterviewScheduleComponent`) |
| 19 | `interview_candidates` | `Id`, `tenant_id`, `interview_id`, `application_id`, `outbox_id` (`bigint?`) | Unique `(tenant_id, interview_id, application_id)`, FKs → `interviews`, `applications` Cascade | `InterviewService` | `GoogleAndInterviewRepository` |
| 20 | `offers` | `Id`, `tenant_id`, `application_id`, `joining_date` (`date`), `subject` (`varchar(255)`), `body_html` (`longtext`), `outbox_id` (`bigint?`), `sent_at` (`datetime(6)`) | Unique `(tenant_id, application_id)`, FK → `applications` Cascade | `EvaluationService.HireAsync` | `EvaluationAndOnboardingRepository` (`OnboardingCaseListItemDto` joiningDate) |
| 21 | `onboarding_cases` | `Id`, `tenant_id`, `application_id`, `status` (`varchar(24)`), `created_at` (`datetime(6)`), `completed_at` (`datetime(6)?`) | Unique `(tenant_id, application_id)`, FK → `applications` Cascade | `EvaluationService.HireAsync`, `OnboardingService.CompleteCaseAsync` | `OnboardingService` |
| 22 | `onboarding_documents` | `Id`, `tenant_id`, `case_id`, `doc_type` (`varchar(24)`), `status` (`varchar(24)`), `remark` (`varchar(500)?`), `verified_by` (`varchar(200)?`), `verified_at` (`datetime(6)?`) | Unique `(tenant_id, case_id, doc_type)`, FK → `onboarding_cases` Cascade | `EvaluationService.HireAsync`, `OnboardingService` | `OnboardingService`, `EvaluationAndOnboardingRepository` |
| 23 | `onboarding_document_files` | `Id`, `tenant_id`, `document_id`, `file_id` | Unique `(tenant_id, document_id, file_id)`, FKs → `onboarding_documents`, `files` Cascade | `OnboardingService.UploadDocumentFileAsync` | `EvaluationAndOnboardingRepository` |

---

### 2.6 Authentication, Authorization, Multi-Tenancy & Security

1. **Cookie Session Authentication (No JWT in `localStorage`):** `AuthController` signs in HR users via ASP.NET Core Cookie Authentication (`platform.session`). The cookie is `HttpOnly` (JavaScript cannot read or steal it), `SameSite=Lax`, and has an 8-hour sliding expiration. Inside the cookie are encrypted server-signed claims: `ClaimTypes.NameIdentifier` (`UserId`), `"tenant_id"`, and `"tenant_slug"`.
2. **Double-Submit CSRF Protection:** Alongside `platform.session`, the server issues a non-HttpOnly cookie `platform.csrf`. Whenever the Angular HR Portal sends `POST`, `PUT`, `PATCH`, or `DELETE`, `apiInterceptor` copies `platform.csrf` into header `x-csrf-token`. `TenantAndCsrfMiddleware` compares cookie and header using constant-time `CryptographicOperations.FixedTimeEquals`—returning `403 CSRF_INVALID` on mismatch. Because a malicious third-party website cannot read cookies on your domain, it cannot forge the `x-csrf-token` header.
3. **Brute-Force & Spam Protection:**
   - **HR Login Throttling (`LoginThrottleService`):** 5 failed login attempts per `(IP, normalizedEmail)` within 15 minutes block further login tries for 15 minutes (`429 RATE_LIMITED`). Unknown emails and wrong passwords return identical `401 INVALID_CREDENTIALS` text.
   - **Public Apply Protection (`ApplyRateLimiter` + Honeypot):** Limits public submissions to 20 per 15 minutes per IP (`429`), rejects invisible bot-filled `websiteHoneypot` values (`400`), and enforces unique `(tenant_id, job_id, email_normalized)` (`409 DUPLICATE_APPLICATION`).
4. **Multi-Tenancy Isolation:**
   - **Admin Routes (`/api/v1/admin/*`):** `TenantAndCsrfMiddleware` reads `tenant_id` and `tenant_slug` strictly from the authenticated server cookie—clients can **never** spoof another company's ID.
   - **Public Routes (`/api/v1/public/*`):** Middleware reads `x-tenant-slug` header, looks up an active tenant (`404 TENANT_NOT_FOUND` if invalid/inactive), and sets `ITenantContext`.
   - **Database Defense-in-Depth:** `PlatformDbContext` applies automatic query filters on all 22 `ITenantOwned` entities (`(long?)e.TenantId == CurrentTenantId`) and auto-stamps `TenantId` on inserts—guarded by `TenantQueryFilterReflectionTests`.
5. **Dynamic Per-Tenant CORS:** Admin endpoints allow only `Cors:PortalOrigin` (`http://localhost:4300`) with credentials. Public endpoints use `PublicTenantCorsPolicyProvider` (`PublicTenantPolicy`), checking `tenant_origins` in MySQL for the requested `x-tenant-slug` (e.g., `http://localhost:4000`, `https://pravion-web.akshmistry00.workers.dev`) without allowing arbitrary wildcard origins.
6. **Encryption at Rest, Upload Magic Bytes & XSS Defense:**
   - `AesGcmEncryptionService` encrypts SMTP passwords, Google refresh tokens, LinkedIn access/refresh tokens, and OAuth `state` payloads using AES-256-GCM (`v1:Base64(nonce+tag+ciphertext)`).
   - `FileSignatureChecker` verifies `%PDF-` / PNG / JPEG magic bytes on uploads, and `LocalFileStore` guards against `../` path traversal.
   - `HtmlSanitizerService` strips `<script>`, event handlers, and `javascript:` links before storing HTML job descriptions or email templates, and `TemplateRenderer` HTML-encodes placeholder substitutions.

---

### 2.7 Environment Variables & Configuration Keys

> **Security Rule:** No secret values, passwords, or private keys appear below—only configuration variable names and their purposes.

| Variable / Config Key | Layer / Project | Purpose & Behavior | Used In |
|---|---|---|---|
| `ConnectionStrings__Default` (`ConnectionStrings:Default`) | Backend / EF CLI | MySQL 8 connection string (`Server`, `Port`, `Database`, `Uid`, `Pwd`). Falls back to local port-`3308` dev MySQL in Dev. | `DependencyInjection.cs` (`Infrastructure`), `PlatformDbContextFactory.cs`, `.env`, `appsettings.Development.json` |
| `Encryption__Key` (`Encryption:Key`) | Backend / Crypto | Base64-encoded 32-byte key for AES-256-GCM secrets & OAuth `state`. Ephemeral in Dev/Testing if unset; **required** in Production. | `DependencyInjection.cs` (`Infrastructure`), `PlatformWebApplicationFactory.cs`, `.env` |
| `Storage__Root` (`Storage:Root`) | Backend / Storage | Root directory where tenant resumes, cover letters, logos, and onboarding docs are written (default `./storage`). | `DependencyInjection.cs` (`Infrastructure`), `.env` |
| `Cors__PortalOrigin` (`Cors:PortalOrigin`) | Backend / CORS & OAuth | Allowed origin of the HR Portal SPA (default `http://localhost:4300`) and base redirect target after Google/LinkedIn OAuth callbacks. | `Program.cs`, `AdminGoogleController.cs`, `AdminLinkedInController.cs`, `appsettings.json`, `.env` |
| `Email__OutboxPollMs` (`Email:OutboxPollMs`) | Backend / Worker | Polling interval in milliseconds for `OutboxEmailBackgroundService` (default `3000`). | `OutboxEmailBackgroundService.cs` |
| `Email__PacingPerSecond` (`Email:PacingPerSecond`) | Backend / Worker | Maximum outbound emails per second per tenant in a batch (default `2`; `.env.example` sets `1`). | `OutboxEmailBackgroundService.cs`, `.env` |
| `Google__ClientId` (`Google:ClientId`) | Backend / Google OAuth | Google Cloud OAuth 2.0 Client ID for Calendar & Meet integration. | `GoogleOAuthClient.cs`, `.env` |
| `Google__ClientSecret` (`Google:ClientSecret`) | Backend / Google OAuth | Google Cloud OAuth 2.0 Client Secret. | `GoogleOAuthClient.cs`, `.env` |
| `Google__RedirectUri` (`Google:RedirectUri`) | Backend / Google OAuth | Registered callback URI (default `http://localhost:3100/api/v1/admin/settings/google/callback`). | `GoogleOAuthClient.cs`, `.env` |
| `LinkedIn__ClientId` (`LinkedIn:ClientId`) | Backend / LinkedIn OAuth | LinkedIn Developer App Client ID. | `LinkedInOAuthClient.cs`, `.env` |
| `LinkedIn__ClientSecret` (`LinkedIn:ClientSecret`) | Backend / LinkedIn OAuth | LinkedIn Developer App Client Secret. | `LinkedInOAuthClient.cs`, `.env` |
| `LinkedIn__RedirectUri` (`LinkedIn:RedirectUri`) | Backend / LinkedIn OAuth | Registered LinkedIn callback URI (default `http://localhost:3100/api/v1/admin/settings/linkedin/callback`). | `LinkedInOAuthClient.cs`, `.env` |
| `LinkedIn__ApiVersion` (`LinkedIn:ApiVersion`) | Backend / LinkedIn REST | LinkedIn `Linkedin-Version` header value (default `202610`). | `LinkedInPostClient.cs` |
| `Seed__TenantSlug` (`Seed:TenantSlug`) | Backend / Seeder | Initial company tenant slug seeded during `--seed` (e.g., `pravion`). | `DatabaseSeeder.cs`, `.env` |
| `Seed__HrEmail` (`Seed:HrEmail`) | Backend / Seeder | Initial HR admin login email seeded during `--seed`. | `DatabaseSeeder.cs`, `.env` |
| `Seed__HrPassword` (`Seed:HrPassword`) | Backend / Seeder | Initial HR admin password hashed via PBKDF2 during `--seed` (or `--reset-seed-password`). | `DatabaseSeeder.cs`, `.env` |
| `ASPNETCORE_ENVIRONMENT` | Backend / Host | Enables `.env` loading, OpenAPI docs, `SameAsRequest` cookies, and dev crypto fallback in `Development`. | `Program.cs`, `DependencyInjection.cs`, `launchSettings.json` |
| `Urls` | Backend / Host | Kestrel listening URL (`http://localhost:3100` in Development). | `appsettings.Development.json` |
| `HR_PORTAL_URL`, `API_BASE_URL`, `CAREER_SITE_URL`, `MAILPIT_API_URL`, `SEED_HR_EMAIL`, `SEED_HR_PASSWORD` | Playwright E2E | Override target URLs & credentials when running E2E browser tests (`e2e/`). | `e2e/playwright.config.ts`, `e2e/tests/recruitment-flow.spec.ts` |
| `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD` | Docker Compose | Initializes local MySQL 8 container credentials on port `3308`. | `docker-compose.yml` |
| `TENANT_SLUG`, `SSR_PLATFORM_API_BASE_URL`, `PUBLIC_PLATFORM_API_BASE_URL`, `PLATFORM_ADMIN_URL`, `PUBLIC_SITE_URL` | Companion Career Site (Cloudflare) | Configures the deployed `Pravion technologies` Angular SSR Worker to point to the Platform API (`https://.../api/v1` via Cloudflare Tunnel or production host) with header `x-tenant-slug`. | `Pravion technologies/apps/web/wrangler.jsonc`, `server.cloudflare.ts`, `runtime-config.service.ts` |

---

## PART 3: TECH STACK

### 3.1 Complete Technology Inventory with Versions

Every language, framework, library, database, dev tool, and integration observed in the repository and companion career website configuration files:

- **Backend Runtime & Language:**
  - **.NET SDK `10.0.100`** (`global.json`, `TargetFramework: net10.0` in `Directory.Build.props`)
  - **C#** (with `Nullable: enable`, `ImplicitUsings: enable`, `TreatWarningsAsErrors: true`, `AnalysisLevel: latest`)
  - **ASP.NET Core (`net10.0`)** — Web API controllers, Cookie Authentication, CORS middleware, OpenAPI (`Microsoft.AspNetCore.OpenApi` `10.0.15`)
- **Backend Libraries (`*.csproj` & `dotnet-tools.json`):**
  - **Entity Framework Core & Pomelo MySQL (`Pomelo.EntityFrameworkCore.MySql` `9.0.0`, `Microsoft.EntityFrameworkCore.Design` `9.0.0`, `MySqlConnector` `2.6.2`, `dotnet-ef` `9.0.0`)**
  - **FluentValidation `12.2.0`**
  - **Microsoft.Extensions.DependencyInjection.Abstractions `11.0.0`**
  - **Serilog.AspNetCore `11.0.1`** (with `CompactJsonFormatter` structured console logging)
  - **MailKit `5.0.0`** (SMTP client over `STARTTLS`, `SSL`, or `NONE`)
  - **HtmlSanitizer (`Ganss.Xss.HtmlSanitizer` `11.0.75`)** (pulls in `AngleSharp` for HTML parsing)
  - **Microsoft.Extensions.Identity.Core `11.0.0`** (`PasswordHasher<object>` PBKDF2 hashing)
  - **Svg.Skia `5.2.5`** (brings `SkiaSharp` & `HarfBuzzSharp` to rasterize SVG job cards to PNG bytes)
- **Frontend — HR Portal (`web/hr-portal/package.json`):**
  - **TypeScript `~5.9.2`** (`strict: true`, `ES2022`)
  - **Angular `^21.2.0`** (`@angular/core`, `@angular/common`, `@angular/compiler`, `@angular/forms`, `@angular/platform-browser`, `@angular/router`, `@angular/cdk` — drag-and-drop + focus trapping `A11yModule`)
  - **Angular CLI & Build `^21.2.31`** (`@angular/build:application`)
  - **RxJS `~7.8.0`** & **`tslib` `^2.3.0`**
  - **Tailwind CSS `^4.1.0`** (`@tailwindcss/postcss ^4.1.0`, `postcss ^8.5.0`)
  - **Prettier `^3.8.1`**
- **Companion Career Website (`Pravion technologies/apps/web/package.json`):**
  - **Angular `^21.2.0`** + **`@angular/ssr` `^21.2.31`** + **`@angular/material` `^21.2.0`**
  - **Express `^5.1.0`** (local Node SSR server)
  - **Wrangler `^4.170.0`** + **Cloudflare Workers (`nodejs_compat`, `compatibility_date: 2026-12-03`)** & **`cloudflared`** (Quick Tunnel)
- **Databases, Containers & Email Testing:**
  - **MySQL `8.0`** (Docker `mysql:8.0`, `utf8mb4` / `utf8mb4_unicode_ci`)
  - **Mailpit (`axllent/mailpit:latest`)** (Docker local SMTP server + web inbox)
  - **Docker Compose** (`docker-compose.yml`)
- **Automated Testing Tools (`tests/*.csproj`, `web/hr-portal/package.json`, `e2e/package.json`):**
  - **xUnit**, **FluentAssertions `7.2.0`**, **NSubstitute**, **Microsoft.AspNetCore.Mvc.Testing `10.0.15`**, **Testcontainers.MySql**, **Respawn**, **coverlet.collector**, **NJsonSchema `11.6.2`**
  - **Vitest `^4.0.8`** (`jsdom ^28.0.0`, `@testing-library/angular ^19.6.0`, `@testing-library/dom ^10.4.0`)
  - **Playwright (`@playwright/test ^1.50.0`)**

---

### 3.2 Detailed Explanation of Every Technology

1. **.NET 10 SDK (`10.0.100`) & C#**
   - **What it is:** Microsoft's cross-platform runtime and programming language for building fast backend servers and APIs.
   - **Why used:** Enforces compile-time type safety (`TreatWarningsAsErrors: true`), modern C# records for concise DTOs, and first-class Dependency Injection and Background Services.
   - **Where/how used:** Powers all 4 projects under `src/` (`Platform.Domain`, `Platform.Application`, `Platform.Infrastructure`, `Platform.Api`) and 4 `.NET` test projects under `tests/`.
2. **ASP.NET Core Web API + Cookie Auth + OpenAPI (`10.0.15`)**
   - **What it is:** The web framework inside `.NET` that listens for HTTP requests, parses JSON/multipart forms, enforces authentication cookies, and runs middleware.
   - **Why used:** Provides built-in cookie encryption (`HttpOnly`), dynamic `ICorsPolicyProvider` for multi-tenant public origins, and minimal boilerplate controllers.
   - **Where/how used:** Configured in `src/Platform.Api/Program.cs`; powers all 13 controllers under `src/Platform.Api/Controllers/`, custom middleware under `src/Platform.Api/Middleware/`, and `PublicTenantCorsPolicyProvider.cs`.
3. **Entity Framework Core + Pomelo MySQL (`9.0.0`) & MySqlConnector (`2.6.2`)**
   - **What it is:** An **ORM** (Object-Relational Mapper — a translator letting C# developers query MySQL tables using strongly typed C# classes instead of error-prone string SQL everywhere).
   - **Why used:** Tracks schema changes safely via migrations (`Migrations/`) and enforces automatic multi-tenant isolation globally (`HasQueryFilter`).
   - **Where/how used:** `PlatformDbContext.cs`, `PlatformDbContextFactory.cs`, `DatabaseSeeder.cs`, `Migrations/*`, and all 14 repository files (`Repositories/*.cs`). Note `CounterService.cs` and `OutboxEmailProcessor.cs` drop to raw MySQL SQL (`FOR UPDATE` / `FOR UPDATE SKIP LOCKED`) where strict row locking is required.
4. **MySQL `8.0` (`mysql:8.0`)**
   - **What it is:** A relational database organized into linked tables with strict columns and indexes.
   - **Why used:** Supports ACID transactions, JSON columns (`skills_json`, `platforms_json`), `utf8mb4` emoji/Unicode text, and `FOR UPDATE SKIP LOCKED` needed for reliable counter sequences and email queues.
   - **Where/how used:** Runs on `127.0.0.1:3308` via `docker-compose.yml` (`job-platform-mysql`) and stores all 23 tables defined in `PlatformDbContext.cs`.
5. **FluentValidation (`12.2.0`)**
   - **What it is:** A C# library for writing readable validation rules on incoming API payloads.
   - **Why used:** Produces clean, consistent field-level error dictionaries (`ApiErrorResponse`) separately from controllers and business logic.
   - **Where/how used:** `AuthValidators.cs`, `JobValidators.cs`, `SetupValidators.cs`, and `EmailValidators.cs`; registered in `Platform.Application/DependencyInjection.cs`.
6. **Serilog (`Serilog.AspNetCore` `11.0.1`)**
   - **What it is:** A structured logging library that writes machine-readable JSON logs instead of plain unstructured text.
   - **Why used:** Makes logs searchable by `CorrelationId` across HTTP requests and background workers.
   - **Where/how used:** Configured in `src/Platform.Api/Program.cs` using `CompactJsonFormatter`, enriched per request by `CorrelationIdMiddleware.cs`.
7. **MailKit (`5.0.0`)**
   - **What it is:** An industry-standard .NET SMTP email client library.
   - **Why used:** Supports `STARTTLS`, `SSL`, and `NONE` authentication reliably with explicit socket timeouts.
   - **Where/how used:** `src/Platform.Infrastructure/Email/MailKitEmailSender.cs`, invoked by `OutboxEmailProcessor.cs` and `EmailService.SendTestEmailAsync`.
8. **Mailpit (`axllent/mailpit:latest`)**
   - **What it is:** A local fake SMTP server with a web inbox UI (`http://localhost:8025`).
   - **Why used:** Captures every confirmation, shortlist, interview, test, and offer email locally during development and Playwright E2E tests without sending spam to real inboxes.
   - **Where/how used:** Configured in `docker-compose.yml` on SMTP port `1025` and Web UI/API port `8025`; queried by `e2e/tests/recruitment-flow.spec.ts`.
9. **Ganss.Xss.HtmlSanitizer (`11.0.75`)**
   - **What it is:** An HTML parser and cleaner that strips unsafe tags (`<script>`, `<iframe>`) and inline JavaScript (`onclick=`).
   - **Why used:** Prevents stored Cross-Site Scripting (XSS) when job descriptions and email templates containing rich HTML are saved and rendered.
   - **Where/how used:** `src/Platform.Infrastructure/Security/HtmlSanitizerService.cs`, called by `JobService`, `EmailService`, `InterviewService`, and `EvaluationService`.
10. **Microsoft.Extensions.Identity.Core (`11.0.0`)**
    - **What it is:** ASP.NET Core's built-in salted PBKDF2 password hashing component.
    - **Why used:** Protects stored HR passwords against rainbow-table and brute-force attacks without rolling custom cryptography.
    - **Where/how used:** `src/Platform.Infrastructure/Security/PasswordHashService.cs`, called by `DatabaseSeeder.cs` and `AuthService.cs`.
11. **Svg.Skia (`5.2.5`) & SkiaSharp**
    - **What it is:** A 2D graphics rasterizer that reads vector SVG text (`<svg>...</svg>`) and draws pixel-accurate PNG images.
    - **Why used:** LinkedIn requires raster images (PNG/JPEG), not raw SVG files. Generating dynamic SVG templates in C# and converting them via `Svg.Skia` produces sharp 1200×627 branded job cards with zero browser/Canvas dependency on the backend.
    - **Where/how used:** `src/Platform.Infrastructure/LinkedIn/SvgImageRenderer.cs`, called by `LinkedInTemplateService.cs` for previews and `LinkedInAutoPostService.cs` for publishing.
12. **AES-256-GCM (`System.Security.Cryptography.AesGcm`)**
    - **What it is:** Authenticated symmetric encryption ensuring secrets can only be read with the server's `Encryption:Key` and detecting any tampering.
    - **Why used:** Third-party credentials (SMTP passwords, Google refresh tokens, LinkedIn tokens) and OAuth `state` parameters must be recoverable by the server—unlike one-way password hashes.
    - **Where/how used:** `src/Platform.Infrastructure/Security/AesGcmEncryptionService.cs`, backed by `Encryption__Key`.
13. **Angular (`^21.2.0`), TypeScript (`~5.9.2`) & RxJS (`~7.8.0`)**
    - **What it is:** Google's structured web UI framework using standalone components, reactive Signals, and TypeScript strict typing.
    - **Why used:** Ideal for complex data-heavy admin workflows (multi-step job forms, searchable CDK tables, live HTML email previews, onboarding verification checklists).
    - **Where/how used:** Entire `web/hr-portal/src/` frontend (`app.routes.ts`, `auth.service.ts`, `api.interceptor.ts`, `data-table.component.ts`, and all feature screens) and companion Career Website `Pravion technologies/apps/web`.
14. **Angular CDK (`@angular/cdk`) & Tailwind CSS (`^4.1.0`)**
    - **What it is:** Angular's official accessibility/interaction primitives (focus trapping, drag-and-drop) paired with Tailwind's utility-first CSS system.
    - **Why used:** Powers column drag-and-drop & grouping in `DataTableComponent`, modal focus trapping in `ConfirmDialogComponent`, and rapid consistent UI styling in `styles.css`.
    - **Where/how used:** `data-table.component.ts`, `confirm-dialog.component.ts`, `posted-jobs.component.ts`, and `styles.css`.
15. **Google OAuth 2.0 & Calendar API v3**
    - **What it is:** Google's authorization flow and Calendar REST endpoint for creating events with Google Meet conferencing (`conferenceData`).
    - **Why used:** Automates generating a unique Google Meet video call URL whenever HR schedules an Online interview.
    - **Where/how used:** `GoogleOAuthClient.cs`, `GoogleCalendarService.cs`, `GoogleConnectionService.cs`, `AdminGoogleController.cs`, and `InterviewService.cs`.
16. **LinkedIn OAuth 2.0 (OpenID Connect) & LinkedIn REST Posts/Images API (`202610`)**
    - **What it is:** LinkedIn's identity (`openid profile email`) and feed sharing (`w_member_social`) REST endpoints.
    - **Why used:** Enables automatic LinkedIn feed posts containing a generated PNG job card, custom caption, and tracked `src=linkedin` apply link directly upon job confirmation.
    - **Where/how used:** `LinkedInOAuthClient.cs`, `LinkedInPostClient.cs`, `LinkedInConnectionService.cs`, `LinkedInAutoPostService.cs`, and `AdminLinkedInController.cs`.
17. **Cloudflare Workers (`wrangler` `^4.170.0`) & Cloudflare Tunnel (`cloudflared`)**
    - **What it is:** Edge SSR JavaScript hosting (`pravion-web`) plus a secure outbound tunnel forwarding a public `https://*.trycloudflare.com` URL to the local API port (`3100`).
    - **Why used:** Allows the live public Career Website (`https://pravion-web.akshmistry00.workers.dev`) to fetch live jobs from and submit candidate applications directly into the local `.NET` + MySQL backend.
    - **Where/how used:** `Pravion technologies/apps/web/wrangler.jsonc`, `src/server.cloudflare.ts`, and backend `DatabaseSeeder.cs` (`tenant_origins`).
18. **Testing Stack (`xUnit`, `NSubstitute`, `Testcontainers`, `Respawn`, `NJsonSchema`, `Vitest`, `Playwright`)**
    - **What it is:** Full automated quality suite spanning unit logic, JSON contract validation, disposable MySQL Docker API tests, Angular component tests, and real Chromium browser flows.
    - **Why used:** Lets the team modify business logic or templates confidently without breaking API contracts, tenant isolation, or email/interview workflows.
    - **Where/how used:** `tests/` (4 .NET test projects), `web/hr-portal/**/*.spec.ts`, and `e2e/`.

---

### 3.3 Tech Stack Summary Table

| Technology | Category | Used For | Key Files |
|---|---|---|---|
| **.NET `10.0` / C#** | Backend Language & Runtime | All domain models, business logic, API controllers, background workers | `Directory.Build.props`, `global.json`, `src/Platform.*/*.csproj` |
| **ASP.NET Core Web API** | Backend Web Framework | REST endpoints, cookie auth, CSRF middleware, dynamic CORS | `src/Platform.Api/Program.cs`, `Controllers/*.cs`, `Middleware/*.cs` |
| **MySQL `8.0` + Pomelo EF Core `9.0`** | Database & ORM | Persistent 23-table storage, migrations, tenant query filters, atomic locks | `docker-compose.yml`, `PlatformDbContext.cs`, `Migrations/*`, `Repositories/*` |
| **FluentValidation `12.2`** | Backend Validation | Input validation rules returning field-level `400` JSON errors | `AuthValidators.cs`, `JobValidators.cs`, `SetupValidators.cs`, `EmailValidators.cs` |
| **Serilog `11.0`** | Logging / Observability | Structured JSON logging tagged with `X-Correlation-Id` | `Program.cs`, `CorrelationIdMiddleware.cs` |
| **MailKit `5.0` & Mailpit** | Email Delivery & Dev Testing | Sending SMTP emails from Outbox (`STARTTLS`/`SSL`/`NONE`) & local inbox capture | `MailKitEmailSender.cs`, `OutboxEmailProcessor.cs`, `docker-compose.yml` |
| **Svg.Skia `5.2.5`** | Image Rasterization | Converting 1200×627 SVG LinkedIn job card templates into PNG bytes | `SvgImageRenderer.cs`, `LinkedInTemplateRenderer.cs` |
| **AES-256-GCM & PBKDF2** | Security / Cryptography | Encrypting SMTP & OAuth secrets at rest; hashing HR passwords | `AesGcmEncryptionService.cs`, `PasswordHashService.cs` |
| **HtmlSanitizer `11.0`** | Security / Sanitization | Stripping malicious `<script>`/event tags from HTML inputs | `HtmlSanitizerService.cs` |
| **Google OAuth & Calendar v3** | Third-Party Integration | Linking HR Google account & minting Google Meet interview links | `GoogleOAuthClient.cs`, `GoogleCalendarService.cs`, `AdminGoogleController.cs` |
| **LinkedIn OAuth & REST API** | Third-Party Integration | Linking HR LinkedIn account & publishing PNG job cards + tracked captions | `LinkedInOAuthClient.cs`, `LinkedInPostClient.cs`, `AdminLinkedInController.cs` |
| **Angular `21.2` + Tailwind `4.1`** | Frontend SPA Framework | Full HR Admin Portal UI, signal state, CDK tables, live previews | `web/hr-portal/package.json`, `src/app/**/*`, `src/styles.css` |
| **Angular SSR + Cloudflare Workers** | Public Website & Edge Hosting | Live public Careers portal, SEO sitemap, Quick Tunnel API bridge | `Pravion technologies/apps/web/wrangler.jsonc`, `server.cloudflare.ts` |
| **xUnit, Testcontainers, Vitest, Playwright** | Automated Testing | Domain/App/Contract/MySQL API tests, frontend unit specs, browser E2E | `tests/**/*`, `web/hr-portal/**/*.spec.ts`, `e2e/**/*` |

---

## PART 4: ADDITIONS AND INTEGRATIONS

Every integration and major automated capability added on top of basic CRUD job management is documented below based on direct inspection of the codebase.

### 4.1 LinkedIn OAuth, PNG Job Card Template Engine & Auto-Posting

1. **What it is & why added:** Eliminates manual graphic design and copy-pasting when publishing jobs to LinkedIn. Whenever HR connects their LinkedIn account and checks **LinkedIn** while creating/confirming a job, the platform automatically generates a customized `1200×627` PNG job card containing the Job ID, Designation, Experience Required, Location, Department, Skills, and Company Name, pairs it with a customized caption containing the tracked Career Website application link (`?src=linkedin&utm_source=linkedin`), and publishes the post directly to the connected LinkedIn feed.
2. **Files created or modified:**
   - **Domain & DB:** `src/Platform.Domain/Entities/LinkedInConnection.cs`, `LinkedInPostTemplate.cs`, updated `JobPlatformPost.cs` (`LastError`), migration `20261209141028_AddLinkedInIntegration.cs`.
   - **Application:** `Common/Interfaces/ILinkedInContracts.cs`, `Features/LinkedIn/LinkedInDtos.cs`, `LinkedInConnectionService.cs`, `LinkedInTemplateRenderer.cs`, `LinkedInTemplateService.cs`, `LinkedInAutoPostService.cs`; updated `JobService.cs` (`ConfirmJobAsync` trigger), `PlatformPostingDtos.cs` (`ApplyLinkBuilder.BuildApplyUrl`), `PlatformPostingService.cs` (`ListingText` uses rendered LinkedIn caption), `DependencyInjection.cs`.
   - **Infrastructure & API:** `Platform.Infrastructure/LinkedIn/LinkedInOAuthClient.cs`, `LinkedInPostClient.cs`, `SvgImageRenderer.cs`, `Persistence/Repositories/LinkedInRepository.cs`, `Platform.Api/Controllers/AdminLinkedInController.cs`, `.env` / `.env.example`, `docs/runbook.md`.
   - **Frontend (`web/hr-portal`):** `features/linkedin/linkedin-api.service.ts`, `linkedin-template.component.ts` (+ `.spec.ts`), updated `setup.component.ts` (LinkedIn tab), `platform-posting.component.ts` (PNG preview, download, direct Publish button, `lastError` display), `app.routes.ts`, `shell.component.ts`.
   - **Tests:** `Platform.Application.Tests/LinkedIn/LinkedInFeatureTests.cs`, `Platform.Api.IntegrationTests/Unit/LinkedInClientsTests.cs`.
3. **How it works step by step:**
   1. HR connects LinkedIn under **Setup → LinkedIn** (`AdminLinkedInController` → `LinkedInOAuthClient` with scopes `openid profile email w_member_social`). Encrypted tokens & `member_id` are stored in `linkedin_connections`.
   2. HR optionally customizes card colors, badge text, footer text, toggles, custom SVG, and caption under **Templates → LinkedIn Post Designer** (`/templates/linkedin`). Saving runs `SvgImageRenderer` test conversion so broken SVG is caught immediately.
   3. When a job with `JobPlatform.LINKEDIN` is confirmed (`POST /api/v1/admin/jobs/{id}/confirm`), `JobService` saves `JobPlatformPost` rows (`LINKEDIN = READY_TO_POST`) and calls `LinkedInAutoPostService.TryAutoPostOnConfirmAsync`.
   4. `LinkedInTemplateService` builds `{CareerSiteBaseUrl}/careers/{jobCode}/apply?src=linkedin&utm_source=linkedin` via `ApplyLinkBuilder.BuildApplyUrl`, renders the SVG card with job fields safely truncated & XML-escaped, rasterizes PNG via `SvgImageRenderer` (`Svg.Skia`), and renders the caption.
   5. `LinkedInPostClient` calls LinkedIn's 3-step media API (`initializeUpload` → `PUT` PNG → `POST /rest/posts` with `EscapeLittleText` so parentheses like `(JOB0003)` do not truncate the post).
   6. `JobPlatformPost` updates to `POSTED` with the live LinkedIn `ExternalUrl` (or `FAILED` + `LastError` without aborting job confirmation, allowing one-click retry via `POST /api/v1/admin/jobs/{id}/linkedin/publish`).
   7. When a LinkedIn user clicks the apply URL, `Pravion technologies`'s `AttributionService` captures `src=linkedin` / `utm_source=linkedin`, submits it to `PublicApplyController`, and `Application.DeriveSourceLabel` tags the candidate **`LinkedIn`** in HR Portal.
4. **Setup & keys required:** Create an app in LinkedIn Developers, enable **Sign In with LinkedIn using OpenID Connect** and **Share on LinkedIn**, register callback `http://localhost:3100/api/v1/admin/settings/linkedin/callback`, and set `LinkedIn__ClientId`, `LinkedIn__ClientSecret`, and `LinkedIn__RedirectUri` in `.env`.

### 4.2 Google Calendar & Google Meet Integration

1. **What it is & why added:** Automatically creates a real Google Meet conference call whenever HR schedules an **Online** interview, attaching one shared link across all candidates in a batch interview.
2. **Files involved:** `GoogleConnection.cs`, `Interview.cs`, `InterviewCandidate.cs`, `Common/Interfaces/IGoogleContracts.cs`, `Features/Interviews/GoogleConnectionService.cs`, `InterviewDtos.cs`, `InterviewService.cs`, `Google/GoogleOAuthClient.cs`, `Google/GoogleCalendarService.cs`, `Repositories/GoogleAndInterviewRepository.cs`, `Controllers/AdminGoogleController.cs`, `Controllers/AdminInterviewsController.cs`, frontend `interviews-api.service.ts`, `interview-email.component.ts`, `setup.component.ts`.
3. **How it works:**
   - **Setup:** HR connects Google (`GET /api/v1/admin/settings/google/connect`) with AES-GCM encrypted `state`; Google callback stores an AES-GCM encrypted refresh token in `google_connections`.
   - **Scheduling (`Online`):** `InterviewService` exchanges the refresh token for a short-lived access token via `GoogleOAuthClient`, converts the IST date/time to `Asia/Kolkata` offsets, calls Google Calendar API v3 (`?conferenceDataVersion=1&sendUpdates=none`) once, records `GoogleEventId` + `MeetingLink` on `interviews`, and queues personalized emails to all candidates in the batch.
   - **Important JSON casing fix verified in code:** `GoogleConnectionStatusDto` explicitly annotates `[property: JsonPropertyName("oauthConfigured")]` so `.NET`'s camelCase policy outputs `oauthConfigured` (matching Angular) instead of `oAuthConfigured`.
4. **Setup & keys required:** Set `Google__ClientId`, `Google__ClientSecret`, and `Google__RedirectUri` (`http://localhost:3100/api/v1/admin/settings/google/callback`) in `.env`. While the Google Cloud app is in Testing mode, add HR Google accounts under Test Users and click Reconnect in Setup roughly every 7 days when refresh tokens expire.

### 4.3 Transactional Email Outbox & Branded Template Engine

1. **What it is & why added:** Ensures HR emails (application confirmations, bulk shortlist notices, interview invites, offer letters) are personalized cleanly without unreplaced `{{tokens}}`, styled uniformly with the company's header/footer, and never lost if SMTP fails temporarily.
2. **Files involved:** `EmailConnection.cs`, `EmailTemplate.cs`, `EmailOutbox.cs`, `EmailDtos.cs`, `EmailValidators.cs`, `TemplateRenderer.cs`, `EmailService.cs`, `MailKitEmailSender.cs`, `OutboxEmailProcessor.cs`, `OutboxEmailBackgroundService.cs`, `EmailRepository.cs`, `AdminEmailAndTemplatesController.cs`, frontend `email-templates.component.ts`, `compose-email.component.ts`, `placeholder-palette.component.ts`.
3. **How it works:** Templates allow 16 strict `{{tokens}}` (`TemplateRenderer.cs`); values are HTML-encoded against XSS; bodies are wrapped in a branded HTML shell; rows enter `email_outbox` with unique `IdempotencyKey` strings (`confirm:...`, `shortlist:...`, `interview:...`, `offer:...`); and `OutboxEmailBackgroundService` drains due rows every 3 seconds with `FOR UPDATE SKIP LOCKED` and exponential retry backoff ($10s$, $20s$, max 3 attempts).
4. **Setup required:** Configure SMTP in HR Portal **Setup → Email** (locally use Mailpit `127.0.0.1` port `1025`, Security `NONE`; in production use Gmail `smtp.gmail.com` port `587`, `STARTTLS`, plus a Google App Password when 2-Step Verification is enabled).

### 4.4 Companion Career Website (`Pravion technologies`), Cloudflare Workers & Quick Tunnel

1. **What it is & why added:** The public-facing website (`C:\Users\Vihang Mistry\OneDrive\Desktop\Pravion technologies\apps\web`, hosted at `https://pravion-web.akshmistry00.workers.dev`) renders live jobs from this backend on `/careers` (SSR), serves job detail pages on `/careers/:jobId` (with JSON-LD structured data for SEO), generates `/sitemap.xml` dynamically, and lets candidates submit PDF applications on `/careers/:jobId/apply`.
2. **Files & connection architecture:**
   - **Backend side:** `PublicJobsController.cs`, `PublicApplyController.cs`, `TenantAndCsrfMiddleware.cs` (`x-tenant-slug`), `PublicTenantCorsPolicyProvider.cs`, and `DatabaseSeeder.cs` (seeds `http://localhost:4000`, `http://localhost:4200`, and `https://pravion-web.akshmistry00.workers.dev` in `tenant_origins`).
   - **Career Website side:** `wrangler.jsonc`, `src/server.cloudflare.ts`, `src/app/core/services/runtime-config.service.ts`, `attribution.service.ts` (`src` & `utm_*` tracking), `http-jobs-api.ts` (sends `x-tenant-slug: pravion`).
3. **How Cloudflare Workers connects to local `.NET` API:** A local `cloudflared tunnel --url http://localhost:3100` process creates a public HTTPS URL (currently `https://gossip-detroit-anticipated-nails.trycloudflare.com`), configured inside `wrangler.jsonc` (`SSR_PLATFORM_API_BASE_URL` and `PUBLIC_PLATFORM_API_BASE_URL`). Notice that if `cloudflared` restarts and receives a new `trycloudflare.com` hostname, `wrangler.jsonc` must be updated and redeployed (`npx wrangler deploy`)—or switched to a permanent named Cloudflare Tunnel / hosted API URL.

---

## PART 5: SETUP, RUN AND DEPLOYMENT GUIDE

### 5.1 Prerequisites & Local Environment Setup

1. **Install required tools:**
   - **.NET 10 SDK (`10.0.100`)** — pinned in `global.json`
   - **Node.js 22+ & npm (`10.9.3+`)**
   - **Docker Desktop** — runs MySQL 8, Mailpit, and Testcontainers integration tests
   - **Optional (for public Career Website live tunnel):** `cloudflared` CLI and `wrangler` CLI (`npm` inside `Pravion technologies/apps/web`)
2. **Create `.env` from `.env.example`:**
   - Copy `.env.example` to `.env` in the repository root (`c:\Users\Vihang Mistry\OneDrive\Desktop\Automated_Job_Posting\.env`).
   - Generate a random 32-byte Base64 string for `Encryption__Key` (e.g., `[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Maximum 256 }))` or OpenSSL `openssl rand -base64 32`).
   - Fill `Google__ClientId` / `Google__ClientSecret` and `LinkedIn__ClientId` / `LinkedIn__ClientSecret` if testing live Google Meet and LinkedIn publishing. Keep `.env` out of Git (`.gitignore` excludes `.env`).

### 5.2 Running the Full Stack Locally

Run commands in this exact startup order (also captured in `docs/runbook.md`):

1. **Start MySQL 8 & Mailpit via Docker Compose:**
   ```powershell
   docker compose up -d
   ```
   - MySQL 8 listens on `127.0.0.1:3308` (`job_platform` database).
   - Mailpit SMTP listens on `127.0.0.1:1025`; open Mailpit Web Inbox at `http://localhost:8025`.
2. **Run EF Core database migrations & seed initial HR account:**
   ```powershell
   dotnet run --project src/Platform.Api -- --seed
   ```
   - Pass `--reset-seed-password` only if you intentionally want to reset the seeded HR user's password back to `Seed__HrPassword`.
3. **Start the Platform API (`http://localhost:3100`):**
   ```powershell
   dotnet run --project src/Platform.Api --urls http://localhost:3100
   ```
   - Verify health in browser: `http://localhost:3100/health` should return HTTP `200` with `database: "Healthy"` and `queue: "Ready"`.
4. **Start the HR Portal (`http://localhost:4300`):**
   ```powershell
   cd web/hr-portal
   npm install
   npm start
   ```
   - Open `http://localhost:4300` and sign in with `Seed__HrEmail` / `Seed__HrPassword` from `.env`.
5. **Start the Companion Career Website locally (`http://localhost:4000`, optional alongside deployed Cloudflare Worker):**
   ```powershell
   cd "C:\Users\Vihang Mistry\OneDrive\Desktop\Pravion technologies\apps\web"
   npx ng serve --port 4000
   ```
   - Make sure `http://localhost:4000` (and `https://pravion-web.akshmistry00.workers.dev`) is listed under HR Portal **Setup → Website origins** and `CareerSiteBaseUrl` matches where you want candidate links to point.

### 5.3 Running All Automated Tests

- **Backend Pure Unit, Contract & Infrastructure Unit Tests (no Docker needed):**
  ```powershell
  dotnet test tests/Platform.Domain.Tests
  dotnet test tests/Platform.Application.Tests
  dotnet test tests/Platform.Contract.Tests
  dotnet test tests/Platform.Api.IntegrationTests --filter "Level=Unit"
  ```
- **Full Backend MySQL Integration Suite (requires Docker Desktop running for Testcontainers):**
  ```powershell
  dotnet test tests/Platform.Api.IntegrationTests
  ```
- **HR Portal Frontend Build & Vitest Suite:**
  ```powershell
  cd web/hr-portal
  npm run build
  npm test
  ```
- **End-to-End Playwright Suite (requires Docker + Platform API + HR Portal + Career Website running):**
  ```powershell
  cd e2e
  npm install
  npx playwright install chromium
  npm run test:e2e
  ```

### 5.4 Building & Deploying to Cloudflare Workers + Tunnel

Based on `Pravion technologies/apps/web/package.json` and `wrangler.jsonc`:
1. **Expose the local Platform API over HTTPS (dev/demo tunnel):**
   ```powershell
   cloudflared tunnel --url http://localhost:3100
   ```
   Copy the printed `https://<random>.trycloudflare.com` URL. *(For permanent production hosting, deploy `Platform.Api` to an HTTPS cloud host with a fixed domain so tunnel URLs never rotate.)*
2. **Update `Pravion technologies/apps/web/wrangler.jsonc`:**
   Set both `vars.SSR_PLATFORM_API_BASE_URL` and `vars.PUBLIC_PLATFORM_API_BASE_URL` to `<API_HTTPS_URL>/api/v1` and verify `vars.TENANT_SLUG` is `"pravion"`.
3. **Build & deploy the Career Website Worker:**
   ```powershell
   cd "C:\Users\Vihang Mistry\OneDrive\Desktop\Pravion technologies\apps\web"
   npm run deploy:cloudflare
   ```
   This runs `ng build --configuration=cloudflare`, bundles `dist/web/server/server.mjs` → `dist/worker.mjs` via esbuild, and runs `wrangler deploy` to `https://pravion-web.akshmistry00.workers.dev`.
4. **Verify HR Portal Settings for the live site:** In HR Portal **Setup**, ensure `CareerSiteBaseUrl` = `https://pravion-web.akshmistry00.workers.dev` and **Website origins (CORS)** includes `https://pravion-web.akshmistry00.workers.dev`.
5. **Deploying HR Portal (`web/hr-portal`):** Run `npm run build` inside `web/hr-portal` (with `src/environments/environment.ts` updated to your production API origin) and serve static files with SPA fallback to `index.html`; update backend `Cors__PortalOrigin` and OAuth `RedirectUri` env vars to match.

### 5.5 Database Backup & Restore

Exact commands from `docs/runbook.md` (with `job-platform-mysql` container running):
- **Backup all 23 tables to SQL file:**
  ```bash
  docker exec job-platform-mysql mysqldump -u platform_user -pplatform_dev_password job_platform > backup.sql
  ```
- **Restore from SQL backup:**
  ```bash
  docker exec -i job-platform-mysql mysql -u platform_user -pplatform_dev_password job_platform < backup.sql
  ```
- Also back up the binary upload folder configured by `Storage__Root` (`src/Platform.Api/storage/` by default), because MySQL `files` stores only metadata and storage keys.

---

## PART 6: HANDOVER NOTES

### 6.1 Known Limitations, Pending Improvements & Risky Areas

1. **Temporary Cloudflare Quick Tunnel URL:** `Pravion technologies`'s `wrangler.jsonc` currently points to an ephemeral `trycloudflare.com` Quick Tunnel forwarding to local port `3100`. Every time `cloudflared` stops/restarts, that URL changes—requiring updating `wrangler.jsonc` and redeploying (`npm run deploy:cloudflare`). **Recommended improvement:** Host `Platform.Api` on a permanent HTTPS domain or configure a named Cloudflare Tunnel.
2. **In-Memory Throttling & Rate Limiting (`LoginThrottleService`, `ApplyRateLimiter`):** Both use in-memory `ConcurrentDictionary` stores, meaning counts reset on API restart and are not shared across multiple API containers. **Action:** Keep a single API instance or migrate rate limits to Redis if scaling horizontally.
3. **Ephemeral `Encryption__Key` Trap:** If `Encryption__Key` is missing or left as `REPLACE_...` in Development, `DependencyInjection.cs` generates a fresh random key per startup—making previously encrypted SMTP/Google/LinkedIn credentials unreadable after reboot. Always set a real fixed 32-byte Base64 `Encryption__Key` in `.env` before connecting integrations.
4. **Google OAuth Testing-Mode 7-Day Expiry:** While the Google Cloud project remains in Testing status (not verified/Published), Google invalidates refresh tokens roughly after 7 days (`GOOGLE_RECONNECT_REQUIRED`). HR simply clicks Reconnect under **Setup → Google**, or publishes the OAuth consent screen for permanent tokens.
5. **LinkedIn Token Lifecycle & Redirect URLs:** Standard LinkedIn self-serve apps issue 60-day `w_member_social` access tokens often without refresh tokens; additionally, `Program.cs` cookie/OAuth defaults use `http://localhost:3100` for dev callbacks—update `LinkedIn__RedirectUri`, `Google__RedirectUri`, and `Cors__PortalOrigin` together when moving off localhost.
6. **Naukri Uses Assisted Posting:** `IPlatformAdapter` has `ManualPlatformAdapter` for `CAREER_PAGE`, `LINKEDIN` (upgraded by `LinkedInAutoPostService`), and `NAUKRI`. Unlike LinkedIn, Naukri does not have an automated external REST publisher—HR copies the generated UTM URL & text and clicks **Mark as Posted** manually.
7. **Unused Default Files:** `web/hr-portal/src/app/app.html` (344-line Angular starter page) and `app.css` are unused because `app.ts` uses an inline template, and `web/hr-portal/src/environments/environment.ts` / `environment.development.ts` currently lack `angular.json` `fileReplacements`.
8. **`TreatWarningsAsErrors: true` in `.NET`:** Any C# compiler warning (`Nullable`, analyzer code-style rules in `Directory.Build.props`) will fail `dotnet build`. Check locally with `dotnet build` before committing.

### 6.2 Team Handover FAQ

1. **Q: Where do uploaded resumes, company logos, and onboarding documents actually get saved?**  
   **A:** Binary files are saved on disk under `Storage:Root` (`src/Platform.Api/storage/tenant-{id}/{purpose}/{guid}` by default) by `LocalFileStore.cs`, while original filenames, MIME types, sizes, and SHA-256 checksums live in MySQL's `files` table.
2. **Q: How does the system keep Company A from ever seeing Company B's jobs or candidates?**  
   **A:** Every authenticated admin cookie contains a signed `tenant_id`, and `PlatformDbContext` applies a global SQL filter (`TenantId == CurrentTenantId`) on all 22 tenant-owned tables—automatically tested by `TenantQueryFilterReflectionTests`.
3. **Q: Where are candidate emails during local testing? Did I just email a real candidate?**  
   **A:** If SMTP is configured to Mailpit (`127.0.0.1:1025`), **all emails stay locally inside Mailpit** (`http://localhost:8025`). Always verify SMTP settings under **Setup → Email** before testing with real email addresses.
4. **Q: What happens if LinkedIn fails when HR clicks "Confirm and Post" on a job?**  
   **A:** The job still confirms (`OPEN`) and goes live on the Career Website! `LinkedInAutoPostService` catches the error, marks `job_platform_posts` as `FAILED` with diagnostics (`last_error`), and lets HR retry directly from **Platform Posting** (`POST .../linkedin/publish`) once fixed.
5. **Q: Why did a remote Career Website show "Unable to reach the careers service"?**  
   **A:** Usually either (a) `Platform.Api` or `cloudflared` tunnel is offline, (b) `wrangler.jsonc` points to an outdated tunnel URL, or (c) the Career Website's domain (e.g., `https://pravion-web.akshmistry00.workers.dev`) is missing from **Setup → Website origins (CORS)** in the HR Portal.
6. **Q: Why does LinkedIn ask for reconnect after 60 days or Google after 7 days?**  
   **A:** Those are provider OAuth expiration rules (7 days for unverified Google Testing apps; ~60 days for LinkedIn tokens without refresh scopes). Reconnecting in **Setup** restores encrypted tokens immediately without losing any jobs or templates.
7. **Q: How do I reset the seeded HR user's password locally?**  
   **A:** Update `Seed__HrPassword` in `.env` and run `dotnet run --project src/Platform.Api -- --seed --reset-seed-password`.
8. **Q: How do I add a new `{{placeholder}}` token to email templates?**  
   **A:** Add the token metadata to `TemplateRenderer.cs` (`AllowedPlaceholders`), supply its value in the dictionary builder (`EmailService.cs`, `InterviewService.cs`, or `EvaluationService.cs`), and update tests in `TemplateRendererTests.cs`.

### 6.3 Glossary of Technical Terms

- **AES-256-GCM:** Authenticated symmetric encryption algorithm using a secret key to both scramble confidential data (like SMTP passwords) and prove nobody altered the ciphertext.
- **API (Application Programming Interface):** Like a waiter carrying structured requests and responses between a frontend browser app and the backend server.
- **ATS (Applicant Tracking System):** Software that manages job openings, candidate applications, interviews, offers, and onboarding in one pipeline.
- **BackgroundService (`HostedService`):** A `.NET` worker running quietly behind the scenes on a schedule (here polling `email_outbox` every 3 seconds).
- **CORS (Cross-Origin Resource Sharing):** A browser security rule requiring the backend (`localhost:3100`) to explicitly permit requests coming from another website domain (like `localhost:4000` or `*.workers.dev`).
- **CSRF (Cross-Site Request Forgery):** An attack tricking a logged-in user's browser into sending unintended actions; blocked here using a double-submit `platform.csrf` cookie + `x-csrf-token` header.
- **Dependency Injection (DI):** A pattern where classes declare what helper tools they need in their constructor and `.NET` / Angular automatically supplies them.
- **DTO (Data Transfer Object):** A lightweight data container shaped specifically for sending JSON over HTTP without exposing internal database tables.
- **Endpoint:** A specific URL + HTTP method (such as `POST /api/v1/auth/login`) exposed by the backend.
- **Entity / ORM (Entity Framework Core):** C# classes (`entities`) mapped by an ORM tool (`Entity Framework Core`) to MySQL tables so queries stay type-safe.
- **Global Query Filter:** An automatic `WHERE tenant_id = ...` filter injected by EF Core onto every database query.
- **Honeypot (`websiteHoneypot`):** An invisible form field left blank by humans; automated spam bots fill every field and get rejected instantly.
- **HttpOnly Cookie:** A browser cookie storing session credentials (`platform.session`) that browser JavaScript cannot read—blocking cookie theft via scripts.
- **Idempotency Key:** A unique identifier (`confirm:1:42`) ensuring retrying an operation sends or inserts the record at most once.
- **IST (Indian Standard Time):** UTC + 5 hours 30 minutes (`+05:30`, `Asia/Kolkata`); stored as UTC in MySQL and converted at display/validation boundaries.
- **Magic Bytes:** The first few binary bytes inside a file (`%PDF-` for PDFs, `89 50 4E 47` for PNGs) checked to ensure uploads aren't disguised executables.
- **Middleware:** Code sitting in the HTTP pipeline that inspects every request/response before reaching controllers (handling correlation IDs, exceptions, tenants, and CSRF).
- **Migration (EF Core):** Version-controlled C# instructions describing how to create or update database tables step by step.
- **Multi-Tenancy:** Running multiple isolated companies ("tenants") inside one shared database and application cleanly separated by `tenant_id`.
- **OAuth 2.0:** A secure authorization protocol letting HR grant the app permission to use Google Calendar or LinkedIn without sharing their Google/LinkedIn password.
- **Outbox Pattern (`email_outbox`):** Saving outbound messages inside a database table first, then letting a background worker deliver and retry them reliably.
- **Rate Limiter / Throttler:** Traffic guard blocking excessive login guesses (`LoginThrottleService`) or application floods (`ApplyRateLimiter`).
- **Sanitizer (`HtmlSanitizer`):** HTML cleaner stripping malicious scripts and unsafe URLs before storing or rendering rich text.
- **Signal (Angular):** A lightweight reactive value wrapper that tells Angular templates automatically when UI data changes.
- **SPA / SSR:** Single Page Application (`web/hr-portal`, rendered dynamically in browser) vs Server-Side Rendering (`Pravion technologies`, HTML rendered first on server/Cloudflare Worker for fast loads and SEO).
- **SVG / PNG (`Svg.Skia`):** Text-based vector graphics (`SVG`) rasterized into pixel images (`PNG`) required by LinkedIn's feed upload API.
- **UTM Parameters / Attribution (`src=linkedin`, `utm_source`):** Query parameters attached to links so the app knows whether a candidate clicked from LinkedIn, Naukri, or the Career Website.
- **XSS (Cross-Site Scripting):** Injecting executable `<script>` code into user inputs; prevented by HTML sanitization and encoding.

### 6.4 Completeness Verification Summary

An automated verification script checked the completed `PROJECT_HANDOVER.md` against the live codebase before final delivery:

- **Files Covered (`Section 1C`):** **318 of 318** non-generated repository files (`0` missing, `0` skipped source files, `0` duplicate headings). Generated build/cache folders (`node_modules/`, `bin/`, `obj/`, `dist/`, `.angular/`, `.git/`, `src/Platform.Api/storage/`, `TestResults/`, `playwright-report/`, `blob-report/`, `.vs/`) were excluded cleanly and documented in Section 1A.
- **Built API Endpoints Covered (`Section 2.2`):** **76 of 76** HTTP controller endpoints across all 13 API controllers (`0` missing endpoints).
- **Database Tables Covered (`Section 2.5`):** **23 of 23** MySQL 8 tables mapped in `PlatformDbContext.cs` (`0` missing tables).
- **External Integrations Covered (`Section 2.3` & `PART 4`):** MySQL 8, SMTP / Mailpit (`MailKit`), Google OAuth 2.0 & Calendar v3, LinkedIn OAuth 2.0 & REST API (`202610` + `Svg.Skia`), and the companion `Pravion technologies` Career Website (`Cloudflare Workers` + `cloudflared`).
- **Security & Policy Checks:** `0` secret values exposed from `.env`, and `0` broken Table of Contents anchors (`37/37` verified).
