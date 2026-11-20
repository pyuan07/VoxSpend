# VoxSpend UI/UX Review & Optimization Backlog

_Reviewed: 2026-11-20 · Scope: `voxspend.client/src` (code review; not yet checked visually in a running app)_

## TL;DR

The app is built on a good base (Tailwind + Radix/shadcn primitives + Zustand + i18n), but it looks dated for three reasons:

1. **No real design system.** Two conflicting color systems (a grayscale shadcn theme next to a sky-blue `primary-*` scale), **742 hard-coded palette classes** (`bg-blue-600`, `text-gray-600`…), no brand font, three icon libraries, and global CSS that overrides components.
2. **The main feature is buried.** Recording a voice transaction takes **4 taps** (Transactions → Add → Start voice input → Start), and the Dashboard has no "add" action at all.
3. **The app is built like a desktop admin panel.** Sidebar plus a page header that only holds a theme/language toggle, full-page spinners, plain number cards, no bottom navigation on mobile, even though this ships as a Capacitor phone app.

Fixing the foundation (Phase 0–1) first makes every later screen faster to rebuild and keeps the code consistent.

---

## Phase 0 — Foundation and cleanup (do first; mostly code quality, small visual risk)

| # | Task | Evidence | Done when |
|---|------|----------|-----------|
| F1 | **Stop loading `mobile.css` globally.** `index.css` imports it unconditionally, so on desktop web *every* `button/a` gets `min-height/min-width: 44px` and every input gets `border-radius: 0` and `-webkit-appearance: none`. `main.tsx` also imports it a second time for mobile. Move the useful bits (safe-area, touch targets) into Tailwind utilities and delete the rest. | `src/index.css:6`, `src/styles/mobile.css`, `src/main.tsx:10` | One import path; buttons and inputs render with the size and rounding set in their component classes |
| F2 | **Delete dead and legacy styles:** `App.css` (not imported; `#root { max-width:1280px; text-align:center }`, striped tables), the `.card/.btn/.btn-primary/.input` component classes, and the duplicate `.safe-area-*` definitions. | `src/App.css`, `src/index.css:8-28` | Components only use `ui/*` primitives |
| F3 | **One color system.** Remove the hard-coded `primary-50…950` sky scale from `tailwind.config.js`, pick a brand hue, and set it in the CSS variables (`--primary`, `--ring`, `--chart-*`). Today `--primary` is near-black, so "primary" buttons are black while the voice CTA is `bg-blue-600`. | `tailwind.config.js:8-21`, `src/index.css:96-147` | `grep -c "primary-[0-9]"` = 0 |
| F4 | **Add semantic tokens** for finance meaning: `--income`, `--expense`, `--transfer`, `--warning`, `--success` (light and dark). Replace the 742 `text-red-600 dark:text-red-400`-style pairs across ~40 files. | `grep -rEo "(text\|bg\|border)-(gray\|blue\|red\|green\|…)-[0-9]+"` → 742 | No raw palette classes outside `ui/`; dark mode works with no `dark:` overrides |
| F5 | **Typography.** `index.html` preconnects to Google Fonts but never loads a font. Add a typeface (e.g. Inter/Geist for UI, plus `tabular-nums` for amounts), set `fontFamily.sans`, and define a type scale. Headings are inconsistent today: `text-2xl font-semibold` (Dashboard), `text-2xl font-bold` (Transactions), `text-3xl font-bold` (Tags/Recurring/Calendar). | `index.html:19-20`, page `h1`s | One `PageHeader` component; amounts align in columns |
| F6 | **One icon library.** lucide (42 files), heroicons (9), radix-icons (1). Keep lucide; remove the other two dependencies. Replace the inline SVG `<path>` icons in `TransactionListPage`/`ProfilePage`. | `package.json` | One icon import source |
| F7 | **One toast system.** `sonner` is installed but unused; the app uses Radix toast and `use-toast`. Pick one (sonner is simpler) and remove the other. | `package.json`, `src/hooks/use-toast.ts` | One toaster mounted |
| F8 | **Remove dev leftovers from the shipped UI:** the `/test` route (`TestPage`), the "🐛 Debug Mode (Ctrl+D)" panel in `VoiceRecorder`, 45 `console.log`s, the unused `NewPendingTransactionsList.tsx`, the default `vite.svg` favicon, and the `theme-color #2563eb` that doesn't match the theme. | `App.tsx:46`, `VoiceRecorder.tsx:465`, `index.html:5,14` | `npm run lint` clean; no debug UI in a prod build |
| F9 | **Allow zoom.** `user-scalable=no` blocks pinch-zoom (WCAG 1.4.4). The 16px input font already stops iOS from zooming on focus. | `index.html:6` | Viewport meta without `user-scalable=no` |

