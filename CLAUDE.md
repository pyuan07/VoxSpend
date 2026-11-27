# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

VoxSpend is a voice-based expense tracking application with a .NET 10 Web API backend and React frontend. Users record audio of their transactions; the audio is transcribed (Vosk, Deepgram, or Azure Speech) then parsed into structured transactions by an LLM (OpenRouter, OpenAI, Anthropic or Gemini; selectable).

## Architecture

### Backend (.NET 10) — three projects
- **VoxSpend.Core**: Business logic — services, interfaces, DTOs, AI prompts, domain exceptions
- **VoxSpend.Data**: EF Core data layer — entities, repositories, migrations, `AppDbContext`, `SeedData`
- **VoxSpend.WebApi**: REST API — controllers, middleware, `Program.cs`. DI registration is split into `Extensions/*Extensions.cs` (`AddVoxSpendDatabase`, `AddVoxSpendRepositories`, `AddVoxSpendApplicationServices`, `AddVoxSpendVoiceServices`, etc.), chained from `Program.cs`
- **VoxSpend.Tests**: NUnit + Moq + FluentAssertions + AutoFixture + EF Core InMemory. Part of `VoxSpend.sln`. Use NUnit attributes (`[Test]`, `[TestCase]`), not xUnit. Stay on FluentAssertions 7.x (8+ needs a paid licence)
- **Build settings**: the target framework is set once in `Directory.Build.props`, and every NuGet version lives in `Directory.Packages.props` (Central Package Management): `PackageReference` items in the `.csproj` files carry no `Version`. `global.json` requires the .NET 10 SDK

### Frontend (`voxspend.client/src/`)
- React 18 + TypeScript + Vite
- **Zustand stores** in `stores/` (auth, transactions, categories, users, voice)
- Radix UI + Tailwind CSS components
- Axios API client with JWT interceptors in `services/api`
- Capacitor 7 wraps the same build as an Android/iOS app (`npm run build:mobile` uses Vite `--mode mobile`; see MOBILE_SETUP.md)
- Hosted on Cloudflare Pages (root `voxspend.client`, output `dist`); SPA fallback and headers are in `public/_redirects` / `public/_headers`. New frontend origins must be added to `Cors:AllowedOrigins` and `OAuth:AllowedRedirectHosts` (see DEPLOYMENT.md)

### Database
PostgreSQL everywhere (no SQLite). Production uses Supabase (`appsettings.json`); `appsettings.Development.json` points at a local Postgres on `localhost:5434` (see `docker-compose.yml`). EF Core migrations are in `VoxSpend.Data/Migrations/`; entity configuration (including indexes) lives in `VoxSpend.Data/Configurations/`.

## Development Commands

### Backend (.NET)
```bash
dotnet build
dotnet run --project VoxSpend.WebApi

# Migrations (always target Data project, startup in WebApi)
dotnet ef migrations add <Name> -p VoxSpend.Data -s VoxSpend.WebApi
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
```

### Frontend
```bash
cd voxspend.client
npm install
npm run dev        # dev server at localhost:5173
npm run build
npm run lint
```

### Testing
```bash
dotnet test VoxSpend.Tests                                   # all tests
dotnet test VoxSpend.Tests --filter "FullyQualifiedName~AuthServiceTests"   # one class
dotnet test VoxSpend.Tests --filter "Name=MethodName"                      # one test
```
Tests tagged `Category=AiEval` call a paid LLM API; exclude them with `--filter "Category!=AiEval"` unless you mean to run the evaluation suite.

Tests in `VoxSpend.Tests/Integration` run against real PostgreSQL (atomic balance SQL, migrations, FK errors) and are skipped unless `VOXSPEND_TEST_POSTGRES` holds a connection string to a throwaway database: they drop and re-create it.

