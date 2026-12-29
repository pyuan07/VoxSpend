/**
 * Date utility functions with calendar date preservation.
 * Ensures transaction dates show the same business date across all timezones.
 */
import { DateRange } from "react-day-picker";
import { format, isValid } from "date-fns";
import { formatDate } from "./dateLocale";

/**
 * Converts UTC ISO string to local Date object for display
 */
export const parseDate = (dateString: string | undefined): Date => {
  if (!dateString) return new Date();

  try {
    if (dateString.includes('T')) {
      const parsedDate = new Date(dateString);
      
      if (Number.isNaN(parsedDate.getTime())) {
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
      const [year, month, day] = dateString.split('-').map(num => Number.parseInt(num, 10));
      return new Date(year, month - 1, day, 0, 0, 0);
    }
    
    const date = new Date(dateString);
    return Number.isNaN(date.getTime()) ? new Date() : date;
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

/** First and last day (YYYY-MM-DD) of a month; `month` is 1-12. */
export const monthRange = (year: number, month: number) => ({
  startDate: getLocalDateString(new Date(year, month - 1, 1)),
  endDate: getLocalDateString(new Date(year, month, 0)),
});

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
 * Gets today's date in user timezone
 */
export const getTodayInUserTimezone = (): Date => {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate(), 0, 0, 0, 0);
};
