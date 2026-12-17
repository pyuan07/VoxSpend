## Summary
<!-- Briefly describe what this PR changes and why. -->

## Type of Change
- [ ] Bug fix (`bugfix/`)
- [ ] Hotfix (`hotfix/`)
- [ ] New feature (`feature/`)
- [ ] Refactor / cleanup (`refactor/`)
- [ ] Performance (`perf/`)
- [ ] Documentation (`docs/`)
- [ ] Tests (`test/`)
- [ ] CI / tooling (`chore/`)

## Verification
- [ ] `dotnet build VoxSpend.sln --configuration Release`
- [ ] `dotnet test VoxSpend.Tests --filter "Category!=AiEval"`
- [ ] `cd voxspend.client && npm run lint && npm run typecheck && npm test && npm run build`
- [ ] Updated documentation / `.env.template` if configuration changed