## Phase 1 — App shell and navigation

| # | Task | Evidence | Done when |
|---|------|----------|-----------|
| S1 | **Mount the layout once, at the route level.** Each page wraps itself in `MainLayout`/`PageWrapper`, so the whole shell remounts on every navigation and the sidebar's collapsed state resets. Use a React Router layout route with `<Outlet/>` and save the collapsed state. | `App.tsx`, every page | The sidebar stays put between pages |
| S2 | **Remove the duplicated nav code.** Mobile drawer and desktop sidebar repeat the same links and classes (~250 lines). Extract `NavItem` and a `nav config` with `aria-current="page"`, and match nested routes with `NavLink` instead of `pathname ===`. | `MainLayout.tsx` | One nav definition |
| S3 | **Mobile bottom tab bar** (Dashboard · Transactions · **🎙 Record** · Accounts · More) in place of the hamburger drawer. It's the standard pattern for a Capacitor finance app and puts the voice action in reach of the thumb. | `MainLayout.tsx:225-245` | No hamburger below `lg` |
| S4 | **Drawer accessibility (if kept):** it has no focus trap, doesn't close on Esc or on route change, and the icon buttons have no `aria-label`. Rebuild it on Radix `Dialog`/`Sheet`. | `MainLayout.tsx:48-60,234` | Keyboard and screen-reader pass |
| S5 | **Make better use of the desktop header.** The top bar only holds the theme and language toggles. Show page title/breadcrumb, a global "Add / Record" button and a user avatar menu (Profile, Settings, Theme, Language, Logout). | `MainLayout.tsx:248-253` | Header shows useful actions |
| S6 | **Theme: add a "System" option** and follow OS changes. `ThemeProvider` only reads the OS setting once, then saves the choice. Add an inline script in `index.html` to stop the light→dark flash on load. | `ThemeContext.tsx` | Light / Dark / System; no flash |
| S7 | **Lazy-load routes** (`React.lazy`) so the auth pages don't download Chart.js and the dashboard code. | `App.tsx` | Smaller first bundle |

## Phase 2 — Core flow: voice capture (biggest UX gain)

