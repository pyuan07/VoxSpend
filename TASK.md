# VoxSpend: Code Review Tasks

Last review: 2026-11-27. Scope: the uncommitted working tree (OAuth multi-provider links, in-memory access token, voice provider consolidation, controller cleanup), plus the code it touches. All code findings below were fixed on branch `claude/oauth-review-fixes`. Backend unit tests: 386 passed, 8 skipped (Postgres integration tests need `VOXSPEND_TEST_POSTGRES`; `AiEval` excluded).

## 🔴 Critical Priority
- [x] **[BUG]** Two token refreshes ran at once on page reload, and reuse detection then signed the user out on every device. **Fixed:** `useTokenStore.refreshTokens` is single-flight. `apiClient.handleTokenRefresh` uses it, and retries with a newer token when one was issued after the request was sent.

## 🟠 High Priority
- [x] **[BUG]** `OAuthAccountResolver` changed the user in several separate saves. **Fixed:**
  - Steps 2–3 now run in one transaction (`IUserService.ExecuteInTransactionAsync`).
  - A unique-index race becomes an `OAuthSignInRefusedException` ("please try again", a 400), not a 500.
  - `UserService.CreateUserAsync` (user + default account) is atomic too.
- [x] **[BUG]** The Profile page hid password change based on a provider value whose order wasn't fixed. **Fixed:**
  - The profile returns `hasPassword` (`OAuthAccountResolver.HasUsablePassword`, which also treats the legacy `"DISABLED"` placeholder as no password) and a sorted `linkedProviders`.
  - `ProfilePage` gates the security tab on `hasPassword`.
  - `UserDto.ExternalProvider` is removed.
- [ ] **[INFRA]** Signing in after a reload depends on a third-party cookie (`SameSite=None`). Safari and browsers that block third-party cookies sign users out on every reload. **Needs a hosting decision:** serve the API from a subdomain of the frontend's domain and set `Auth:RefreshCookieSameSite=Lax`. Written up in `DEPLOYMENT.md` → Troubleshooting. *Test in Safari.*

## 🟡 Medium Priority
- [x] **[BUG]** `LinkExternalLoginAsync` silently replaced an existing same-provider link. **Fixed:** it now refuses ("A different Google account is already linked"), and a unique-index violation becomes "already linked".
- [x] **[TESTING]** Added unit tests: `UserServiceExternalLoginTests` (link, no-op, other owner, second same-provider, multi-provider, unlink) and `VoiceServiceProviderTests` (default, case/trim, unknown → throws, invalid config → vosk). Added resolver tests for the transaction, the race, and `HasUsablePassword`.
- [x] **[TESTING]** Added `Integration/PostgresExternalLoginMigrationTests` (Up copies the old links; Down restores them). *Not run yet: no local Postgres was available. Run it with `VOXSPEND_TEST_POSTGRES` set.*
- [x] **[TESTING]** Added the E2E test `auth.spec.ts` → "reloading the page keeps the user signed in with a single token refresh". *Not run yet: it needs the API and Postgres running (see docs/TESTING.md).*
- [ ] **[BUG]** OAuth sign-up uses the provider's display name as `Username`, and `CreateUserAsync` rejects a username that's already taken. A second new user with a common name ("John Smith") therefore can't sign up with Google or Microsoft (`OAuthAccountResolver` → `CreateUserAsync(info.Email, info.Name, ...)`). **Fix:** generate a unique username (for example, append a short suffix when it's taken).

## 🟢 Low Priority
- [x] **[STYLE]** Errors were logged twice. **Fixed:** removed the controller-level `LogError` (and the unused loggers) in the Currency and Transfer controllers. `HandleException` now returns `ActionResult`, so the casts are gone.
- [x] **[CLEANUP]** `IUserService` lookups now return `Task<User?>`, so `login?.User!` is gone.
- [x] **[CLEANUP]** `VoiceController.GetVoiceServices` uses `_voiceServiceProvider.CurrentServiceName`; the controller no longer reads `IConfiguration`.
- [x] **[DATA]** In migration `AddUserExternalLogins`, `Down()` now copies each user's earliest link back into `Users.ExternalId`/`ExternalProvider` before dropping the table.
- [x] **[DOCS]** CLAUDE.md now covers `UserExternalLogins`, the in-memory token and single-flight refresh, and the per-request voice provider (400 on an unknown name).

## ✅ Verified in the original working tree
- [x] **[SECURITY]** The access token is no longer persisted to `localStorage`, and the old `token-storage` entry is removed on load.
- [x] **[REFACTOR]** `VoiceController` resolves providers through `IVoiceServiceProvider.GetService`.
- [x] **[REFACTOR]** The Currency and Transfer controllers extend `BaseController`, and errors go through `ExceptionMapper`.
- [x] **[REFACTOR]** The Google and Microsoft callbacks use `HandleOAuthCallback`.
- [x] **[DATA]** Multiple OAuth providers per user. The migration copies existing links before dropping the old columns.
- [x] **[CLEANUP]** The SQLite files are deleted and `*.sqlite*` is in `.gitignore`. The unused `EditTransactionPage.tsx` is removed.
- [x] **[BUG]** The 401 retry skips `/auth/` endpoints, so a failing refresh can't loop.
