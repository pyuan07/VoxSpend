import { endOfMonth, format, startOfMonth, subMonths } from "date-fns";

export const REPORT_PERIODS = [
  "thisMonth",
  "lastMonth",
  "last3Months",
  "last6Months",
  "last12Months",
  "custom",
] as const;

export type ReportPeriod = (typeof REPORT_PERIODS)[number];

export interface DateRangeStrings {
  /** yyyy-MM-dd, inclusive */
  startDate: string;
  /** yyyy-MM-dd, inclusive */
  endDate: string;
}

const toDateString = (date: Date) => format(date, "yyyy-MM-dd");

/**
 * Local-calendar date range for a preset period. "Last N months" means the current month
 * plus the N-1 months before it, up to today.
 */
export const getPresetRange = (
  period: Exclude<ReportPeriod, "custom">,
  today: Date = new Date()
): DateRangeStrings => {
  if (period === "lastMonth") {
    const previous = subMonths(today, 1);
    return { startDate: toDateString(startOfMonth(previous)), endDate: toDateString(endOfMonth(previous)) };
  }

  const monthsBack = { thisMonth: 0, last3Months: 2, last6Months: 5, last12Months: 11 }[period];
  return {
    startDate: toDateString(startOfMonth(subMonths(today, monthsBack))),
    endDate: toDateString(today),
  };
};
