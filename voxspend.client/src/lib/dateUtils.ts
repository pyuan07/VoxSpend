/**
 * Date utility functions with calendar date preservation.
 * Ensures transaction dates show the same business date across all timezones.
 */
import { DateRange } from "react-day-picker";
import { format, isValid } from "date-fns";
import i18n from "./i18n";
import { formatDate } from "./dateLocale";

/**
 * Converts UTC ISO string to local Date object for display
 */
export const parseDate = (dateString: string | undefined): Date => {
  if (!dateString) return new Date();

  try {
    if (dateString.includes('T')) {
      const parsedDate = new Date(dateString);
      
      if (isNaN(parsedDate.getTime())) {
        console.warn("Invalid ISO date string:", dateString);
        return new Date();
      }
      
      // Extract UTC date components to preserve calendar date
      const year = parsedDate.getUTCFullYear();
      const month = parsedDate.getUTCMonth();
      const day = parsedDate.getUTCDate();
      
      return new Date(year, month, day, 0, 0, 0);
    }
    
    if (dateString.match(/^\d{4}-\d{2}-\d{2}$/)) {
      const [year, month, day] = dateString.split('-').map(num => parseInt(num, 10));
      return new Date(year, month - 1, day, 0, 0, 0);
    }
    
    const date = new Date(dateString);
    return isNaN(date.getTime()) ? new Date() : date;
  } catch (error) {
    console.error("Error parsing date:", error, "for date:", dateString);
    return new Date();
  }
};

/**
 * Formats date to YYYY-MM-DD string
 */
export const getLocalDateString = (date: Date | undefined): string => {
  if (!date || !isValid(date)) return "";
  return format(date, "yyyy-MM-dd");
};

/**
 * Formats date string for display
 */
export const formatDisplayDate = (dateString: string): string => {
  try {
    if (!dateString) return "Invalid Date";
    
    const date = parseDate(dateString);
    if (!isValid(date)) return "Invalid Date";
    
    return formatDate(date, { weekday: "long", year: "numeric", month: "long", day: "numeric" });
  } catch (error) {
    console.error("Date parsing error:", error, "for date:", dateString);
    return "Invalid Date";
  }
};

/**
 * Formats date range for display
 */
export const formatDateRange = (range: DateRange | undefined): string => {
  if (!range?.from) return i18n.t("ui.common.allDates");

  const fromStr = formatDate(range.from, { dateStyle: "medium" });
  if (!range.to) return fromStr;

  const toStr = formatDate(range.to, { dateStyle: "medium" });
  return `${fromStr} – ${toStr}`;
};

/**
 * Converts DateRange to filter parameters
 */
export const dateRangeToFilterParams = (range: DateRange | undefined): {
  startDate: string;
  endDate: string;
} => {
  return {
    startDate: range?.from ? getLocalDateString(range.from) : "",
    endDate: range?.to ? getLocalDateString(range.to) : "",
  };
};

/**
 * Converts calendar date to UTC ISO string for server storage
 */
export const toLocalISOString = (date: Date): string => {
  if (!isValid(date)) return '';
  
  const year = date.getFullYear();
  const month = date.getMonth(); 
  const day = date.getDate();
  
  // Use UTC noon to preserve business date across timezones
  const utcBusinessDate = new Date(Date.UTC(year, month, day, 12, 0, 0, 0));
  
  return utcBusinessDate.toISOString();
};

/**
 * Creates local midnight date
 */
export const createLocalMidnightDate = (year: number, month: number, day: number): Date => {
  return new Date(year, month, day, 0, 0, 0, 0);
};

/**
 * Gets today's date in user timezone
 */
export const getTodayInUserTimezone = (): Date => {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate(), 0, 0, 0, 0);
}; 