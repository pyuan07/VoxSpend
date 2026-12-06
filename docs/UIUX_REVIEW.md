# VoxSpend UI/UX Backlog

The 2026-11-20 UI/UX review is mostly done: one color system and semantic tokens, Inter, lucide only, the mobile bottom bar with Record, the quick-add sheet with draft cards, `PageHeader` / `EmptyState`, one auth layout, confirm dialogs instead of `window.confirm`, infinite scroll, onboarding. The full review is in git history. These items were still open on 2026-12-06 (checked against the code):

| # | Task | Evidence |
|---|------|----------|
| S1 | **Mount the layout once, as a route.** Each page still wraps itself in `MainLayout`, so the shell remounts on every navigation. Use a React Router layout route with `<Outlet/>`. | `MainLayout` used in 18 page files, no `Outlet` |
| S6 | **Theme: add a "System" option** that follows OS changes, and an inline script in `index.html` to stop the light→dark flash on load. | `contexts/ThemeContext.tsx` reads the OS setting once |
| S7 | **Lazy-load routes** (`React.lazy`) so the auth pages don't download the charts and dashboard code. | no `lazy(` in `App.tsx` |
| V6 | **Split `TransactionForm`** (≈740 lines): move the currency/amount logic into a hook or `.ts` module (which then gets unit tests). | `components/transactions/TransactionModal/TransactionForm.tsx` |
| A3 | Respect `prefers-reduced-motion` for the pulse/float animations and the recording pulse. | no `motion-reduce` anywhere |
| A4 | Consider splitting `lib/i18n.ts` (≈2,600 lines) into one file per language. | `src/lib/i18n.ts` |
| A5 | Format numbers with the active locale, not `'en-US'`. | `lib/currencyDisplay.ts`, `lib/formatters.ts` |
| A7 | Use the haptics that exist: `mobileService.hapticFeedback` is never called. Call it when recording starts/stops and on save. | `services/mobileService.ts` |
| F4 | Four raw palette classes (`text-red-600` etc.) remain outside `components/ui`; switch them to the semantic tokens. | `grep -rE "(text\|bg\|border)-(red\|green\|blue\|gray)-[0-9]+" src --include=*.tsx` |

## Guardrails

- Pages compose `ui/*` primitives and semantic color tokens. An ESLint rule (`no-restricted-syntax`) could block raw palette classes outside `components/ui`.
- Visual regression: Playwright screenshots of Dashboard, Transactions and the add sheet, light and dark, at 375px and 1280px.