The CI workflow (`.github/workflows/voxspend.yml`) runs on pushes to `master` and on pull requests. It builds `VoxSpend.sln`, runs `VoxSpend.Tests` (excluding `AiEval`), and runs `npm ci --ignore-scripts`, `npm run lint` and `npm run build` in `voxspend.client`. Only a push to `master` deploys `VoxSpend.WebApi` to Azure Web App, and only after both the backend and frontend jobs pass.

For manual end-to-end testing see [TESTING.md](TESTING.md) for detailed instructions on environment setup, running services, and executing test cases (Registration, Login, etc.).

## Key Patterns and Conventions

### Controller Hierarchy
All authenticated controllers extend `BaseController` (`VoxSpend.WebApi/Controllers/BaseController.cs`), which provides:
- `GetCurrentUserId()` — extracts `Guid` from JWT `ClaimTypes.NameIdentifier` (throws on failure)
- `GetCurrentUserIdOrNull()` — same but returns `null` instead of throwing
- `SuccessResponse<T>()`, `ErrorResponse()`, `NotFoundResponse()`, `HandleException()` — standardized `ApiResponse<T>` wrappers

Error mapping lives in one place, `VoxSpend.WebApi/Infrastructure/ExceptionMapper.cs`, used by both `HandleException()` and `ExceptionHandlingMiddleware`. Domain exceptions (`VoxSpend.Core/Exceptions`) and `UnauthorizedAccessException`/`ArgumentException`/`InvalidOperationException` surface their message with the matching status; anything else returns 500 with a generic message (the exception is logged, never echoed).

Auth-specific routes extend `BaseAuthController` (`Controllers/BaseAuthController.cs`) instead, which adds:
- `ValidateRedirectUri()` — checks OAuth redirect URIs against `UriValidationService`
- `SetRefreshTokenCookie()` / `ClearRefreshTokenCookie()` — HTTP-only `Secure` cookie scoped to `/api/auth`
- `HandleOAuthCallback<T>()` — common OAuth callback wrapper

### Mapping (no AutoMapper)
Entity/DTO mapping is hand-written extension methods in `VoxSpend.Core/Mapping/*Mappings.cs`: `entity.ToDto()`, `createDto.ToEntity()` (new, unsaved; the caller sets the owner), and `updateDto.ApplyTo(entity)` (copies only the editable fields). When you add a property to an entity and its DTO, add it to the mapper too: `VoxSpend.Tests/Unit/Mapping/MappingTests.cs` fails for any same-named property a mapper doesn't copy. `BaseService` takes `ToEntity`/`ApplyUpdate` overrides instead of a mapper.

### API Response Envelope
All responses use `ApiResponse<T>` from `VoxSpend.WebApi/Models/Common/ApiResponse.cs`. Use `ApiResponse<T>.IsSuccess(data)` and `ApiResponse.IsError(message)`.

### Voice-to-Transaction Pipeline
1. Frontend records audio via `MediaRecorder` (`voiceStore.ts`)
2. Audio blob posted to `VoiceController`
3. `TransactionProcessingService.ExtractFromSpeechAsync` transcribes audio via `IVoiceService`, then `TransactionExtractor` (`VoxSpend.Core/Services/TransactionExtraction/`) builds the prompt and calls an `IAiService`
4. `IVoiceService` is chosen at startup in `Extensions/VoiceServicesExtensions.cs` from `VoiceSettings:DefaultProvider` (`azure` | `deepgram` | anything else → Vosk); `VoiceController` can also take a per-request `provider` via `IVoiceServiceProvider.GetService` (case-insensitive; an unknown name is a 400, not a Vosk fallback)
   - Languages: `SpeechLanguages` (`Core/Services/Voices`) maps app codes `en` / `cn` (zh-CN) / `tw` (zh-TW) and also accepts locales (`zh-TW`). A request without a language ("auto") or with an unsupported one uses `VoiceSettings:DefaultLanguage` (`cn`) on Azure and Vosk (Vosk has no zh-TW model, so `tw` uses `cn`); Deepgram auto-detects instead. Azure's short-audio REST API takes only WAV or Ogg/Opus, so browser WebM/MP4 needs FFmpeg on the server (`FFMpeg:BinaryFolder`); without it Azure fails with a clear error rather than sending unconverted audio