| # | Task | Evidence | Done when |
|---|------|----------|-----------|
| V1 | **One-tap recording.** Today: open modal → "Start voice input" → a settings card (Language + Microphone selects) → "Start". Start recording straight from the FAB / tab-bar mic and move language and mic choice into Profile settings, with a small "change" link. | `TransactionModal/index.tsx:326-338`, `VoiceRecorder.tsx:410-460` | Tap → recording in ≤1 tap |
| V2 | **Hold-to-talk or a large toggle mic button** with a live waveform, timer and clear states: idle → listening → processing → review. The current recorder is a blue info box with three 36px icon-only buttons (Back/Restart/Finish) that have only `title` attributes. | `VoiceRecorder.tsx:345-396` | 64px+ primary mic control, labelled states |
| V3 | **Review screen for extracted transactions:** editable cards (amount, category chip, account, date), with low-confidence fields highlighted, swipe or × to remove, and one "Save all (n)" button. Replace the 2-second inline "success" banner plus a toast for every action (add, remove and update each fire a toast). | `TransactionModal/index.tsx:146-200` | No toasts inside the modal; one confirmation on save |
| V4 | **Use a bottom sheet on mobile** instead of a centered 95vw dialog with stacked `modal-content`/`m-2` hacks; keep the dialog on desktop. | `TransactionModal/index.tsx:287` | Sheet ≤ md, dialog ≥ md |
| V5 | **Microphone permission and error states** in the UI (permission denied → how to enable; no speech found → retry tips), shown inline rather than only as destructive toasts. Translate the hard-coded English strings ("Uploading and analyzing audio…", "Language", "Microphone", "Please allow microphone access…"). | `VoiceRecorder.tsx:405,412,429,447` | All strings through `t()` |
| V6 | **Split the large components:** `RecurringTransactionModal` (809 lines), `TransactionForm` (742), `TransactionListPage` (630), `VoiceRecorder` (502). Move the modal state machine into a `useReducer`/store and the form into react-hook-form + zod (both are already dependencies). | file sizes | No component > ~250 lines |

## Phase 3 — Dashboard

| # | Task | Evidence | Done when |
|---|------|----------|-----------|
| D1 | **Add a main action to the Dashboard:** "Record expense" (voice) and "Add manually". At the moment you can only add from the Transactions page. | `DashboardPage.tsx` | CTA above the fold |
| D2 | **Skeleton loading instead of a full-page spinner.** Changing month swaps the whole page for `<LoadingState>`, so the layout jumps and the month picker disappears. Keep the previous data while fetching (`keepPreviousData`) and add skeletons per card. | `DashboardPage.tsx:69-74`, `PageWrapper.tsx` | Month change doesn't unmount the page |
| D3 | **Redesign the KPI cards.** Bugs: they render "from **from previous month**" (`period` already contains "from"), the % change appears twice (body and footer strip), and "increase/decrease" and "from previous month" are not translated. Visually: shrink the title, use a large `tabular-nums` amount, a delta chip and a sparkline. | `TransactionSummary.tsx:42`, `DashboardPage.tsx:45-63` | One delta per card, all strings translated |
| D4 | **Better information order:** Net balance / safe-to-spend hero → category breakdown with a ranked list (the doughnut alone is hard to read) → recent transactions (5) → trends. Today there are three charts and two of them (line and bar) use the same `monthlyTrends` data. | `DashboardPage.tsx:113-137` | No duplicate charts; recent activity visible |
| D5 | **Theme-aware chart colors** from CSS vars (`--chart-*`, `--income`, `--expense`) instead of `#ef4444`/`#22c55e`/`#1f2937`; add empty states for charts. | `TransactionChart.tsx:44,116-127,216-227` | Charts match the theme in both modes |
| D6 | **Simplify the title code:** the month-label expression is copied three times; compute it once with `Intl.DateTimeFormat(i18n.language)`. | `DashboardPage.tsx:117,124,133` | One helper |

## Phase 4 — Transactions, Accounts, Tags, Calendar, Profile

