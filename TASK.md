# VoxSpend: Code Review Tasks

Open findings from code reviews (`/code-review` reads and updates this file). Fixed items are removed; git history has the earlier reviews.

## 🟠 High Priority

## 🟡 Medium Priority
- [ ] **[BUG]** OAuth sign-up uses the provider's display name as `Username`, and `UserService.CreateUserAsync` rejects a username that's already taken. A second new user with a common name ("John Smith") therefore can't sign up with Google or Microsoft (`OAuthAccountResolver` → `CreateUserAsync(info.Email, info.Name, ...)`). **Fix:** generate a unique username (for example, append a short suffix when it's taken).
- [ ] **[TESTING]** `Integration/PostgresExternalLoginMigrationTests` and the E2E test "reloading the page keeps the user signed in with a single token refresh" (`e2e/auth.spec.ts`) have not been run yet: they need Postgres (`VOXSPEND_TEST_POSTGRES`) and a running API (see docs/TESTING.md).

## 🟢 Low Priority
