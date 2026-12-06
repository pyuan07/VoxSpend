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
