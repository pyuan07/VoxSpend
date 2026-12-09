# Testing VoxSpend

This document provides instructions for agents and developers to test the VoxSpend application, specifically the registration and login flows.

## Prerequisites

- **Docker Desktop**: Required to run the PostgreSQL database.
- **.NET 10 SDK**: Required to run the Web API backend (`global.json` pins the version).
- **Node.js & npm**: Required to run the React frontend.

## 1. Environment Setup

### Database
The application is configured to use a Dockerized PostgreSQL database.
- **Start DB**: `docker-compose up -d db`
- **Port Mapping**: Host `5434` -> Container `5432`
- **Credentials**: database `voxspend`, user `voxspend`; the password is whatever `POSTGRES_PASSWORD` is set to in your `.env`.

### Backend Configuration
`VoxSpend.WebApi/appsettings.Development.json` points at this database but leaves out the password,
so secrets never land in git. Store the full connection string once in user-secrets:
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=<your POSTGRES_PASSWORD>;Pooling=true;" --project VoxSpend.WebApi
```
(Setting the `PGPASSWORD` environment variable also works.)

## 2. Running the Application

### Start Backend
Run this from the project root:
```bash
dotnet run --project VoxSpend.WebApi
```
Wait for: `Application started. Press Ctrl+C to shut down.`

### Start Frontend
Run this from the `voxspend.client` directory:
```bash
npm run dev
```
The frontend will be available at `https://localhost:5173/`.

## 3. Test Cases

### 3.1 Registration Flow
1. Navigate to `https://localhost:5173/register`.
2. Fill in the following fields:
   - **Username**: `testuser` (or any unique name)
   - **Email**: `testuser@example.com` (or any unique email)
   - **Password**: `Password123!`
   - **Confirm Password**: `Password123!`
   - Tick **I agree to the Terms of Service and Privacy Policy**.
3. Click "Create Account".
4. **Expected Result**: You are signed in and taken to first-run onboarding (`/onboarding`, "Welcome to VoxSpend"). Finish or skip it to reach the Dashboard.

### 3.2 Login Flow
1. Navigate to `https://localhost:5173/login`.
2. Fill in the credentials:
   - **Email**: `testuser@example.com`
   - **Password**: `Password123!`
3. Click "Sign In".
4. **Expected Result**: Redirect to the Dashboard (`/dashboard`).

## 4. Automated Testing Guide (for Agents)

When using the `browser_subagent` or `playwright`, follow these steps:

1. **Handle SSL Certificate Warnings**: The dev server uses a self-signed certificate. You must click "Advanced" and "Proceed to localhost (unsafe)" if prompted.
2. **Waiting for API**: Ensure the backend has finished applying migrations before attempting registration.
3. **Selectors**:
   - Register Username: `input[name="username"]`
   - Register Email: `input[name="email"]`
   - Register Password: `input[name="password"]`
   - Register Confirm Password: `input[name="confirmPassword"]`
   - Register Terms: `input[name="agree-terms"]`
   - Submit: `button[type="submit"]`

## 5. End-to-end tests (Playwright)

The Playwright suite in `voxspend.client/e2e/` drives the real client against the real API and Postgres:
registration, logout/login, a wrong password, and the add-transaction modal (typing a note, editing drafts,
low-confidence highlighting, the unsaved-drafts confirmation, the phone bottom sheet) and the Categories page
(create, edit, delete, and moving a used category's transactions before deleting it). Every spec runs on a
desktop Chromium project and a phone-sized one (Pixel 7).

- **AI is mocked**: the tests answer `POST /api/voice/text-to-transaction` themselves with fixed drafts, so no
  AI key is needed and results are deterministic. Voice recording is not covered.
- **Test users**: each run registers new users with generated `e2e-…@example.test` emails and random passwords.
  Nothing real is used, and nothing needs cleaning up besides the throwaway database.
- **Guard**: any browser request to an `/api/` URL outside the test origin is aborted, so a misconfigured build can
  never reach a deployed API.

### Run locally

1. Start Postgres on port 5434 (the `docker-compose.yml` service needs the `POSTGRES_*` variables):
   ```bash
   POSTGRES_DB=voxspend POSTGRES_USER=voxspend POSTGRES_PASSWORD=voxspend123 docker-compose up -d db
   ```
2. Start the API with a JWT secret and rate limits high enough for the suite (it registers and signs in
   more often than the development limits allow). From the project root:
   ```bash
   export JwtSettings__Secret="$(openssl rand -base64 48)"
   export RateLimiting__Auth__PermitLimit=100 RateLimiting__Auth__WindowMinutes=1 RateLimiting__Register__PermitLimit=50
   dotnet run --project VoxSpend.WebApi --launch-profile http
   ```
   ```powershell
   $env:JwtSettings__Secret = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
   $env:RateLimiting__Auth__PermitLimit = 100; $env:RateLimiting__Auth__WindowMinutes = 1; $env:RateLimiting__Register__PermitLimit = 50
   dotnet run --project VoxSpend.WebApi --launch-profile http
   ```
   The Development environment applies migrations on startup.
3. In `voxspend.client`, install the browser once and run the suite. Playwright starts the Vite dev server
   (or reuses one already running on https://localhost:5173):
   ```bash
   npx playwright install chromium
   npm run test:e2e
   npm run test:e2e -- --project=desktop-chromium   # one project only
   npm run test:e2e -- --ui                         # interactive mode
   ```
   The HTML report is written to `voxspend.client/e2e/playwright-report/` and failure traces to
   `voxspend.client/e2e/test-results/` (`npx playwright show-report e2e/playwright-report`).

### CI

`.github/workflows/e2e.yml` runs the suite on every pull request (and on manual dispatch). It runs Postgres as a
service container, generates a throwaway JWT secret, starts the API, and builds the client with
`VITE_API_BASE_URL=http://localhost:5173/api`. Without that variable a production build calls the deployed API.
It then serves the build with `vite preview` and runs Playwright with `CI=1` (one worker, one retry). On failure, the
HTML report, the traces and the API log are uploaded as the `playwright-report` artifact. No repository secrets are needed.

To reproduce the CI setup locally, run `VITE_API_BASE_URL=http://localhost:5173/api npm run build`, then
`CI=1 npm run test:e2e`.

## 6. Troubleshooting

- **Authentication Failed**: Ensure the Docker container `voxspend-db` is running and the password in `.env` matches the one in your user-secrets connection string.
- **Port Conflict**: If port 5434 or 5298 is in use, update `docker-compose.yml` and `appsettings.Development.json` accordingly.
- **SPA Proxy Error**: If the backend fails with `Microsoft.AspNetCore.SpaProxy` error, ensure you are running the frontend independently via `npm run dev`.
