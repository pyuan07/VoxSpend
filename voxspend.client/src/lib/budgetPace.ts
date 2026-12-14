/**
 * How far through a budget month we are, so a budget can show where spending "should" be by today
 * (spending evenly). Only the current month has a pace: past months are over and future ones haven't started.
 */
export function monthPacePercent(year: number, month: number, now: Date = new Date()): number | null {
  if (now.getFullYear() !== year || now.getMonth() + 1 !== month) return null;
  const daysInMonth = new Date(year, month, 0).getDate();
  // Count today as fully under way, so day 1 isn't 0%
  return Math.round((now.getDate() / daysInMonth) * 100);
}

export type PaceVerdict = "ahead" | "onPace" | "behind";

/** Spending compared with an even pace, with a little slack so small differences don't nag. */
export function paceVerdict(spentPercent: number, pacePercent: number, slack = 5): PaceVerdict {
  if (spentPercent > pacePercent + slack) return "ahead";
  if (spentPercent < pacePercent - slack) return "behind";
  return "onPace";
}

/** What a budget's badge says: the state, except that an "ok" budget spending ahead of the month says so. */
export type BudgetBadgeKind = "ok" | "ahead" | "warning" | "exceeded";

/**
 * The badge must agree with the pace line under it, so "On track" is never shown next to
 * "Spending faster than the month". `pacePercent` is null outside the current month.
 */
export function budgetBadgeKind(
  state: "ok" | "warning" | "exceeded",
  spentPercent: number,
  pacePercent: number | null
): BudgetBadgeKind {
  if (state !== "ok" || pacePercent == null) return state;
  return paceVerdict(spentPercent, pacePercent) === "ahead" ? "ahead" : "ok";
}
