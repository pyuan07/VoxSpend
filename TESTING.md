# Testing VoxSpend

This document provides instructions for agents and developers to test the VoxSpend application, specifically the registration and login flows.

## Prerequisites

- **Docker Desktop**: Required to run the PostgreSQL database.
- **.NET 9 SDK**: Required to run the Web API backend.
- **Node.js & npm**: Required to run the React frontend.

## 1. Environment Setup

### Database
The application is configured to use a Dockerized PostgreSQL database.
- **Start DB**: `docker-compose up -d db`
- **Port Mapping**: Host `5434` -> Container `5432`
- **Credentials** (see `appsettings.Development.json`):
  - Database: `voxspend`
  - User: `voxspend`
  - Password: `voxspend123`

### Backend Configuration
Ensure `VoxSpend.WebApi/appsettings.Development.json` has the correct connection string:
```json
"DefaultConnection": "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=voxspend123;Pooling=true;"
```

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
   - **Name**: `Test User`
   - **Email**: `testuser@example.com` (or any unique email)
   - **Password**: `Password123!`
   - **Confirm Password**: `Password123!`
3. Click "Register".
4. **Expected Result**: Redirect to the login page or dashboard with a success message.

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
   - Register Name: `input[name="name"]`
   - Register Email: `input[name="email"]`
   - Register Password: `input[name="password"]`
   - Submit: `button[type="submit"]`

## 5. Troubleshooting

- **Authentication Failed**: Ensure the Docker container `voxspend-db` is running and the credentials in `.env` match `appsettings.Development.json`.
- **Port Conflict**: If port 5434 or 5298 is in use, update `docker-compose.yml` and `appsettings.Development.json` accordingly.
- **SPA Proxy Error**: If the backend fails with `Microsoft.AspNetCore.SpaProxy` error, ensure you are running the frontend independently via `npm run dev`.
