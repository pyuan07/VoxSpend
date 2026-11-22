# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

VoxSpend is a voice-based expense tracking application with a .NET 8 Web API backend and React frontend. Users record audio of their transactions; the audio is transcribed (Vosk, Deepgram, or Azure Speech) then parsed into structured transactions by an LLM (OpenRouter, OpenAI, Anthropic or Gemini; selectable).

## Architecture

### Backend (.NET 8) — three projects
- **VoxSpend.Core**: Business logic — services, interfaces, DTOs, AI prompts, domain exceptions
- **VoxSpend.Data**: EF Core data layer — entities, repositories, migrations, `AppDbContext`, `SeedData`
- **VoxSpend.WebApi**: REST API — controllers, middleware, `Program.cs`. DI registration is split into `Extensions/*Extensions.cs` (`AddVoxSpendDatabase`, `AddVoxSpendRepositories`, `AddVoxSpendApplicationServices`, `AddVoxSpendVoiceServices`, etc.), chained from `Program.cs`
- **VoxSpend.Tests**: NUnit + Moq + FluentAssertions + AutoFixture + EF Core InMemory. **Not included in `VoxSpend.sln`** — build/test it by project path. Use NUnit attributes (`[Test]`, `[TestCase]`), not xUnit

### Frontend (`voxspend.client/src/`)
- React 18 + TypeScript + Vite
- **Zustand stores** in `stores/` (auth, transactions, categories, users, voice)
- Radix UI + Tailwind CSS components
- Axios API client with JWT interceptors in `services/api`
- Capacitor 7 wraps the same build as an Android/iOS app (`npm run build:mobile` uses Vite `--mode mobile`; see MOBILE_SETUP.md)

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
The CI workflow (`.github/workflows/voxspend.yml`) builds/tests/publishes only `VoxSpend.WebApi` and deploys it to Azure Web App, so it does not run `VoxSpend.Tests`.

For manual end-to-end testing see [TESTING.md](TESTING.md) for detailed instructions on environment setup, running services, and executing test cases (Registration, Login, etc.).

## Key Patterns and Conventions

### Controller Hierarchy
All authenticated controllers extend `BaseController` (`VoxSpend.WebApi/Controllers/BaseController.cs`), which provides:
- `GetCurrentUserId()` — extracts `Guid` from JWT `ClaimTypes.NameIdentifier` (throws on failure)
- `GetCurrentUserIdOrNull()` — same but returns `null` instead of throwing
- `SuccessResponse<T>()`, `ErrorResponse()`, `NotFoundResponse()`, `HandleException()` — standardized `ApiResponse<T>` wrappers

Auth-specific routes extend `BaseAuthController` (`Controllers/BaseAuthController.cs`) instead, which adds:
- `ValidateRedirectUri()` — checks OAuth redirect URIs against `UriValidationService`
- `SetRefreshTokenCookie()` / `ClearRefreshTokenCookie()` — HTTP-only `Secure` cookie scoped to `/api/auth`
- `HandleOAuthCallback<T>()` — common OAuth callback wrapper

### API Response Envelope
All responses use `ApiResponse<T>` from `VoxSpend.WebApi/Models/Common/ApiResponse.cs`. Use `ApiResponse<T>.IsSuccess(data)` and `ApiResponse.IsError(message)`.

### Voice-to-Transaction Pipeline
1. Frontend records audio via `MediaRecorder` (`voiceStore.ts`)
2. Audio blob posted to `VoiceController`
3. `TransactionProcessingService.ExtractFromSpeechAsync` transcribes audio via `IVoiceService`, then `TransactionExtractor` (`VoxSpend.Core/Services/TransactionExtraction/`) builds the prompt and calls an `IAiService`
4. `IVoiceService` is chosen at startup in `Extensions/VoiceServicesExtensions.cs` from `VoiceSettings:DefaultProvider` (`azure` | `deepgram` | anything else → Vosk); `VoiceController` can also take a per-request `provider` via `IVoiceServiceProvider`
5. The `IAiService` comes from `IAiServiceProvider` (`VoxSpend.Core/Services/Ai/AiServiceProvider.cs`, singleton): `AiSettings:DefaultProvider` (`openrouter` | `openai` | `anthropic` | `gemini`), or a per-request `aiProvider` on `voice-to-transaction` / `text-to-transaction`. Only providers whose `AiSettings:<Provider>:ApiKey` is set (not a `PLACEHOLDER_…` / `${…}` value) can be picked; otherwise `AiProviderUnavailableException` → 400. A per-request `aiModel` needs `AiSettings:AllowRequestModelOverride=true`
6. Providers subclass `BaseAiService` (shared JSON cleanup/parsing; a failed call or invalid JSON returns `null`, which `TransactionExtractor` retries once) and only implement the HTTP call: `OpenRouterService`/`OpenAiService` (`ChatCompletionsAiService`), `AnthropicService`, `GeminiService`. To add one: add it to `AiProviders` and `AiServiceProvider.Create`
7. Eval suite (`VoxSpend.Tests/AiEval`, explicit, costs money): `AI_EVAL_PROVIDER`, `<PROVIDER>_API_KEY`, `AI_EVAL_MODEL`, then `dotnet test VoxSpend.Tests --filter "Category=AiEval"`. Never use personal dev subscriptions (Claude Code / Codex / Antigravity) to serve app users

