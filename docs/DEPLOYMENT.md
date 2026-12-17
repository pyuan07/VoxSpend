# VoxSpend Deployment Guide

How production is set up today:

```
Browser ──HTTPS──▶ Cloudflare Worker (voxspend.client/worker)          ──▶ Azure Web App "voxspend" ──▶ Supabase PostgreSQL
                   ├─ serves the built SPA (dist/)                          (.NET 10 API)                 (session pooler)
                   └─ forwards /api/* and /healthcheck to the API ─────────┘
```

- **API**: Azure Web App (e.g. `https://<your-api-app>.azurewebsites.net`), deployed by GitHub Actions (`.github/workflows/voxspend.yml`) on every push to `master` once the backend and frontend jobs pass.
- **Frontend**: a Cloudflare Worker with static assets (`voxspend.client/wrangler.jsonc`, `voxspend.client/worker/index.ts`), on a custom domain such as `voxspend.example.com`.
- **Database**: Supabase PostgreSQL.

Why the Worker forwards `/api`: the SPA keeps the access token in memory and restores the session on reload from an HTTP-only refresh cookie. If the browser called `*.azurewebsites.net` directly, that cookie would be third-party and Safari (and any browser that blocks third-party cookies) would sign users out on every reload. Through the Worker the API is on the frontend's own origin, so the cookie is first-party. The web build therefore calls the relative `/api` (`src/config/mobile.config.ts`) and needs no `VITE_API_BASE_URL`.

Android/iOS: [MOBILE_SETUP.md](MOBILE_SETUP.md). Secrets and security settings: [SECURITY-CONFIGURATION.md](SECURITY-CONFIGURATION.md).

## 1. Database (Supabase)

1. Create a project and note the database password (shown once).
2. Project → **Connect** → use the **Session pooler** connection (`aws-0-<region>.pooler.supabase.com:5432`, user `postgres.<project-ref>`). The direct connection (`db.<ref>.supabase.co`) is IPv6-only and Azure Web Apps connect over IPv4. In Npgsql format:
   ```
   Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<password>;SSL Mode=Require;Trust Server Certificate=true
   ```
   With the transaction pooler (port 6543) add `No Reset On Close=true;Max Auto Prepare=0`.
3. Apply the migrations. The API does **not** create tables on its own (`DatabaseSettings:AutoMigrate` is `false` outside Development); run this after every release that adds a migration:
   ```bash
   ConnectionStrings__DefaultConnection="<connection string>" dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
   ```
   Setting `DatabaseSettings__AutoMigrate=true` on the Web App also works, but then every start migrates the production database.
4. Keep `DatabaseSettings:SeedDemoData` off in production: the demo account's password is public.

## 2. API (Azure Web App)

### 2.1 Create the resources (once)

```bash
az login
az group create --name voxspend-rg --location eastus
az appservice plan create --name voxspend-plan --resource-group voxspend-rg --sku F1
az webapp create --name voxspend --resource-group voxspend-rg --plan voxspend-plan --runtime "DOTNET|10.0"
az webapp update --name voxspend --resource-group voxspend-rg --https-only true
```

The F1 (free) plan sleeps when idle and has no Always On: background jobs (recurring transactions, exchange rates) don't run while it sleeps and the first request is slow. Use B1 with Always On once real users depend on it.

F1 also has a daily CPU quota (60 minutes). Deploys, restarts and cold starts (the first request after the app slept) use a lot of it, as does converting recordings with FFmpeg. When it runs out, Azure stops the app until the quota resets the next day: the site shows "Error 403 - This web app is stopped" and `az webapp show --name voxspend --resource-group voxspend-rg --query usageState` says `Exceeded`. That is not a crash and needs no redeploy. To save quota, CI only redeploys the API when API files change (section 2.3).

### 2.2 App settings

Set these under Settings → Environment variables (or `az webapp config appsettings set --name voxspend --resource-group voxspend-rg --settings NAME=value ...`). Names with `__` override any `appsettings.json` key; the short names (`DATABASE_URL`, …) are the `${...}` placeholders in `appsettings.Production.json`.