5. The `IAiService` comes from `IAiServiceProvider` (`VoxSpend.Core/Services/Ai/AiServiceProvider.cs`, singleton): `AiSettings:DefaultProvider` (`openrouter` | `openai` | `anthropic` | `gemini`), or a per-request `aiProvider` on `voice-to-transaction` / `text-to-transaction`. Only providers whose `AiSettings:<Provider>:ApiKey` is set (not a `PLACEHOLDER_…` / `${…}` value) can be picked; otherwise `AiProviderUnavailableException` → 400. A per-request `aiModel` needs `AiSettings:AllowRequestModelOverride=true`
6. Providers subclass `BaseAiService` (shared JSON cleanup/parsing; a failed call or invalid JSON returns `null`, which `TransactionExtractor` retries once) and only implement the HTTP call: `OpenRouterService`/`OpenAiService` (`ChatCompletionsAiService`), `AnthropicService`, `GeminiService`. To add one: add it to `AiProviders` and `AiServiceProvider.Create`
7. Eval suite (`VoxSpend.Tests/AiEval`, explicit, costs money): `AI_EVAL_PROVIDER`, `<PROVIDER>_API_KEY`, `AI_EVAL_MODEL`, then `dotnet test VoxSpend.Tests --filter "Category=AiEval"`. Never use personal dev subscriptions (Claude Code / Codex / Antigravity) to serve app users

### Onboarding and users' own AI keys
- New users go through `/onboarding` (`pages/Onboarding/OnboardingPage.tsx`): currency, first account (edits the "Default Account" `CreateUserAsync` makes), voice language, AI (built-in or own key), a test extraction. `ProtectedRoute` loads the profile once per page session (`useUserStore.ensureProfile`) and sends users with `onboardingCompleted === false` there; finishing or skipping calls `POST /api/user/onboarding/complete` (`User.OnboardingCompletedAt`). The migration marked existing users as done. Register signs the user in and goes straight to onboarding. Login/logout reset the persisted user store
- `User.VoiceLanguage` (`cn` / `tw` / `en`, null = server default) is set through `PUT /api/user/preferences` (`voiceLanguage`, `"auto"` clears it); `TransactionProcessingService` uses it when a voice request has no language
- Users' own keys live in `UserAiCredentials` (one per provider, one `IsDefault`), encrypted by `AesGcmApiKeyProtector` (`ApiKeyEncryption:Key`, base64 32 bytes; empty = feature off; changing it makes saved keys unreadable and users are asked to re-enter them). The ciphertext is bound to user id + provider. Keys are write-only: the API returns only `KeyHint` (last 4). `UserAiService.SaveKeyAsync` checks a key with one tiny request before saving; only key and model come from the user, the endpoint is always the configured one. Never log keys
- Every user-facing AI call goes through `IUserAiService.GetAsync(userId, selection)` (not `IAiServiceProvider` directly): the user's key for the requested/default provider, else the server key unless `AiSettings:AllowServerKeyForUsers=false`. API: `/api/user/ai` (GET settings, PUT/DELETE `keys/{provider}`, POST `keys/{provider}/default`)
- Strings: `voxspend.client/src/lib/onboardingStrings.ts` (`onboarding.*`, en / zh-CN / zh-TW)