### Assistant ("Ask your data")
- `POST /api/assistant/ask` (`AssistantController`, `ApiPolicy` rate limit) → `AssistantService` (`VoxSpend.Core/Services/Assistant/`). Frontend page: `pages/Assistant/AssistantPage.tsx` (`/assistant`)
- The AI never writes SQL. It may only request the fixed read-only tools in `AssistantQueryTools` (totals, by category, by account, top transactions, compare periods, list with filters, max 50 rows). Every query is filtered by the signed-in user's id inside `AssistantQueryTools.LoadAsync`; no tool takes a user id. Amounts are converted to the user's default currency; dates are resolved in the client's time zone
- Provider-neutral protocol: each turn the model replies with one JSON object, `{"tool", "args"}` or `{"answer", "chart"}` (`AssistantPrompt`), so it works with every `IAiService`. Unknown tools / invalid args (`AssistantToolArgs`, strict) are sent back to the model as an error result
- Tool results go back to the model JSON-encoded inside `<tool_result>` tags (the encoder escapes `<`/`>`, so transaction text cannot break out). Limits: `Assistant:MaxToolCalls` (4), `Assistant:TimeoutSeconds` (45). Tool calls are logged with name and args only
- To add a tool: add a `ToolDefinition` in `AssistantQueryTools` (it must go through `LoadAsync`), and its column keys to `voxspend.client/src/lib/assistantStrings.ts` (one row per string: en / zh-CN / zh-TW)

### Authentication Flow
- JWT access tokens (10-minute expiry) in `Authorization` header
- Refresh tokens in HTTP-only `Secure` cookie (7-day expiry) scoped to `/api/auth`
- Refresh tokens are stored in `ICacheService` (in-memory), keyed as `refresh_<token>`
- OAuth supported for Google and Microsoft via `OAuthServiceFactory` / `IOAuthService`

### Feature Flags
`FeatureFlags:EnableRecurringTransactions` (default: `false`) gates recurring transaction repositories, services, and background service registration in `Extensions/RepositoryExtensions.cs` and `Extensions/ApplicationServicesExtensions.cs`. Check this flag before adding code that depends on these services.

### Database Startup Behavior
`DatabaseSettings:AutoMigrate` (default: `false`) controls whether `Program.cs` calls `MigrateAsync()` on startup. When disabled (production default), the app validates connection and warns about pending migrations. `SeedData.SeedDemoDataAsync` runs on every startup regardless.

### Rate Limiting
Configured in `appsettings.json` under `RateLimiting`. Policies: `Auth` (sliding window), `Register`, `PasswordReset`, `Api` (token bucket), `Global`. Extensions are in `VoxSpend.WebApi/Extensions/RateLimitingExtensions.cs`.

## Configuration Reference

Key `appsettings.json` sections:
| Section | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | Supabase PostgreSQL connection string |
| `JwtSettings` | Issuer, Audience, Secret, expiry durations |
| `AiSettings:DefaultProvider` | AI provider used when a request doesn't pick one (`openrouter` default) |
| `AiSettings:OpenRouter` / `OpenAI` / `Anthropic` / `Gemini` | Per-provider ApiKey, Endpoint, ModelName (keys via env vars, e.g. `AiSettings__Anthropic__ApiKey`) |
| `AiSettings:AllowRequestModelOverride` | Boolean — allow a per-request `aiModel` (default `false`) |
| `VoiceSettings:DefaultProvider` | `"azure"` (current default), `"deepgram"`, or `"vosk"` |
| `DeepgramSettings` | ApiKey, Endpoint, Model |
| `Authentication:Google/Microsoft` | OAuth ClientId/ClientSecret |
| `FeatureFlags:EnableRecurringTransactions` | Boolean gate for recurring transactions |
| `DatabaseSettings:AutoMigrate` | Boolean — auto-apply EF migrations on startup |
| `ExchangeRates` | Update interval and supported currencies |
| `RateLimiting` | Per-policy rate limit configuration |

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
