# VoxSpend

**Say what you spent and VoxSpend records it.** "Lunch chicken rice 12.50, Grab home 8" becomes two categorised transactions ready to save. Speech is transcribed, then an LLM turns the sentence into structured transactions you can review before saving.

**[Try the live demo](https://voxspend.pyuan07.com/demo)**, no sign-up: it opens a private, temporary account with two months of sample records. The API runs on a free hosting plan, so the first request after a quiet period can take up to half a minute.

[![CI](https://github.com/pyuan07/VoxSpend/actions/workflows/voxspend.yml/badge.svg)](https://github.com/pyuan07/VoxSpend/actions/workflows/voxspend.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE.txt)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![React 18](https://img.shields.io/badge/React-18-61DAFB)

<p align="center">
  <img src="docs/images/voice-demo.gif" alt="Tapping Record, saying a sentence, and saving the two transactions it became" width="300">
  <br>
  <sub>Voice entry on a phone. Recorded by <code>voxspend.client/e2e/record-voice-demo.mjs</code> against the real app; the speech-to-text + AI step returns a fixed reply.</sub>
</p>

<p align="center">
  <img src="docs/images/add-transaction.png" alt="One sentence parsed into two transactions in the add sheet" width="760">
</p>

<p align="center">
  <img src="docs/images/dashboard.png" alt="Dashboard" width="49%">
  <img src="docs/images/reports.png" alt="Reports" width="49%">
</p>

<p align="center">
  <img src="docs/images/mobile-dashboard.png" alt="Dashboard on a phone" width="240">
  &nbsp;&nbsp;
  <img src="docs/images/mobile-add-transaction.png" alt="Add sheet on a phone" width="240">
</p>

## Features

- **Voice or text entry.** One sentence can hold several transactions. You check each draft (amount, category, account, date) before saving, and uncertain ones are highlighted.
- **English, Simplified and Traditional Chinese**, for both speech and the UI.
- **Multi-currency.** Each transaction keeps the currency paid, the account's currency and your report currency. Conversions use the exchange rate of the transaction's own date, so past totals don't drift.
- **Ask your data.** Ask questions like "How much did I spend on food last month compared with this month?" and get an answer, plus a chart when useful.
- **Your own categories** next to the built-in ones, each with an icon, a colour and a description the AI uses when it files voice and text entries.
- **Accounts and transfers, budgets, recurring transactions, tags, calendar, and reports.**
- **Bring your own AI key.** Users can use their own OpenRouter, OpenAI, Anthropic or Gemini key instead of the server's.
- **Installable PWA and Android/iOS app** (Capacitor), with a phone layout that has a bottom navigation bar.

## Architecture

```
React 18 + TypeScript (Vite, Zustand, Radix UI, Tailwind)
   │   PWA · Capacitor (Android/iOS)
   ▼
Cloudflare Worker ── serves the SPA, forwards /api (keeps the refresh cookie first-party)
   ▼
ASP.NET Core Web API (.NET 10)
   ├── VoxSpend.Core   services, DTOs, AI prompts, domain exceptions
   ├── VoxSpend.Data   EF Core, repositories, migrations
   └── Speech: Azure Speech | Deepgram | Vosk (offline)
       LLM / Audio: OpenRouter | OpenAI | Anthropic | Gemini | Vertex AI (direct audio)
   ▼
PostgreSQL (Supabase in production)
```

## Engineering highlights

- **Provider-neutral dual audio pipeline.** Speech (`Azure Speech`, `Deepgram`, `Vosk`) and LLMs (`OpenRouter`, `OpenAI`, `Anthropic`, `Gemini`) sit behind interfaces, alongside a switchable direct-audio Gemini/Vertex AI pipeline with automatic fallback. Invalid AI output is retried once, and `VoxSpend.Tests/AiEval` measures extraction accuracy per provider and model.
- **The AI never writes SQL.** "Ask your data" lets the model call only a fixed set of read-only query tools. Every query is filtered by the signed-in user's id, and the model never sees a user id. Tool results are encoded so transaction text can't inject instructions into the model.
- **Secure sessions.** Access tokens are kept in memory only. Refresh tokens live in an HTTP-only cookie, are stored hashed, and rotate on every use. If an already-used token comes back, all of that user's sessions are revoked, with a grace period for responses the browser lost. Passwords are hashed with PBKDF2-SHA512, and old hashes are upgraded on login. OAuth (Google, Microsoft) is protected with a `state` check and only merges accounts on a provider-verified email.
- **User API keys encrypted with AES-GCM**, bound to the user and provider. They are write-only: the API only ever returns the last 4 characters.
- **Correct balances under concurrency.** Balance changes are single atomic SQL updates, and a transfer only debits an account when funds suffice.
- **Privacy-aware monitoring.** Sentry is off by default. When on, it strips request bodies, cookies, query strings and user fields other than the id. Audio and transcripts are never sent.
- **Tested.** NUnit unit tests and PostgreSQL integration tests on the backend; Vitest and Playwright end-to-end tests on the frontend. CI runs them on every pull request, and SonarCloud tracks coverage.

## Quick start

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js 22.22.2+, 24.15+ or 26+ (not 23 or 25)](https://nodejs.org/), [Docker](https://www.docker.com/).

```bash
git clone https://github.com/pyuan07/VoxSpend.git
cd VoxSpend
```

**1. Database** (PostgreSQL on `localhost:5434`):

```bash
cp .env.template .env          # set POSTGRES_PASSWORD
docker compose up -d db
```

**2. API** (`http://localhost:5298`). In Development it applies migrations and seeds a demo account on startup. Secrets can live in `dotnet user-secrets` or a gitignored `VoxSpend.WebApi/appsettings.Local.json`:

```bash
dotnet user-secrets --project VoxSpend.WebApi set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=<POSTGRES_PASSWORD>"
dotnet user-secrets --project VoxSpend.WebApi set "JwtSettings:Secret" "$(openssl rand -base64 48)"
dotnet user-secrets --project VoxSpend.WebApi set "AiSettings:OpenRouter:ApiKey" "<your OpenRouter key>"   # for voice/text entry
dotnet run --project VoxSpend.WebApi
```

**3. Frontend** (https://localhost:5173):

```bash
cd voxspend.client
npm install
npm run dev
```

Sign in with the demo account `demo@voxspend.com` / `DemoPassword123!`. It exists only in local Development.

Speech providers (Azure Speech, Deepgram), OAuth and the other settings are described in [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md); secrets in [docs/SECURITY-CONFIGURATION.md](docs/SECURITY-CONFIGURATION.md). Vosk works offline once you put a [Vosk model](https://alphacephei.com/vosk/models) in `VoxSpend.WebApi/VoskModels/`.

## Tests

```bash
dotnet test VoxSpend.Tests --filter "Category!=AiEval"   # backend (AiEval calls a paid LLM API)
cd voxspend.client && npm test                           # frontend unit tests
cd voxspend.client && npm run test:e2e                   # Playwright, needs the API running
```

PostgreSQL integration tests run when `VOXSPEND_TEST_POSTGRES` holds a connection string to a throwaway database. See [docs/TESTING.md](docs/TESTING.md).

## Documentation

- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): system topology and engineering design decisions
- [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md): production hosting (Azure Web App, Cloudflare Worker, Supabase)
- [docs/SECURITY-CONFIGURATION.md](docs/SECURITY-CONFIGURATION.md): secrets, auth hardening, and security headers
- [docs/MOBILE_SETUP.md](docs/MOBILE_SETUP.md): Android/iOS app (Capacitor)
- [docs/TESTING.md](docs/TESTING.md): manual, unit, integration, and end-to-end testing

## License

[MIT](LICENSE.txt)
