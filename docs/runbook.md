# Automated Job Posting and Recruitment Platform — Runbook

## Prerequisites
- **.NET 10 SDK** (pinned in [global.json](file:///c:/Users/Vihang%20Mistry/OneDrive/Desktop/Automated_Job_Posting/global.json))
- **Node.js 22+ & npm**
- **Docker Desktop** (MySQL 8 + Mailpit locally, plus `Testcontainers` integration tests)

## Environment Configuration
1. Verify [.env](file:///c:/Users/Vihang%20Mistry/OneDrive/Desktop/Automated_Job_Posting/.env) exists in the repo root (copied from [.env.example](file:///c:/Users/Vihang%20Mistry/OneDrive/Desktop/Automated_Job_Posting/.env.example), gitignored).
2. Required secrets/settings in `.env`:
   - `Encryption__Key`: 32-byte Base64 AES-256-GCM key (used for SMTP passwords & Google refresh tokens).
   - `Google__ClientId`, `Google__ClientSecret`, `Google__RedirectUri` (`http://localhost:3100/api/v1/admin/settings/google/callback`) for live Google Meet creation.
     - Add your Google account under **Test users** in Google Cloud Console while the app is in `Testing` mode. Refresh tokens in Testing mode expire after ~7 days (use **Reconnect** in `Setup -> Google`).
   - `LinkedIn__ClientId`, `LinkedIn__ClientSecret`, `LinkedIn__RedirectUri` (`http://localhost:3100/api/v1/admin/settings/linkedin/callback`) for automatic LinkedIn job posting.
     - Create an app at https://www.linkedin.com/developers/apps, enable **Sign In with LinkedIn using OpenID Connect** and **Share on LinkedIn**, and register `http://localhost:3100/api/v1/admin/settings/linkedin/callback` under **Auth -> Authorized redirect URLs for your app**.

## Local Startup Order (D14)
1. **Start MySQL 8 and Mailpit**:
   ```bash
   docker compose up -d
   ```
   - MySQL: `127.0.0.1:3308` (`job_platform`)
   - Mailpit SMTP: `127.0.0.1:1025`, Web UI: `http://localhost:8025`
2. **Apply EF Core migrations and run the operator seed**:
   ```bash
   dotnet run --project src/Platform.Api -- --seed
   ```
3. **Start the Platform API (`http://localhost:3100`)**:
   ```bash
   dotnet run --project src/Platform.Api --urls http://localhost:3100
   ```
4. **Start the HR Portal (`http://localhost:4300`)**:
   ```bash
   cd web/hr-portal && npm install && npm start
   ```
5. **Start the Pravion Career Website (`http://localhost:4000`)**:
   ```bash
   # In C:/Users/Vihang Mistry/OneDrive/Desktop/Pravion technologies
   # Configure PLATFORM_API_BASE_URL=http://localhost:3100 and PLATFORM_MOCK=false
   npm start
   ```
6. **Verify Health**:
   - Visit `http://localhost:3100/health` — confirms `{ status: "Healthy", database: "Healthy", queue: "Ready" }`.

## Running Automated Tests
- **Backend Unit + Contract + Integration Unit Tests**:
  ```bash
  dotnet test tests/Platform.Domain.Tests --collect:"XPlat Code Coverage"
  dotnet test tests/Platform.Application.Tests --collect:"XPlat Code Coverage"
  dotnet test tests/Platform.Contract.Tests
  dotnet test tests/Platform.Api.IntegrationTests --filter "Level=Unit"
  ```
- **Full MySQL Testcontainers Integration Suite** *(requires Docker Desktop running)*:
  ```bash
  dotnet test tests/Platform.Api.IntegrationTests
  ```
- **HR Portal Vitest Suite**:
  ```bash
  cd web/hr-portal && npm run build && npm test
  ```
- **Playwright E2E Suite** *(with local stack running)*:
  ```bash
  cd e2e && npm install && npx playwright install chromium && npm run test:e2e
  ```

## Live Demo Flow (< 10 Minutes)
1. **Sign in** at `http://localhost:4300/login` using seeded credentials (`hr@pravion.example`).
2. **Setup**: Open **Setup** -> verify **Company**, save Mailpit SMTP (`127.0.0.1`, port `1025`, `NONE`) -> **Send Test Email** (check `http://localhost:8025`), connect **Google** (or use manual Meet link), verify `http://localhost:4000` is in **Website origins**.
3. **Post a Job**: Click **Post a Job**, select `Career Page`, `LinkedIn`, `Naukri.com`, click **Save and Preview** -> **Confirm and Post**.
4. **Assisted Posting**: From row menu -> **Platform Posting**, copy LinkedIn UTM Apply URL (`?utm_source=linkedin&...`), optionally mark LinkedIn **Posted**.
5. **Apply**: Open the copied Apply URL on `http://localhost:4000`, submit application with PDF resume & cover letter -> check Mailpit for confirmation email.
6. **Shortlist & Email**: In **Posted Jobs**, filter by `LinkedIn`, open **Candidate Details**, click **Shortlist Candidate**, then open **View Shortlisted** -> **Send Email** (`Sent` in Email Log & Mailpit).
7. **Schedule Interview**: From Shortlisted -> **Interview Email** (`Online` -> Google Meet link generated, `Offline` -> office address), send -> verify **Interview Schedule** page.
8. **Hire & Onboard**: Open **Interview Evaluation** -> **Hire** -> pick joining date -> **Send Offer & Hire** -> open **HR Verification** case -> upload PDF/PNG/JPEG documents, **Verify**, and click **Mark Onboarding Complete**.

## Database Backup & Restore (NFR-REL-02)
### Backup
```bash
docker exec job-platform-mysql mysqldump -u platform_user -pplatform_dev_password job_platform > backup.sql
```
### Restore
```bash
docker exec -i job-platform-mysql mysql -u platform_user -pplatform_dev_password job_platform < backup.sql
```
