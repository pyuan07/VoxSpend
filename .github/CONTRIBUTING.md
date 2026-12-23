# Contributing to VoxSpend

Thank you for considering contributing to VoxSpend!

## Getting Started

1. Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js 22.22.2+, 24.15+ or 26+ (not 23 or 25)](https://nodejs.org/), and [Docker](https://www.docker.com/) (for local PostgreSQL).
2. Start the database and configure local backend secrets using `dotnet user-secrets` or a gitignored `VoxSpend.WebApi/appsettings.Local.json` (see [README.md](../README.md#quick-start)).
3. Install frontend dependencies:
   ```bash
   cd voxspend.client
   npm install
   ```
4. Turn on the pre-commit hook, which blocks secrets and sensitive files (install [gitleaks](https://github.com/gitleaks/gitleaks) for the full scan):
   ```bash
   git config core.hooksPath .githooks
   ```

## Branch & Commit Conventions

Branch from `master` using `<type>/<short-kebab-description>`:
- `feature/` — new user-facing functionality
- `bugfix/` — bug fixes
- `hotfix/` — urgent production fixes, merged straight away
- `refactor/` — internal cleanup without behavior change
- `perf/` — performance optimizations
- `docs/` — documentation updates
- `test/` — test additions or fixes
- `chore/` — dependencies, build, CI, or tooling

## Running Checks Before Opening a PR

### Backend (.NET 10)
```bash
dotnet build VoxSpend.sln --configuration Release
dotnet test VoxSpend.Tests --filter "Category!=AiEval"
```
- The solution enforces `TreatWarningsAsErrors=true` in `Directory.Build.props`.
- PostgreSQL integration tests in `VoxSpend.Tests/Integration` run automatically when `VOXSPEND_TEST_POSTGRES` points to a throwaway database (see [docs/TESTING.md](../docs/TESTING.md)).

### Frontend (`voxspend.client`)
```bash
npm run lint
npm run typecheck
npm test
npm run build
```

## Pull Requests

- Keep PRs focused and well-scoped.
- Add unit tests for new backend services/controllers and frontend `.ts` modules (`npm run test:coverage` feeds SonarCloud's 80% new-code gate).
- Never commit secrets, personal domains, or local environment files (`.env`, `appsettings.Local.json`, `.dev.vars`, `.env.mobile`).
