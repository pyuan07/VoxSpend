# VoxSpend Architecture

VoxSpend is a voice-first personal finance application built with an **ASP.NET Core 10** backend, **PostgreSQL** (EF Core 10), a **React 18 + TypeScript** SPA, a **Cloudflare Worker** edge proxy, and **Capacitor 7** mobile packaging.

## System Topology

```text
Browser / PWA (React 18 + TypeScript + Vite)
   │   Capacitor 7 (Android / iOS)
   ▼
Cloudflare Worker (voxspend.client/worker/index.ts)
   ├─ Serves static SPA assets (env.ASSETS)
   └─ Proxies /api/* and /healthcheck to the backend (first-party cookies)
   ▼
ASP.NET Core 10 Web API (VoxSpend.WebApi)
   ├── VoxSpend.Core   domain services, DTOs, AI prompts, audio pipeline, exceptions
   ├── VoxSpend.Data   EF Core entities, repositories, configurations, migrations
   ├── Speech (STT)    Vosk (offline) | Deepgram | Azure Speech
   └── LLM / Audio     OpenRouter | OpenAI | Anthropic | Gemini | Vertex AI (direct audio)
   ▼
PostgreSQL (Npgsql / EF Core 10)
```

## Solution Layout

- **`VoxSpend.Core`**: Application and domain services, interfaces, DTOs, hand-written static mappers (`Mapping/*Mappings.cs`), domain exceptions (`VoxSpend.Core/Exceptions`), AI prompts, and the switchable audio extraction pipeline.
- **`VoxSpend.Data`**: Entity models, EF Core fluent configurations (`Configurations/*`), repositories (`Repositories/*`), database migrations (`Migrations/*`), and development demo seeding (`SeedData`).
- **`VoxSpend.WebApi`**: Thin REST controllers (`BaseController`, `BaseAuthController`), centralized exception-to-HTTP mapping (`ExceptionHandlingMiddleware` + `ExceptionMapper`), rate limiting, JWT/OAuth setup, and modular DI extension methods (`Extensions/*`).
- **`VoxSpend.Tests`**: NUnit unit tests, real PostgreSQL integration suites (`Integration/`, gated by `VOXSPEND_TEST_POSTGRES`), and explicit paid LLM/audio evaluation harnesses (`AiEval/`, `AudioCompare/`).
- **`voxspend.client`**: React 18 SPA (`Zustand`, `React Hook Form`, `Zod`, `Radix UI`, `Tailwind CSS`, `i18next`), Vitest unit tests, Playwright E2E suite (`e2e/`), Cloudflare Worker (`worker/index.ts`), and Capacitor native wrapper (`android/`).

## Key Engineering Decisions

### 1. First-Party Cookie Proxy via Cloudflare Worker
Access tokens are stored **only in browser memory** (`useTokenStore.ts`), while long-lived refresh tokens live in an `HttpOnly` cookie scoped to `/api/auth`. Calling a separate backend domain directly from the SPA would make that cookie third-party (`SameSite=None`), which Safari ITP and privacy browsers strip on page reload. Serving the SPA and proxying `/api/*` through `voxspend.client/worker/index.ts` keeps the refresh cookie first-party (`SameSite=Lax`) without requiring custom-domain TLS on free-tier API hosting.

### 2. Switchable Dual Audio Pipeline (`legacy` vs `vertex_ai`)
`AudioPipelineService` sits behind `IAudioPipelineService` so `TransactionProcessingService.ExtractFromSpeechAsync` can switch at runtime between:
- **`legacy`**: STT (`Vosk`, `Deepgram`, or `Azure Speech`) followed by `TransactionExtractor` calling the user's or server's LLM (`OpenRouter`, `OpenAI`, `Anthropic`, `Gemini`).
- **`vertex_ai`**: Direct multimodal audio-to-JSON extraction via `Google.GenAI` (`VertexAiAudioProcessor`), transcoding WebM/MP4 uploads to 16 kHz mono FLAC via `FfmpegAudioTranscoder`, with automatic fallback to `legacy` on any direct-audio failure (`AudioPipelineException`) while `FallbackToLegacy` is on.

Both pipelines share `TransactionExtractionPrompt` and `ExtractedTransactionMapper`, emit structured privacy-safe telemetry (`VoxSpend.AudioPipeline`), and can be benchmarked with `VoxSpend.Tests/AiEval` and `VoxSpend.Tests/AudioCompare`.

### 3. SQL-Free Tool-Calling Data Assistant
For "Ask your data" (`POST /api/assistant/ask`), the model never generates SQL. Instead, `AssistantService` exposes a fixed catalog of 6 read-only query tools in `AssistantQueryTools`. Every query runs through a single user-scoped loader (`LoadAsync`) that filters by the authenticated `userId`, validates bounds strictly (`AssistantToolArgs`), and escapes `<`/`>`/`&` in `<tool_result>` JSON payloads to mitigate prompt injection from transaction text.

### 4. Concurrency-Safe Balances & Date-Anchored Multi-Currency Accounting
- **Atomic Balance Mutations**: Account balances are updated via single conditional SQL `UPDATE` statements (`AccountRepository.AdjustBalanceAsync` and `TryDebitAsync`) rather than read-modify-write cycles, preventing lost updates and overdrafts under concurrent requests.
- **Three-Currency Model**: Each transaction records the **paid** currency (`Amount` / `Currency`), the **account** currency (`OriginalAmount` / `OriginalCurrency` + `ExchangeRate` locked to the transaction date), and converts to the user's **report** currency at query time so historical totals do not drift as rates change.

### 5. Hand-Written Mappers Enforced by Reflection Tests
Entity/DTO mappings live in explicit extension methods (`VoxSpend.Core/Mapping/*Mappings.cs`) without reflection-heavy runtime mappers. `VoxSpend.Tests/Unit/Mapping/MappingTests.cs` inspects matching property names across entities and DTOs so newly added properties fail tests if left unmapped.

### 6. Session Hardening & BYOK Key Protection
- Refresh tokens are stored as SHA-256 hashes (`RefreshTokenService`), rotate on every refresh, and trigger full-session revocation on token reuse (with a 30-second grace window for lost browser responses, paired with `navigator.locks` single-flight refresh on the client).
- User-supplied AI API keys (`UserAiCredentials`) are encrypted at rest with AES-256-GCM (`AesGcmApiKeyProtector`) bound via AAD to `(userId, provider)` and are write-only (only the last 4 characters are returned).
