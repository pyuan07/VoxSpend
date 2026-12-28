import { getLocalDateString, parseDate } from "@/lib/dateUtils";
import type { DayRate } from "@/services/api/analyticsService";
import { Transaction, TransactionType } from "@/types";

export interface CalendarDay {
  transactions: Transaction[];
  income: number;
  expense: number;
  /** Some of the day's amounts have no rate, so its figures leave them out. */
  missingRate: boolean;
}

export interface CalendarDays {
  /** By "yyyy-MM-dd". */
  days: Map<string, CalendarDay>;
  /** Some amounts were converted at their day's rate. */
  converted: boolean;
  /** Some income or expenses have no rate, so they are listed but not added up. */
  missingRates: boolean;
}

export const calendarDayKey = (transaction: Transaction): string =>
  getLocalDateString(parseDate(transaction.transactionDate));

/** The month's transactions by day, with income and expenses in the report currency (transfers aren't counted). */
export function groupCalendarDays(
  transactions: readonly Transaction[],
  currency: string,
  dayRates: readonly DayRate[]
): CalendarDays {
  const rates = new Map(dayRates.map((r) => [`${r.date} ${r.currency}`, r.rate]));
  const days = new Map<string, CalendarDay>();
  let converted = false;
  let missingRates = false;

  for (const tx of transactions) {
    const key = calendarDayKey(tx);
    const day = days.get(key) ?? { transactions: [], income: 0, expense: 0, missingRate: false };
    days.set(key, day);
    day.transactions.push(tx);
    if (tx.type !== TransactionType.Income && tx.type !== TransactionType.Expense) continue;

    const foreign = tx.currency !== currency;
    const rate = foreign ? rates.get(`${key} ${tx.currency}`) : 1;
    if (rate === undefined) {
      missingRates = true;
      day.missingRate = true;
      continue;
    }
    converted ||= foreign;
    const amount = foreign ? Math.round(tx.amount * rate * 100) / 100 : tx.amount;
    if (tx.type === TransactionType.Income) day.income += amount;
    else day.expense += amount;
  }
  return { days, converted, missingRates };
}
