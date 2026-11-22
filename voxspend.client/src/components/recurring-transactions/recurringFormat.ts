import type { TFunction } from 'i18next';
import type { RecurrencePattern } from '../../types';
import { getLocalDateString } from '../../lib/dateUtils';

/** IANA time zone of this browser, e.g. "Asia/Kuala_Lumpur". */
export const browserTimeZone = (): string => {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
  } catch {
    return 'UTC';
  }
};

const pad = (value: number) => String(value).padStart(2, '0');

/**
 * Local midnight of the picked calendar day, as an ISO string with this browser's offset
 * (e.g. "2026-01-31T00:00:00+08:00"). The server reads the calendar day in the rule's time zone,
 * so the day the user picked is the day that is stored, whatever their UTC offset.
 */
export const toLocalMidnightIso = (day: Date): string => {
  const midnight = new Date(day.getFullYear(), day.getMonth(), day.getDate());
  const offsetMinutes = -midnight.getTimezoneOffset();
  const sign = offsetMinutes >= 0 ? '+' : '-';
  const abs = Math.abs(offsetMinutes);
  return `${getLocalDateString(midnight)}T00:00:00${sign}${pad(Math.floor(abs / 60))}:${pad(abs % 60)}`;
};

/** The calendar day of `iso` in `timeZone`, as a local Date for date pickers. */
export const dayInZone = (iso: string, timeZone: string): Date => {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date(iso));
  const get = (type: string) => Number(parts.find((part) => part.type === type)?.value);
  return new Date(get('year'), get('month') - 1, get('day'));
};

/** A schedule date shown as a calendar day in the rule's own time zone. */
export const formatScheduleDate = (iso: string, timeZone: string, language: string): string => {
  try {
    return new Intl.DateTimeFormat(language, { dateStyle: 'medium', timeZone }).format(new Date(iso));
  } catch {
    return new Date(iso).toLocaleDateString(language);
  }
};

/** "Monthly", or "Every 2 months" when the interval is larger than one. */
export const frequencyLabel = (t: TFunction, pattern: RecurrencePattern, interval: number): string =>
  interval > 1
    ? t('recurring.everyN', { count: interval, unit: t(`recurring.unit.${pattern}`) })
    : t(`recurring.pattern.${pattern}`);

/** Translated name of a system category ("Bills & Utilities" → categoryNames.billsandutilities), else the name itself. */
export const categoryDisplayName = (t: TFunction, name: string): string => {
  const key = name.toLowerCase().replace(/&/g, 'and').replace(/[^a-z0-9]/g, '');
  return t(`categoryNames.${key}`, { defaultValue: name });
};

/** Message of an API error (the axios interceptor turns ApiResponse errors into Error messages). */
export const errorMessage = (error: unknown): string =>
  error instanceof Error ? error.message : String(error);