| Name | Value |
|------|-------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `DATABASE_URL` | the Supabase connection string from step 1 |
| `JWT_SECRET` | at least 32 bytes, e.g. `openssl rand -base64 48` |
| `FRONTEND_URL` | the frontend origin, e.g. `https://voxspend.example.com` (CORS and the links in password-reset emails) |
| `OAuth__AllowedRedirectHosts__0` | the frontend host, e.g. `voxspend.example.com` (no scheme) |
| `Auth__RefreshCookieSameSite` | defaults to `Lax` when `Proxy__SharedSecret` is set (first-party Worker proxy); set `None` for cross-site API origins |
| `AllowedHosts` | narrow from `*` to your App Service / API hostname (e.g. `voxspend-api.azurewebsites.net`) |
| `Proxy__SharedSecret` | a long random value, e.g. `openssl rand -base64 32`; the same value as the Worker's `PROXY_SECRET` (section 3). Without it every request through the Worker looks like it comes from a few Cloudflare addresses, so all users share one login / register / password-reset limit |
| `OPENROUTER_API_KEY` | default AI provider. Others: `AiSettings__OpenAI__ApiKey`, `AiSettings__Anthropic__ApiKey`, `AiSettings__Gemini__ApiKey` |
| `AZURE_SPEECH_KEY` | default speech provider (region `southeastasia`, override with `AzureSpeechSettings__Region`) |
| `DEEPGRAM_API_KEY` | optional second speech provider |
| `FIXER_IO_API_KEY` | exchange rates |
| `API_KEY_ENCRYPTION_KEY` | `openssl rand -base64 32`; lets users save their own AI keys. When rotating, move the retiring key(s) into `ApiKeyEncryption__PreviousKeys` (comma-separated) so existing saved keys continue to decrypt |
| `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET` | Google sign-in (section 4) |
| `Authentication__Microsoft__ClientId`, `Authentication__Microsoft__ClientSecret` | Microsoft sign-in (section 4) |
| `Email__SendGrid__ApiKey`, `Email__FromAddress` | password-reset emails (the sender must be verified in SendGrid) |
| `FFMpeg__BinaryFolder` | folder holding `ffmpeg` (section 2.4) |
| `AUDIO_PIPELINE_PROVIDER` | optional: `legacy` (default, speech-to-text + AI) or `vertex_ai` (audio straight to Gemini, section 2.5) |
| `VERTEX_AI_PROJECT_ID`, `VERTEX_AI_LOCATION`, `VERTEX_AI_MODEL` | with `vertex_ai`: Google Cloud project, region (default `us-central1`; `asia-southeast1` is nearest to `southeastasia`), model (default `gemini-2.5-flash`) |
| `GOOGLE_APPLICATION_CREDENTIALS` | with `vertex_ai`: path to the Google credentials JSON (section 2.5) |
| `VERTEX_AI_FALLBACK_TO_LEGACY` | optional, default `true`: a failed Gemini call re-runs the recording through speech-to-text + AI |
| `VERTEX_AI_THINKING_BUDGET` | optional: `0` turns off thinking on Gemini 2.5 Flash (faster, cheaper); unset = model default |
| `Sentry__Dsn` | optional error monitoring |

### 2.3 Deploy from GitHub Actions

1. Create a service principal:
   ```bash
   az ad sp create-for-rbac --name voxspend-github --role contributor --scopes /subscriptions/<subscription-id>/resourceGroups/voxspend-rg --sdk-auth
   ```
2. GitHub → Settings → Secrets and variables → Actions → add `AZURE_CREDENTIALS` with the JSON output (for `secrets.AZURE_CREDENTIALS`), and add repository variable `AZURE_WEBAPP_NAME` with your Azure Web App name.
3. Push to `master`. The workflow builds, runs the tests and the frontend lint/test/build, then deploys `VoxSpend.WebApi` if the push changed API files (`VoxSpend.Core/`, `VoxSpend.Data/`, `VoxSpend.WebApi/`, `Directory.*.props`, `global.json`, `VoxSpend.sln`). Frontend-, test- or docs-only pushes don't restart the API; the job summary says which it did. To deploy anyway, run the workflow from the Actions tab (Run workflow on `master`).