### Assistant ("Ask your data")
- `POST /api/assistant/ask` (`AssistantController`, `ApiPolicy` rate limit) → `AssistantService` (`VoxSpend.Core/Services/Assistant/`). Frontend page: `pages/Assistant/AssistantPage.tsx` (`/assistant`)
- The AI never writes SQL. It may only request the fixed read-only tools in `AssistantQueryTools` (totals, by category, by account, top transactions, compare periods, list with filters, max 50 rows). Every query is filtered by the signed-in user's id inside `AssistantQueryTools.LoadAsync`; no tool takes a user id. Amounts are converted to the user's default currency; dates are resolved in the client's time zone
- Provider-neutral protocol: each turn the model replies with one JSON object, `{"tool", "args"}` or `{"answer", "chart"}` (`AssistantPrompt`), so it works with every `IAiService`. Unknown tools / invalid args (`AssistantToolArgs`, strict) are sent back to the model as an error result
- Tool results go back to the model JSON-encoded inside `<tool_result>` tags (the encoder escapes `<`/`>`, so transaction text cannot break out). Limits: `Assistant:MaxToolCalls` (4), `Assistant:TimeoutSeconds` (45). Tool calls are logged with tool and argument names only (no values, questions or answers)
- To add a tool: add a `ToolDefinition` in `AssistantQueryTools` (it must go through `LoadAsync`), and its column keys to `voxspend.client/src/lib/assistantStrings.ts` (one row per string: en / zh-CN / zh-TW)

