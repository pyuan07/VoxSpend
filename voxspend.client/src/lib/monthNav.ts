import { intlLocaleFor } from "./dateLocale";

/** A calendar month; `month` is 1–12. */
export interface YearMonth {
  year: number;
  month: number;
}

/** The month `delta` months away, rolling over the year (Dec + 1 → Jan of the next year). */
export function stepMonth({ year, month }: YearMonth, delta: number): YearMonth {
  const index = year * 12 + (month - 1) + delta;
  return { year: Math.floor(index / 12), month: (index % 12 + 12) % 12 + 1 };
}

export const isSameMonth = (a: YearMonth, b: YearMonth): boolean => a.year === b.year && a.month === b.month;

export const currentYearMonth = (now: Date = new Date()): YearMonth => ({
  year: now.getFullYear(),
  month: now.getMonth() + 1,
});

/** "Dec 2026" / "2026年12月", in the app's language. */
export function formatYearMonth({ year, month }: YearMonth, language: string, monthStyle: "short" | "long" = "short"): string {
  return new Intl.DateTimeFormat(intlLocaleFor(language), { year: "numeric", month: monthStyle }).format(
    new Date(year, month - 1, 1)
  );
}

/** The twelve short month names ("Jan" … "Dec" / "1月" … "12月"), for a month grid. */
export function shortMonthNames(language: string): string[] {
  const format = new Intl.DateTimeFormat(intlLocaleFor(language), { month: "short" });
  return Array.from({ length: 12 }, (_, i) => format.format(new Date(2000, i, 1)));
}