### 2.4 FFmpeg for Azure Speech

Azure Speech's REST API accepts only WAV or Ogg/Opus, but Chrome and Android record WebM and Safari records MP4, so the API converts recordings with FFmpeg. The zip deployment has no FFmpeg:

- Linux Web App: in Kudu SSH (`https://voxspend.scm.azurewebsites.net/webssh/host`) put a static `ffmpeg` build in `/home/site/ffmpeg/` and set `FFMpeg__BinaryFolder=/home/site/ffmpeg`.
- Windows Web App: put `ffmpeg.exe` in `D:\home\site\ffmpeg\` and set `FFMpeg__BinaryFolder=D:\home\site\ffmpeg`.
- Or deploy the `Dockerfile`, which installs FFmpeg.

Without it only Firefox recordings (Ogg) work; the others fail with "Could not convert the recording".

### 2.5 Direct audio with Vertex AI (optional)

With `AUDIO_PIPELINE_PROVIDER=vertex_ai` a recording is sent straight to Gemini, which returns the transactions as JSON in one call (no separate speech-to-text). Keys follow the usual rule: a user who saved their own **Gemini** key in Settings → AI uses it through the Gemini API; a user whose own key is for another provider keeps speech-to-text + their AI; everyone else uses your Vertex AI project. Switching back is `AUDIO_PIPELINE_PROVIDER=legacy`, no deploy needed.

1. In Google Cloud: enable the Vertex AI API (`gcloud services enable aiplatform.googleapis.com --project <project>`) and create a service account with the **Vertex AI User** role (`roles/aiplatform.user`).
2. Give the API its credentials through Application Default Credentials. The Azure Web App isn't on Google Cloud, so point `GOOGLE_APPLICATION_CREDENTIALS` at a JSON file:
   - keyless (preferred): a Workload Identity Federation credential configuration for Azure (`gcloud iam workload-identity-pools create-cred-config ...`), or
   - a service-account key: upload it in Kudu to `/home/site/secrets/vertex.json` (outside `wwwroot`) and set `GOOGLE_APPLICATION_CREDENTIALS=/home/site/secrets/vertex.json`.
   Locally, `gcloud auth application-default login` is enough. Never commit the file or put its contents in app settings.
3. Set `VERTEX_AI_PROJECT_ID` (and optionally `VERTEX_AI_LOCATION` / `VERTEX_AI_MODEL`), then `AUDIO_PIPELINE_PROVIDER=vertex_ai`. Startup fails if the project is missing; missing credentials show up on the first recording (logged with `error_type=auth`, and the recording falls back to speech-to-text + AI).

Keep FFmpeg (section 2.4): Gemini's documented formats are WAV, MP3, AIFF, AAC, Ogg and FLAC, so WebM (Chrome, Android) and MP4 (Safari, iOS) recordings are converted to FLAC first; without FFmpeg they are sent as recorded.

Each attempt logs one `VoxSpend.AudioPipeline` line with `provider`, `backend`, `key_owner`, `latency_ms`, `audio_size_bytes`, `mime_type`, `input_tokens`, `output_tokens`, `success`, `error_type` and `fallback`, so the two pipelines can be compared in production. To compare them on one recording locally, see the `AudioCompare` test (`VoxSpend.Tests/AudioCompare/AudioPipelineComparison.cs`).

## 3. Frontend (Cloudflare Worker)

`voxspend.client/wrangler.jsonc` defines the Worker: it serves `dist/` (with single-page-app fallback, so `/login` etc. survive a reload) and runs `worker/index.ts` first for `/api/*` and `/healthcheck`. `public/_headers` sets caching and security headers.

1. Cloudflare dashboard → Workers & Pages → Create → **Import a repository** → this repository, production branch `master`.
2. Build settings:

   | Setting | Value |
   |---------|-------|
   | Root directory | `voxspend.client` |
   | Build command | `npm run build` |
   | Deploy command | `npx wrangler deploy` |

3. Build variables: `NODE_VERSION=22`, optionally `VITE_SENTRY_DSN`. Leave `VITE_API_BASE_URL` unset. `VITE_*` values are baked in at build time, so redeploy after changing them.
4. Runtime variable `API_ORIGIN` (Settings → Variables and Secrets): the API origin the Worker forwards to, e.g. `https://<your-api-app>.azurewebsites.net` (or put it in `voxspend.client/.dev.vars` locally).
   Secret `PROXY_SECRET` (Settings → Variables and Secrets → add, type **Secret**, or `npx wrangler secret put PROXY_SECRET`): the same value as the API's `Proxy__SharedSecret`. The Worker sends it as `X-VoxSpend-Proxy-Secret` with the visitor's `CF-Connecting-IP`, and the API trusts that address for rate limiting only when the secret matches (the Worker strips any copy a visitor sends). Set both together; change both together.
5. Settings → Domains & Routes → add the custom domain (e.g. `voxspend.example.com`), then make sure the API's `FRONTEND_URL` and `OAuth__AllowedRedirectHosts__0` (section 2.2) and the OAuth apps (section 4) use it.

A new frontend origin always needs those three updates. Preview URLs are deliberately not allowed as OAuth redirect targets.

## 4. OAuth (Google, Microsoft)

The SPA's redirect URI is `<frontend origin>/login`, so register `https://<frontend host>/login` (and `http://localhost:5173/login` for local development).

- **Google** (Cloud Console → APIs & Services → Credentials): consent screen with scopes `openid`, `email`, `profile` (publish it, or only test users can sign in); a **Web application** client with the frontend origin as an authorized JavaScript origin and `/login` as redirect URI. Put the client ID and secret in `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET`.
- **Microsoft** (Entra ID → App registrations): account types "any organizational directory and personal Microsoft accounts"; platform **Web** with the `/login` redirect URI; a client secret (it expires: renew it in time); delegated Graph permissions `User.Read`, `openid`, `profile`, `email`. Put the values in `Authentication__Microsoft__ClientId` / `Authentication__Microsoft__ClientSecret`.

## 5. Check the deployment

- `https://<frontend host>/healthcheck` and `https://<your-api-app>.azurewebsites.net/healthcheck` return 200.
- The Web App's log stream shows no configuration errors and no pending-migration warning.
- Register, sign in, then **reload the page in Safari**: you stay signed in (this proves the cookie is first-party).
- Add a transaction by text and by voice (Chrome, so FFmpeg is exercised).
- Request a password reset: the email arrives and links to the frontend.
- Sign in with Google and Microsoft.

## Troubleshooting

| Symptom | Check |
|---------|-------|
| Signed out on every reload | The site must call `/api` on its own origin (no `VITE_API_BASE_URL` in the web build) and the API should have `Auth__RefreshCookieSameSite=Lax` |
| Reloading `/login` (or any page but `/`) shows "This site can't be reached" / `ERR_FAILED` | `assets.html_handling` must stay `"none"` in `wrangler.jsonc`: a redirect of `/index.html` breaks the service worker's fallback |
| `/api` returns 404 from the Worker | `API_ORIGIN` in `wrangler.jsonc` / the dashboard; `run_worker_first` must list `/api/*` |
| Many users get 429 "Rate limit exceeded" on login or sign-up at once | `Proxy__SharedSecret` (API) and `PROXY_SECRET` (Worker) are missing or differ, so everyone is counted as the Worker's address |
| OAuth fails with "redirect URI not allowed" | `OAuth__AllowedRedirectHosts__*` and the OAuth app's redirect URIs |
| API fails at startup | Log stream: missing `DATABASE_URL`, a JWT secret shorter than 32 bytes, or an unresolved `${...}` placeholder |
| Database connection fails | Use the Supabase session pooler (IPv4), not the direct connection |

```bash
az webapp log tail --name voxspend --resource-group voxspend-rg
az webapp config appsettings list --name voxspend --resource-group voxspend-rg
az webapp restart --name voxspend --resource-group voxspend-rg
```