### Authentication Flow
- JWT access tokens (10-minute expiry) in `Authorization` header
- Refresh tokens in HTTP-only `Secure` cookie (7-day expiry) scoped to `/api/auth`
- Refresh tokens are persisted via `IRefreshTokenService` / `IRefreshTokenRepository` in the `RefreshTokens` table (lowercase-hex SHA-256 hash only). Every refresh rotates the token (old row revoked, new one issued); presenting a revoked token again revokes all of that user's tokens (reuse detection). Logout revokes the presented token; password change/reset revokes all of the user's tokens. A user's expired rows are deleted whenever they get a new token. Issue tokens only through this service (AuthService and both OAuth services do)
- Passwords are hashed with PBKDF2-HMAC-SHA512 (`PBKDF2:<iterations>:<salt>:<hash>`). Legacy HMACSHA512 hashes (`salt:hash`) still verify and are upgraded on the next successful login (`IPasswordService.NeedsRehash`)
- Password-reset tokens are still in `ICacheService` (30 min, key `pwreset_<token>`); emails go through `IEmailSender`: `SendGridEmailSender` when `Email:SendGrid:ApiKey` is set (also requires `Email:FromAddress`, checked at startup), otherwise `LoggingEmailSender` (logs bodies only in Development, sends nothing)
- `AuthController` extends `BaseAuthController`; every OAuth URL/callback/link endpoint calls `ValidateRedirectUri` (allow-list: `OAuth:AllowedRedirectHosts`)
- OAuth supported for Google and Microsoft via `OAuthServiceFactory` / `IOAuthService`. Which user a sign-in opens is decided only by `OAuthAccountResolver` (`Core/Services/OAuth`): the user linked to that provider id first; an existing account with the same email only if the provider verified the email (Google `verified_email`; Microsoft only personal accounts, from the ID token's `tid`, because work-account `mail` is admin-settable); otherwise a new user. Never match OAuth users by email anywhere else. A password reset on an unverified account unlinks its provider identity
- OAuth identities live in `UserExternalLogins` (one row per provider identity; unique on `(Provider, ProviderUserId)` and `(UserId, Provider)`), so a user can link Google and Microsoft. Link only through `IUserService.LinkExternalLoginAsync`, which refuses an identity owned by another user or a second identity of the same provider. `OAuthAccountResolver` runs its user/link writes in one transaction (`IUserService.ExecuteInTransactionAsync`). The profile returns `linkedProviders` and `hasPassword` (`OAuthAccountResolver.HasUsablePassword`)
- The SPA keeps the access token in memory only (never localStorage) and restores it on reload from the refresh cookie. `useTokenStore.refreshTokens` is single-flight; never call the refresh endpoint any other way, because two concurrent refreshes with the same cookie trip reuse detection and sign the user out everywhere
- Refresh cookie SameSite: `Strict` in Development, `None` elsewhere (the SPA and API are on different sites), overridable with `Auth:RefreshCookieSameSite`. Cookie-only endpoints (`refresh-token`, `logout`) carry `[RequireClientHeader]`, which requires the `X-VoxSpend-Client` header the SPA's axios client always sends (CSRF protection via CORS preflight)
- OAuth `state` (login-CSRF): `/auth/{provider}/url` requires a `state` query value (`ValidateOAuthState`). The SPA creates it in `voxspend.client/src/lib/oauthState.ts` (`<provider>.<random>`, kept in sessionStorage) and `LoginPage` only exchanges a code whose returned state matches

### Account Balances
- Change balances only through `IAccountBalanceService` (transactions) or `IAccountRepository.AdjustBalanceAsync` / `TryDebitAsync` (transfers). These run one atomic SQL `UPDATE ... SET Balance = Balance + x` (`TryDebitAsync` only when funds suffice), so concurrent requests can't lose updates or overdraw. Don't read a balance, change it and save it back
- The amount applied is chosen by currency: `MoneyAmounts.In(accountCurrency)` takes `Amount` if `Currency` is the account's, else `OriginalAmount` if `OriginalCurrency` is. The transaction form stores the account-currency figure in `OriginalAmount`, while a transfer's incoming leg stores the source figure there, so never use `OriginalAmount ?? Amount` directly
- Deleting an account (`TransferService.DeleteAccountWithTransferAsync`) settles its balance into the chosen account (a negative balance is paid off from it, overdraft allowed) and deactivates it, in one database transaction

### Feature Flags
`FeatureFlags:EnableRecurringTransactions` (code default: `false`; `true` in `appsettings.json` and `appsettings.Development.json`) gates recurring transaction repositories, services, and background service registration in `Extensions/RepositoryExtensions.cs` and `Extensions/ApplicationServicesExtensions.cs`. When it is off, `RecurringTransactionsController` returns 404 (`Filters/RecurringTransactionsFeatureAttribute.cs`). Check this flag before adding code that depends on these services. Schedules are computed by `Core/Services/RecurringTransactions/RecurrenceSchedule.cs` in each rule's own IANA time zone (`TimeZoneId`); the generator relies on the unique index on executions (`RecurringTransactionId`, `ScheduledDate`) to stay idempotent.

### Configuration Loading
`Program.cs` calls `ExpandEnvironmentPlaceholders()` (resolves `${ENV_VAR}` values such as those in `appsettings.Production.json`) and then `ValidateVoxSpendConfiguration()`, which throws at startup if the connection string or a JWT secret of at least 32 bytes is missing. Local secrets live in .NET user-secrets for `VoxSpend.WebApi`, not in appsettings files.

### Database Startup Behavior
`DatabaseSettings:AutoMigrate` (default: `false`) controls whether `Program.cs` calls `MigrateAsync()` on startup. When disabled (production default), the app validates connection and warns about pending migrations. `SeedData.SeedDemoDataAsync` runs only when `DatabaseSettings:SeedDemoData` is true (defaults to Development only), because the demo account's password is public.

### Rate Limiting
Configured in `appsettings.json` under `RateLimiting`. Policies: `Auth` (sliding window), `Register`, `PasswordReset`, `Api` (token bucket), `Global`. Every policy is partitioned per client (`user_<id>` when signed in, else `ip_<address>`), which is why `UseRateLimiter()` runs after `UseAuthentication()`. With `RateLimiting:General:Enabled=false` the policy names are still registered as no-op limiters. Extensions are in `VoxSpend.WebApi/Extensions/RateLimitingExtensions.cs`.

### Error Monitoring (Sentry)
Off unless a DSN is configured, on both sides.
- **Backend**: `Extensions/MonitoringExtensions.cs` (`builder.AddVoxSpendMonitoring()`, `app.UseVoxSpendMonitoring()`), enabled by `Sentry:Dsn` (env var `Sentry__Dsn`). Errors that `ExceptionHandlingMiddleware` logs are reported through the logging integration; `DomainException` and subclasses (4xx) are filtered out. `Monitoring/SentryEventScrubber.cs` strips request bodies, cookies, query strings, auth/token/referer/forwarded-IP headers and all user fields except the id; error events keep only the log template (no formatted values or property tags), and breadcrumbs from `VoxSpend.*` loggers are dropped.
- **Frontend**: `src/lib/monitoring.ts`, initialised in `main.tsx` when `VITE_SENTRY_DSN` is set (see `.env.example`). Reports `ErrorBoundary` render errors and axios 5xx/network errors only; console breadcrumbs are dropped.
- Never send audio, transcripts, request bodies or emails to Sentry — users' spoken transactions are personal financial data. Tag users by id (Guid) only.

## Configuration Reference

Key `appsettings.json` sections:
| Section | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | Supabase PostgreSQL connection string |
| `JwtSettings` | Issuer, Audience, Secret, expiry durations |
| `AiSettings:DefaultProvider` | AI provider used when a request doesn't pick one (`openrouter` default) |
| `AiSettings:OpenRouter` / `OpenAI` / `Anthropic` / `Gemini` | Per-provider ApiKey, Endpoint, ModelName (keys via env vars, e.g. `AiSettings__Anthropic__ApiKey`) |
| `AiSettings:AllowRequestModelOverride` | Boolean — allow a per-request `aiModel` (default `false`) |
| `AiSettings:AllowServerKeyForUsers` | Boolean — users without their own key use the server's (default `true`) |
| `ApiKeyEncryption:Key` | Base64 32-byte key encrypting users' own AI keys (env `API_KEY_ENCRYPTION_KEY` in Production; empty = users can't save keys) |
| `VoiceSettings:DefaultProvider` | `"azure"` (current default), `"deepgram"`, or `"vosk"` |
| `VoiceSettings:DefaultLanguage` | Language used when a voice request doesn't pick one: `cn` (default), `tw`, `en` |
| `AzureSpeechSettings` | `SubscriptionKey` (env `AZURE_SPEECH_KEY` in Production), `Region` (`southeastasia`) |
| `DeepgramSettings` | ApiKey, Endpoint, Model |
| `Authentication:Google/Microsoft` | OAuth ClientId/ClientSecret |
| `FeatureFlags:EnableRecurringTransactions` | Boolean gate for recurring transactions (on in `appsettings.json`) |
| `DatabaseSettings:AutoMigrate` | Boolean — auto-apply EF migrations on startup |
| `ExchangeRates` | Update interval and supported currencies |
| `RateLimiting` | Per-policy rate limit configuration |
| `Sentry` | Error monitoring — `Dsn` (empty = off), `SampleRate`, `TracesSampleRate`, optional `Environment` / `Release` |

## Important File Locations

- **DI Registration**: `VoxSpend.WebApi/Extensions/` (composed in `Program.cs`)
- **DB Context**: `VoxSpend.Data/AppDbContext.cs`
- **Seed Data**: `VoxSpend.Data/SeedData.cs`
- **AI Prompts**: `VoxSpend.Core/AiPrompts/AiTransactionPrompts.cs`
- **Voice Pipeline**: `VoxSpend.Core/Services/TransactionProcessingService.cs`
- **Voice Store (Frontend)**: `voxspend.client/src/stores/voiceStore.ts`
- **Voice Recorder Component**: `voxspend.client/src/components/transactions/TransactionModal/VoiceRecorder.tsx`
- **Security Constants**: `VoxSpend.Core/Constants/SecurityConstants.cs`
- **URI Validation**: `VoxSpend.Core/Services/UriValidationService.cs`
- **Vosk Models**: `VoxSpend.WebApi/VoskModels/`
