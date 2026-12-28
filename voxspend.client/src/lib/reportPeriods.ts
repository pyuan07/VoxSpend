import { differenceInCalendarDays, endOfMonth, format, parseISO, startOfMonth, subDays, subMonths } from "date-fns";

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

/**
 * The period to compare with: as many months earlier for the presets (a running month against the same
 * days of the one before), or the same number of days right before a custom range.
 */
export const getPreviousRange = (period: ReportPeriod, range: DateRangeStrings): DateRangeStrings => {
  const start = parseISO(range.startDate);
  const end = parseISO(range.endDate);
  if (period === "custom") {
    const days = differenceInCalendarDays(end, start) + 1;
    return { startDate: toDateString(subDays(start, days)), endDate: toDateString(subDays(end, days)) };
  }
  if (period === "lastMonth") {
    const previous = subMonths(start, 1);
    return { startDate: toDateString(previous), endDate: toDateString(endOfMonth(previous)) };
  }
  const months = { thisMonth: 1, last3Months: 3, last6Months: 6, last12Months: 12 }[period];
  const previousEnd = subMonths(end, months);
  // A finished month against the whole earlier one, also when that is longer (30 April against 31 March)
  const finished = toDateString(end) === toDateString(endOfMonth(end));
  return {
    startDate: toDateString(subMonths(start, months)),
    endDate: toDateString(finished ? endOfMonth(previousEnd) : previousEnd),
  };
};
