# VoxSpend 完整部署设定清单（Setup Checklist）

> 这份清单把散落在 `DEPLOYMENT.md`、`MOBILE_SETUP.md`、`SECURITY-CONFIGURATION.md`、`CLAUDE.md` 里的设定集中在一起，并标出目前代码与文档对不上、或还没决定的地方。
> 整理日期：2026-11-27；2026-12-06 更新为 Cloudflare Worker 部署方式。

## 架构总览

```
浏览器 / Android App (Capacitor)
        │ HTTPS
        ▼
Cloudflare Worker (SPA + /api 代理) ──▶  Azure Web App "voxspend" (.NET 10 API)  ──▶  Supabase PostgreSQL
                                                │
                                                ├─ AI：OpenRouter / OpenAI / Anthropic / Gemini
                                                ├─ 语音：Azure Speech / Deepgram / Vosk
                                                ├─ 邮件：SendGrid
                                                ├─ OAuth：Google / Microsoft
                                                └─ 监控：Sentry（可选）
```

建议的设定顺序：**0 安全清理 → 1 Supabase → 2 第三方 Key → 3 Azure → 4 Cloudflare → 5 OAuth → 6 Android → 7 验收**。

---

## 0. 🚨 先做：安全清理

- [ ] **轮换已经进了 git 的密钥。** 旧的 `AZURE-WEBAPP-SETUP.md`（已删除，内容并入 `DEPLOYMENT.md`）第 2 步曾写着真实的 OpenRouter key、Deepgram key、Supabase 数据库密码和 JWT secret。它们已经在 git 历史里，删文件不够，必须：
  - [ ] OpenRouter：撤销旧 key，生成新 key
  - [ ] Deepgram：撤销旧 key，生成新 key
  - [ ] Supabase：重设数据库密码
  - [ ] JWT secret：重新生成（见 3.2）
  - [ ] 然后把文档里的值换成占位符（`<OPENROUTER_API_KEY>` 之类）
- [ ] 那个旧 JWT secret 只有 30 个字符，**少于 API 启动要求的 32 bytes**，用它启动会直接失败。
- [ ] `voxspend.client/localhost.key` / `localhost.pem`（本地开发用的 HTTPS 证书私钥）被提交了。只用于本机开发问题不大，但建议移出 git 并加进 `.gitignore`。
- [ ] `voxspend.client/.env.mobile` 被提交了（目前只有局域网 IP，不算机密）。建议移出 git，只留 `.env.mobile.example`。

---

## 1. Supabase（数据库）

- [ ] 建立 Supabase project，记下数据库密码（只显示一次）。
- [ ] 取得连接字符串：Project → **Connect**。
  - ⚠️ Supabase 的 **Direct connection（`db.<ref>.supabase.co`）只支持 IPv6**，Azure Web App 出站是 IPv4，会连不上。请改用 **Session pooler**（`aws-0-<region>.pooler.supabase.com:5432`，用户名是 `postgres.<project-ref>`）。
  - 如果用 Transaction pooler（端口 6543），Npgsql 连接字符串要加 `No Reset On Close=true;Max Auto Prepare=0`。不确定就用 Session pooler。
  - 转成 Npgsql 格式，例如：
    ```
    Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<密码>;SSL Mode=Require;Trust Server Certificate=true
    ```
- [ ] **建表（跑 migrations）**。API 默认 `DatabaseSettings:AutoMigrate=false`，**不会自动建表**（`DEPLOYMENT.md` 写“会自动建表”是旧的说法）。二选一：
  - 本机执行（推荐，每次有新 migration 都要做一次）：
    ```bash
    ConnectionStrings__DefaultConnection="<上面的连接字符串>" \
      dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
    ```
  - 或在 Azure 设 `DatabaseSettings__AutoMigrate=true`（方便，但每次启动都会对正式库跑 migration）。
- [ ] 正式环境保持 `DatabaseSettings:SeedDemoData=false`（demo 账号密码是公开的）。
- [ ] 免费方案：一周没活动 project 会被暂停；记得开 Database → Backups 或用 `backup.sh`。

---

## 2. 第三方服务 API Key

