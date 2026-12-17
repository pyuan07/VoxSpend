# VoxSpend Test Suite

VoxSpend uses **NUnit**, **Moq**, **FluentAssertions 7.x**, and **AutoFixture** for backend tests, alongside **Vitest** and **Playwright** in `voxspend.client`.

## Backend Structure (`VoxSpend.Tests/`)

```text
VoxSpend.Tests/
├── Unit/                 # Unit tests for services, controllers, mappers, AI, OAuth, and infrastructure
│   ├── Ai/
│   ├── Assistant/
│   ├── AudioPipeline/
│   ├── Configuration/
│   ├── Controllers/
│   ├── Currency/
│   ├── Infrastructure/
│   ├── Mapping/
│   ├── Monitoring/
│   ├── OAuth/
│   ├── Seeding/
│   ├── Services/       # incl. RecurringTransactions/ and voice provider tests
│   ├── TransactionExtraction/
│   └── UserAi/
├── Integration/          # Real PostgreSQL & WebApplicationFactory integration tests (VOXSPEND_TEST_POSTGRES)
├── AiEval/               # Explicit paid LLM extraction evaluation harness ([Category("AiEval")])
├── AudioCompare/         # Explicit side-by-side legacy vs Vertex AI audio harness ([Category("AudioCompare")])
├── Helpers/              # TestBase, TestDataBuilder, MockFactory.cs (TestMockFactory)
└── TestSettings/         # NUnit.runsettings
```

## Key Test Suites & Invariants

- **`Unit/Mapping/MappingTests.cs`**: Uses reflection (`AssertCopiesMatchingProperties`) to fail whenever a same-named scalar property is added to an entity and DTO without updating the hand-written mapper.
- **`Integration/PostgresMoneyTests.cs` & `Integration/ApiTests.cs`**: Run against real PostgreSQL (`[Category("Postgres")]`) to verify atomic `ExecuteUpdateAsync` balance updates under `Task.WhenAll` contention, EF migrations, and full HTTP endpoints.
- **`AiEval/AiExtractionEval.cs`**: Scores extraction accuracy per provider/model (`[Category("AiEval"), Explicit]`).
- **Frontend (`voxspend.client/src/**/*.test.ts` & `e2e/`)**: Vitest covers stores, hooks, API clients, and pure utilities (including `i18n.test.ts` 3-locale parity and `categoryIcons.test.ts` Lucide resolution against `CategoryConfiguration.cs`); Playwright covers end-to-end flows on desktop and mobile viewports.

## Running Tests

### Backend (.NET 10)
```bash
# Run all unit tests (excludes paid LLM evaluation suites)
dotnet test VoxSpend.Tests --filter "Category!=AiEval"

# Run a specific test fixture or method
dotnet test VoxSpend.Tests --filter "FullyQualifiedName~AuthServiceTests"
dotnet test VoxSpend.Tests --filter "Name=ResetPasswordAsync_InvalidPasswordDoesNotExtendTokenTtl"
```

To run PostgreSQL integration tests locally, point `VOXSPEND_TEST_POSTGRES` at a **throwaway** database (these tests drop and re-create it):
```bash
VOXSPEND_TEST_POSTGRES="Host=localhost;Port=5434;Database=voxspend_test;Username=voxspend;Password=<password>" \
  dotnet test VoxSpend.Tests --filter "Category=Postgres"
```

To run the explicit paid evaluation suites:
```bash
AI_EVAL_PROVIDER=openrouter OPENROUTER_API_KEY=<key> dotnet test VoxSpend.Tests --filter "Category=AiEval"
```

### Frontend (`voxspend.client`)
```bash
npm test              # Vitest unit tests
npm run test:coverage # Generates coverage/lcov.info
npm run test:e2e      # Playwright E2E (requires running API + Postgres; see ../docs/TESTING.md)
```
