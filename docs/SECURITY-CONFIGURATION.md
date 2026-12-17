# VoxSpend Security Configuration Guide

This guide documents the security controls implemented in VoxSpend and how to configure secrets safely across local development and production.

## 1. Secrets & Startup Validation

VoxSpend never relies on hardcoded secrets. All sensitive settings are injected via **`.NET User Secrets`** or gitignored `appsettings.Local.json` in development, and environment variables in production.

### Startup Checks (`ConfigurationExtensions.cs`)
On startup, `Program.cs` calls `ExpandEnvironmentPlaceholders()` (expanding `${ENV_VAR}` tokens in `appsettings.Production.json`) followed by `ValidateVoxSpendConfiguration()`:
- Rejects missing or placeholder `ConnectionStrings:DefaultConnection` (`ConfigurationPlaceholder.IsUsable`).
- Requires `JwtSettings:Secret` to be at least **32 bytes** (256 bits) for HMAC-SHA256.
- Outside `Development`, requires `FRONTEND_URL` (`App:FrontendUrl`) to be an absolute `https://` URL.
- Requires `Email:FromAddress` whenever `Email:SendGrid:ApiKey` is set.
- Validates `ApiKeyEncryption:Key` decodes to 32 bytes (Base64) when configured.
- Validates `AudioPipeline` settings (including `VERTEX_AI_PROJECT_ID` when `AudioPipeline:Provider=vertex_ai`).

### Local Development Secrets
```bash
dotnet user-secrets --project VoxSpend.WebApi set "JwtSettings:Secret" "$(openssl rand -base64 48)"
dotnet user-secrets --project VoxSpend.WebApi set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=<POSTGRES_PASSWORD>"
dotnet user-secrets --project VoxSpend.WebApi set "ApiKeyEncryption:Key" "$(openssl rand -base64 32)"
```
Alternatively, place local overrides in `VoxSpend.WebApi/appsettings.Local.json` (gitignored).

## 2. Authentication, Sessions & BYOK Encryption

- **Password Hashing (`PasswordService.cs`)**: Uses PBKDF2-HMAC-SHA512 at `210,000` iterations with a 16-byte CSPRNG salt and 64-byte hash (`CryptographicOperations.FixedTimeEquals`), transparently upgrading legacy hashes on login.
- **Password Reset Tokens (`PasswordService.cs`)**: Tokens are hashed with SHA-256 before caching with a fixed 30-minute expiration (`ExpiresAtUtc` is preserved if password validation fails) and single-use invalidation. The SPA clears `?token=` from the browser URL via `navigate(..., { replace: true })`.
- **JWT & Refresh Token Rotation (`AuthenticationExtensions.cs`, `RefreshTokenService.cs`, `useTokenStore.ts`)**:
  - Access tokens live **only in browser memory** (`10` min default, `15` min in `appsettings.Production.json`, `ClockSkew = TimeSpan.Zero`).
  - Refresh tokens are stored in the database as lowercase SHA-256 hashes and delivered via an `HttpOnly`, `Secure` cookie scoped to `/api/auth`.
  - Every refresh rotates the token. Presenting an already-revoked token revokes all sessions for that user, with a 30-second grace window (`RotationGracePeriod`) when the replacement token has not yet been used.
  - Cookie-only auth routes (`refresh-token`, `logout`) enforce `[RequireClientHeader]` (`X-VoxSpend-Client`) as CSRF protection alongside CORS.
- **OAuth (`OAuthAccountResolver.cs`, `UriValidationService.cs`)**: Redirect URIs are checked against `OAuth:AllowedRedirectHosts` (falling back to `FRONTEND_URL` host in production, HTTPS-only outside Development) with client `state` verification. Accounts merge by email only when the provider verified the email (Google `verified_email`; Microsoft personal tenant `tid`).
- **BYOK Encryption (`AesGcmApiKeyProtector`)**: User-supplied AI API keys are encrypted with AES-256-GCM (12-byte random nonce, 16-byte tag) bound via AAD to `user-ai-key:{userId:N}:{provider}` and returned write-only as a 4-character `keyHint`.

## 3. HTTP Security Headers, CSP & CORS

- **API Responses (`HttpPipelineExtensions.ApplySecurityHeaders`)**: Emits `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and for `/api/*`: `Cache-Control: no-store`, `Pragma: no-cache`, and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. `ExceptionHandlingMiddleware` re-applies these headers after `Response.Clear()` so unhandled errors keep security headers intact.
- **Static SPA & Worker Proxy (`voxspend.client/public/_headers`, `worker/index.ts`)**: Enforces `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: microphone=(self), camera=(), geolocation=()`, and a strict `Content-Security-Policy`.
- **CORS (`CorsExtensions.cs`)**: Production allows only explicit origins from `Cors:AllowedOrigins` and `FRONTEND_URL` (`AllowCredentials()` without wildcard origins).

## 4. Rate Limiting, AI Safety & Privacy Telemetry

- **Rate Limiting (`RateLimitingExtensions.cs`)**: Enforces `AuthPolicy`, `RegisterPolicy`, `PasswordResetPolicy`, `ApiPolicy`, and `GlobalPolicy`. Behind the Cloudflare Worker proxy, configure matching `Proxy:SharedSecret` (API) and `PROXY_SECRET` (Worker) so `CF-Connecting-IP` is honored safely without allowing header spoofing.
- **FFmpeg & Upload Hardening (`VoiceController.cs`, `AudioTranscoder.cs`)**: Validates audio magic bytes and 10 MB upload limits; FFmpeg invocations restrict `-protocol_whitelist file`, strip non-audio streams (`-vn -sn -dn`), cap duration/size (`-t 180`, `-fs 20971520`), and enforce a 45-second cancellation-linked timeout.
- **AI Assistant Safety (`AssistantQueryTools.cs`, `AssistantPrompt.cs`)**: Uses 6 read-only query tools filtered strictly by `userId` (zero AI-generated SQL) and escapes `<`/`>`/`&` inside `<tool_result>` JSON payloads.
- **Privacy-Aware Monitoring (`SentryEventScrubber.cs`, `src/lib/monitoring.ts`)**: Sentry is disabled unless a DSN is configured. When enabled, request bodies, cookies, query strings, auth/proxy headers, emails, audio, and transcripts are scrubbed; users are tagged by GUID only.

## 5. Production Checklist

- [ ] Set `ConnectionStrings__DefaultConnection` (`DATABASE_URL`) with SSL enabled (`SSL Mode=Require`).
- [ ] Set `JwtSettings__Secret` (`JWT_SECRET`, >= 32 bytes) and `ApiKeyEncryption__Key` (`API_KEY_ENCRYPTION_KEY`, 32-byte Base64).
- [ ] Set `FRONTEND_URL` (`https://...`) and `OAuth__AllowedRedirectHosts__0` to your production frontend origin/host.
- [ ] Set `Auth__RefreshCookieSameSite=Lax` when serving `/api/*` through the Cloudflare Worker proxy, and configure matching `Proxy__SharedSecret` / `PROXY_SECRET`.
- [ ] Keep `DatabaseSettings:SeedDemoData=false` and `DatabaseSettings:AutoMigrate=false` in production.