| 服务 | 用途 | 必要？ | Azure 上的设定名 |
|---|---|---|---|
| OpenRouter | 默认 AI（文字→交易） | ✅ 至少要一个 AI provider | `OPENROUTER_API_KEY`（或 `AiSettings__OpenRouter__ApiKey`） |
| OpenAI / Anthropic / Gemini | 其他 AI provider | 可选 | `AiSettings__OpenAI__ApiKey`、`AiSettings__Anthropic__ApiKey`、`AiSettings__Gemini__ApiKey` |
| Azure Speech | 语音转文字（**默认 provider**） | ✅ | `AZURE_SPEECH_KEY`（或 `AzureSpeechSettings__SubscriptionKey`）；`AzureSpeechSettings__Region`（默认 `southeastasia`，必须和 Speech 资源的区域一致） |
| Deepgram | 语音转文字（备用，可按请求选 `provider=deepgram`） | 可选 | `DEEPGRAM_API_KEY`（或 `DeepgramSettings__ApiKey`） |
| Fixer.io | 汇率 | 建议 | `FIXER_IO_API_KEY` |
| SendGrid | 忘记密码邮件 | 建议（否则重设密码信不会寄出） | `Email__SendGrid__ApiKey` + `Email__FromAddress`（必须是 SendGrid 验证过的寄件人） |
| Sentry | 错误监控 | 可选 | `Sentry__Dsn` |

注意：
- AI 默认模型在 `appsettings.Production.json` 是 `deepseek/deepseek-r1:free`。免费模型有速率限制，也可能下架，正式用户多的话要换成付费模型（`AiSettings__OpenRouter__ModelName`）。
- **不要**用个人的 Claude Code / Codex 订阅来服务 app 用户。

---

## 3. Azure Web App（后端 API）

CI（`.github/workflows/voxspend.yml`）在 push 到 `master` 且前后端都通过后，自动部署到 Web App **`voxspend`**。

### 3.1 建立资源（只做一次）
- [ ] Resource group、App Service plan、Web App（runtime `DOTNET|10.0`）。指令见 `DEPLOYMENT.md` 第 2.1 节。
- [ ] ⚠️ **F1 免费方案的限制**：每天 60 分钟 CPU、没有 Always On，闲置会休眠。休眠时后台服务（定期交易生成、汇率更新）不会跑，第一个请求会冷启动很慢。正式使用建议至少 B1 并打开 Always On。
- [ ] Settings → Configuration → General：打开 **HTTPS Only**。

### 3.2 App settings（环境变量）

| 名称 | 值 / 说明 |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `DATABASE_URL` | Supabase Session pooler 连接字符串（见 1） |
| `JWT_SECRET` | `openssl rand -base64 48` 生成，≥ 32 bytes |
| `FRONTEND_URL` | 前端网址，例如 `https://voxspend.pyuan07.com`（**必填**，必须是 https；忘记密码信的链接和 CORS 都用它） |
| `Auth__RefreshCookieSameSite` | `Lax`（经 Worker 代理后 cookie 是第一方的） |
| `OPENROUTER_API_KEY` / `AZURE_SPEECH_KEY` / `FIXER_IO_API_KEY` | 见第 2 节（`DEEPGRAM_API_KEY` 可选） |
| `API_KEY_ENCRYPTION_KEY` | `openssl rand -base64 32`。用来加密用户自己填的 AI key；不设就不能让用户填自己的 key。**设了之后不要换**，换了已保存的 key 会失效，用户要重新填 |
| `AiSettings__AllowServerKeyForUsers` | 可选，默认 `true`（没填自己 key 的用户用服务器的 key）。设 `false` 就必须用自己的 key |
| `VoiceSettings__DefaultLanguage` | 可选，默认 `cn`（`zh-CN`）。`tw` = `zh-TW`，`en` = `en-US` |
| `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` | 见第 5 节 |
| `Authentication__Microsoft__ClientId` / `Authentication__Microsoft__ClientSecret` | 见第 5 节（`MICROSOFT_CLIENT_ID` 这种短名称在正式环境**没有作用**，`appsettings.Production.json` 只对应 Google） |
| `Email__SendGrid__ApiKey` / `Email__FromAddress` | 见第 2 节 |
| `OAuth__AllowedRedirectHosts__0`, `__1`… | 前端的 host，例如 `voxspend.pyuan07.com`（只写 host，不含 https://） |
| `Sentry__Dsn` | 可选 |

> 用 `__` 写的名称可以覆盖 `appsettings.json` 里任何设定，例如 `VoiceSettings__DefaultProvider=azure`。