| # | Task | Evidence | Done when |
|---|------|----------|-----------|
| T1 | **Search bar and filter chips** in place of a filter button that opens a modal. Show active filters as removable chips. | `TransactionListPage.tsx:414-428` | Visible, removable filters |
| T2 | **Denser list rows:** each transaction is a whole `Card` with a 48px icon (very low density). Use a divided list with sticky day headers and right-aligned `tabular-nums` amounts. On mobile, swipe to edit/delete. | `TransactionListPage.tsx:73-140` | ~2× more rows per screen |
| T3 | **Infinite scroll or "Load more"** in place of Prev / `1/N` / Next on mobile. | `TransactionListPage.tsx:575-604` | — |
| T4 | **Don't show income/expense only through color.** Amounts use red/green plus a `+`/`-` sign; add icons or labels for colorblind users and check AA contrast for `text-green-600` on `bg-muted/50`. | list + summaries | Passes WCAG 1.4.1 / 1.4.3 |
| T5 | **Replace `window.confirm`** in Tags with the app's `AlertDialog`, and add Undo toasts for deletions. | `TagManagementPage.tsx:158` | No native dialogs |
| T6 | **Reuse the auth hero.** `LoginPage` uses `AuthHero`, but Register/Forgot/Reset each have their own copy of the gradient/floating-shapes hero. Make one `AuthLayout` with the hero, translate its English copy, and simplify the decoration (floating `$ € £` symbols look dated). | `pages/Auth/*.tsx`, `AuthHero.tsx` | One auth layout |
| T7 | **Same page width and padding everywhere.** Pages add `container mx-auto px-4 py-8` *inside* `main`, which already has `p-4 sm:p-6 md:p-8` (double padding); others use `max-w-4xl`/`max-w-6xl`. Put this in one `PageContainer`/`PageHeader`. | Transactions/Accounts/Profile/Tags | Same gutters on every page |
| T8 | **Responsive calendar:** a 7-column grid with `sm:gap-0` gets cramped on phones. Show a day-dot month view with a day agenda list underneath on mobile. | `CalendarPage.tsx:177-186` | Readable at 375px |
| T9 | **Group the Profile page** into sections (Account, Preferences: currency, language, voice; Security; Danger zone). | `ProfilePage.tsx` | — |

## Phase 5 — Accessibility, i18n, polish (cross-cutting)

| # | Task | Evidence |
|---|------|----------|
| A1 | Only **4 `aria-label`s** in the whole app. Add them to every icon-only button (menu, close, recorder controls, FAB). | `grep aria-label` → 4 |
| A2 | Focus ring: `Button` uses `focus-visible:ring-1`, which is hard to see. Use `ring-2 ring-offset-2` on all interactive primitives. | `ui/button.tsx:8` |
| A3 | Respect `prefers-reduced-motion` for the `float`/`pulse` animations and the recording pulse. | `tailwind.config.js:64` |
| A4 | Move all hard-coded strings to i18n (`ErrorState` "Something went wrong"/"Try Again", `LoadingState` "Loading...", `${t('loading')} dashboard analytics...`). Consider splitting `lib/i18n.ts` (1,851 lines) into per-language JSON files. | `ui/error-state.tsx`, `ui/loading-state.tsx` |
| A5 | Format currency and dates with `Intl` using the active locale, not `'en-US'`. | `DashboardPage.tsx:117` |
| A6 | Add a short first-run onboarding: default currency, a sample voice phrase ("Lunch 12 dollars and Grab 8"), and a microphone permission explanation. | — |
| A7 | Add haptics (`@capacitor/haptics` is already installed) when recording starts/stops and when saving. | `package.json` |

## Code-quality guardrails (apply throughout)

- **Primitives only:** pages compose `ui/*` and never style raw `<button>`/`<div>` with palette colors. Add an ESLint rule (`no-restricted-syntax` / `eslint-plugin-tailwindcss`) to block `(bg|text|border)-(red|green|blue|gray)-\d+` outside `components/ui`.
- **Variants via `cva`** (already used in `button.tsx`). Add `Badge`, `AmountText` (`type: income|expense|transfer`), `PageHeader`, `EmptyState`, `Skeleton` and `Sheet` primitives.
- **Visual regression:** add Storybook or Ladle for the primitives, plus Playwright screenshot tests for Dashboard, Transactions and the Voice modal in light and dark at 375px and 1280px.
- **Work in small PRs, one phase at a time.** Phase 0 changes how things render globally (F1/F3), so check every page in both themes after it.

## Suggested order

`F1–F3, F8` → `F4–F7` → `S1–S3` → `V1–V4` → `D1–D3` → the rest of Phase 4/5. Phases 0–2 give most of the "modern" feel; Phase 3 and later are polish.