### 3.3 GitHub → Azure 自动部署
- [ ] 建 service principal：`az ad sp create-for-rbac --name voxspend-github --role contributor --scopes /subscriptions/<id>/resourceGroups/voxspend-rg --sdk-auth`
- [ ] GitHub repo → Settings → Secrets → Actions，新增 secret **`VOXSPEND_SPN`**（workflow 读的是 `secrets.voxspend_SPN`，GitHub secret 名称不分大小写）。

### 3.4 Azure Speech + 语音转码（FFmpeg）——**必须做**
Azure Speech 是默认语音 provider。它的 REST API 只接受 WAV 或 Ogg/Opus，而 Chrome 和 Android App 录的是 WebM，Safari 录的是 MP4，所以服务器**必须有 FFmpeg** 把录音转成 16 kHz WAV。没有 FFmpeg 时，只有 Firefox（Ogg）的录音能用，其他浏览器会收到“Could not convert the recording”错误。

- [ ] Azure Portal → 建 **Speech service** 资源，Region 选 `Southeast Asia`，Pricing tier 选 **Free F0**（每月约 5 小时；超过会被拒绝，不会扣钱）。Keys and Endpoint 复制 Key 1 → Web App 的 `AZURE_SPEECH_KEY`。
- [ ] 在 Web App 上提供 FFmpeg（CI 是 zip 部署，系统里没有 ffmpeg）：
  - Linux Web App：Kudu SSH（`https://voxspend.scm.azurewebsites.net/webssh/host`）里下载 ffmpeg 静态版到 `/home/site/ffmpeg/`（`/home` 会保留），然后设 `FFMpeg__BinaryFolder=/home/site/ffmpeg`。
  - Windows Web App：Kudu Debug console 把 `ffmpeg.exe` 放到 `D:\home\site\ffmpeg\`，设 `FFMpeg__BinaryFolder=D:\home\site\ffmpeg`。
  - 或改用 Docker 部署（`Dockerfile` 已经装了 ffmpeg）。
- [ ] 部署后用 Chrome 录一段中文，Log stream 里应看到 `Sending ... bytes to Azure Speech (zh-CN)`，不应看到 `FFMpeg transcoding failed`。
- 语言：前端不选语言时（“auto”）用 `VoiceSettings:DefaultLanguage`，默认 `cn`（`zh-CN`）。Azure 这个 API 不能自动识别语言；夹杂常见英文词通常没问题，整句英文请选 `en`。

---

## 4. Cloudflare Worker（前端 + /api 代理）

前端是一个带静态资源的 Cloudflare Worker（`voxspend.client/wrangler.jsonc`）：它提供 `dist/` 里的 SPA，并由 `worker/index.ts` 把 `/api/*` 和 `/healthcheck` 转发到 Azure。这样 API 和前端同源，refresh cookie 是第一方的，Safari 重新整理也不会登出。

- [ ] Workers & Pages → Create → **Import a repository** → 选这个 repo，production branch `master`。
- [ ] Build 设定：

  | 设定 | 值 |
  |---|---|
  | Root directory | `voxspend.client` |
  | Build command | `npm run build` |
  | Deploy command | `npx wrangler deploy` |

- [ ] Build 变量：`NODE_VERSION=22`，可选 `VITE_SENTRY_DSN`。**不要设 `VITE_API_BASE_URL`**：网页版会呼叫同源的 `/api`。`VITE_*` 是 build 时写进去的，改完要重新部署。
- [ ] Runtime 变量 `API_ORIGIN`（`wrangler.jsonc` 已设为 `https://voxspend.azurewebsites.net`）。
- [ ] Settings → Domains & Routes 加自订网域（例如 `voxspend.pyuan07.com`），并同步更新 Azure 的 `FRONTEND_URL`、`OAuth__AllowedRedirectHosts__*`，以及 Google / Microsoft OAuth 的 redirect URI。
- [ ] `public/_headers`（快取与安全 header）已在 repo；SPA fallback 由 `wrangler.jsonc` 的 `not_found_handling` 处理。

---

## 5. OAuth（Google / Microsoft 登入）

前端的 redirect URI 是 `${window.location.origin}/login`，所以每个前端网址都要登记 `https://<前端网址>/login`。

### Google（Google Cloud Console → APIs & Services → Credentials）
- [ ] OAuth consent screen：填 app 名称、支援邮箱；scopes 用 `email`、`profile`、`openid`。测试阶段只有 Test users 能登入，要 **Publish app** 才对所有人开放。
- [ ] 建 OAuth client（Web application）：
  - Authorized JavaScript origins：`https://<前端网域>`
  - Authorized redirect URIs：`https://<前端网域>/login`（本机开发再加 `http://localhost:5173/login`）
- [ ] Client ID / Secret 放到 Azure 的 `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET`。

### Microsoft（Azure Portal → Microsoft Entra ID → App registrations）
- [ ] New registration，Supported account types 选“任何组织目录中的帐户和个人 Microsoft 帐户”。
- [ ] Authentication → 加 **Web** 平台，Redirect URI：`https://<前端网域>/login`。
- [ ] Certificates & secrets → 新增 client secret（**有到期日，记得在到期前更新**）。
- [ ] 放到 Azure 的 `MICROSOFT_CLIENT_ID` / `MICROSOFT_CLIENT_SECRET`。

---

## 6. Android（Capacitor）

### 6.1 开发环境
- [ ] Android Studio（内建 JDK 17 即可）、Android SDK，设定 `ANDROID_HOME`。
- [ ] `cd voxspend.client && npm install`
- [ ] 复制 `.env.mobile.example` → `.env.mobile`，设定 `VITE_API_BASE_URL`：
  - 模拟器连本机 API：`http://10.0.2.2:5298/api`
  - 实机连本机 API：`http://<电脑局域网 IP>:5298/api`（API 要 listen 在 `0.0.0.0`，防火墙放行 5298）
  - 正式版：`https://voxspend.azurewebsites.net/api`，并设 `VITE_USE_HTTPS=true`
- [ ] `npm run cap:build`（build + sync），然后 `npm run cap:open:android` 用 Android Studio 跑。
- [ ] ⚠️ `mobile:build` / `mobile:release` 脚本用的是 `gradlew.bat`，**只能在 Windows 跑**。Mac/Linux 请改用 `cd android && ./gradlew assembleDebug`。

### 6.2 🔴 目前会坏的地方（上架前必须修）
- [ ] **缺麦克风权限。** `android/app/src/main/AndroidManifest.xml` 只有 `INTERNET`，没有 `RECORD_AUDIO`（和 `MODIFY_AUDIO_SETTINGS`）。语音记帐在 Android App 里会拿不到麦克风。需要加：
  ```xml
  <uses-permission android:name="android.permission.RECORD_AUDIO" />
  <uses-permission android:name="android.permission.MODIFY_AUDIO_SETTINGS" />
  ```
- [ ] **Google / Microsoft 登入在 App 内不会成功。** App 的 origin 是 `http(s)://localhost`，所以 redirect URI 变成 `https://localhost/login`，不在 `OAuth:AllowedRedirectHosts` 里，Google 也不接受。需要另外实作（例如 `@capacitor/browser` 开系统浏览器 + App Link / 自订 scheme 回到 App）。在那之前，App 里只能用 email + 密码登入。
- [ ] **需验证：登入状态能否在 App 重开后保留。** Refresh token 放在 HTTP-only cookie（`SameSite=None`）。App 开了 `CapacitorHttp`（原生 HTTP，不受 CORS 限制），但 cookie 能否被原生层保存并送回 `/api/auth/refresh-token` 还没测过。若不行，App 每次重开都要重新登入。
- [ ] 正式版要拿掉 `android:usesCleartextTraffic="true"`（只给开发连 http 用）。

### 6.3 上架 Google Play
- [ ] 建 upload keystore（**备份好，丢了就不能更新 App**）：
  ```bash
  keytool -genkey -v -keystore voxspend-upload.jks -keyalg RSA -keysize 2048 -validity 10000 -alias voxspend
  ```
- [ ] 在 `android/app/build.gradle` 加 `signingConfigs.release`（密码放 `~/.gradle/gradle.properties` 或环境变量，**不要进 git**）。目前 release 没有签名设定。
- [ ] 每次发版递增 `versionCode`（目前 1）、`versionName`（目前 "1.0"）。
- [ ] `./gradlew bundleRelease` → `android/app/build/outputs/bundle/release/app-release.aab`。
- [ ] Google Play Console（一次性 US$25）：App 资讯、图示（512×512）、Feature graphic（1024×500）、截图、**隐私权政策网址**（必填，因为有麦克风与财务资料）、Data safety 表单、内容分级。
- [ ] 新的个人开发者帐号要先做 **封闭测试（至少 12 名测试者、连续 14 天）** 才能申请正式上架。
- [ ] App 图示 / 启动画面：`npx @capacitor/assets generate`（需要 `assets/icon.png`、`assets/splash.png`）。

---

## 7. 上线验收

- [ ] `https://voxspend.azurewebsites.net/healthcheck` 回 200
- [ ] Azure Log stream 没有设定错误（缺 `FRONTEND_URL`、JWT 太短、连不上 DB、有 pending migrations 的警告）
- [ ] 前端：注册 → 登入 → **重新整理页面仍保持登入**（Safari 也要测，见下方“待决定”）
- [ ] 文字记帐、语音记帐（网页 + Android）
- [ ] 忘记密码：收到信，链接指向前端网址
- [ ] Google / Microsoft 登入（网页）
- [ ] Assistant（“Ask your data”）能回答
- [ ] 定期交易隔天有自动产生（确认 Azure 没休眠）

---

## 8. 目前未知 / 待决定的事项

| # | 问题 | 影响 | 建议 |
|---|---|---|---|
| 1 | ~~正式 API 网址到底是哪个？~~ **已定**：网页版用同源 `/api`（Worker 转发到 `voxspend.azurewebsites.net`），App 用 `VITE_API_BASE_URL`。原本的问题： 文档有 `voxspend.azurewebsites.net`（Web App）、`voxspend-demo.eastus.azurecontainer.io:8080`（旧的 Container Instances），程式码 `mobile.config.ts` 的预设 fallback 是 `https://voxspend.pyuan07.online/api` | 前端 / App 连错 API | 定下一个，统一所有文档与 `.env.example` |
| 2 | ~~API 是否要放在前端同网域~~ **已用 Worker 代理解决**，设 `Auth__RefreshCookieSameSite=Lax`。原本的问题：API 是否要放在前端同网域的子网域（例如 `api.pyuan07.online` + `app.pyuan07.online`） | Safari / 封锁第三方 cookie 的浏览器每次重新整理都会被登出 | 做的话设 `Auth__RefreshCookieSameSite=Lax`（`TASK.md` 里唯一未完成的 INFRA 项） |
| 3 | Azure 用 F1 免费还是 B1 | 休眠 → 后台工作不跑、冷启动慢 | 有真实用户就上 B1 + Always On |
| 4 | ~~语音 provider~~ | 已定：Azure Speech，默认中文（`cn`） | 记得做 3.4 的 FFmpeg |
| 5 | Android 的 OAuth 与 cookie 登入流程 | 见 6.2 | 要先决定是否在 App 支援社群登入 |
| 6 | 是否要做 iOS | `@capacitor/ios` 已安装，但没有 `ios/` 专案、没有文档 | 需要 Mac + Apple Developer（US$99/年） |
| 7 | OAuth 新用户撞名无法注册 | 两个同名 Google 用户，第二个注册失败 | `TASK.md` 待办，产生唯一 username |
| 8 | JWT access token 时效 | `appsettings.Production.json` 设 60 分钟，`CLAUDE.md` 写 10 分钟 | 确认要用哪个 |
| 9 | 隐私权政策 / 服务条款页面 | Google Play 与 OAuth consent screen 都要求 | 需要写一页放在前端 |

## 9. 需要整理的文档

| 文档 | 状况 | 建议 |
|---|---|---|
| `DEPLOYMENT.md` | ✅ 已重写（2026-12-06）：Azure Web App + Cloudflare Worker + Supabase session pooler，并已并入 `AZURE-WEBAPP-SETUP.md` | — |
| `MOBILE_SETUP.md` | 没提麦克风权限、签名、Play 上架、OAuth 限制；有些说明与 Capacitor 7 不符 | 补上 6.2、6.3 |
| `SECURITY-CONFIGURATION.md` | 通用范例程式码（未必与实作一致） | 改成指向实际设定（`ExceptionMapper`、`RateLimiting` 等） |
| `.env.template`（根目录） | 还有 `AiSettings__DeepSeek__ApiKey`（已没有这个 provider） | 更新为现有 provider |
| `README.md` | 431 行，未确认是否反映 Cloudflare / .NET 10 / Supabase 现况 | 加一个“部署”段落链接到本清单 |
