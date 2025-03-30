/**
 * Date utility functions for the application
 */
import { DateRange } from "react-day-picker";
import { format, isValid, parseISO } from "date-fns";

/**
 * Converts a string date to Date object safely while preserving the correct date
 * in the client's timezone
 * @param dateString - The date string to parse
 * @returns A valid Date object or current date if invalid
 */
export const parseDate = (dateString: string | undefined): Date => {
  if (!dateString) return new Date();

  try {
    // For ISO strings with timezone info (like 2025-03-24T00:00:00+08:00)
    if (dateString.includes('T') && (dateString.includes('+') || dateString.includes('Z'))) {
      // Extract the date portion only (YYYY-MM-DD) from the ISO string
      const datePart = dateString.split('T')[0];
      const [year, month, day] = datePart.split('-').map(num => parseInt(num, 10));
      
      // Create a new date in the local timezone with the same calendar date
      // This ensures we use the date as it appears in the string, not after timezone conversion
      return new Date(year, month - 1, day, 0, 0, 0);
    }
    
    // For simple date strings like "2025-03-24" (without time/timezone)
    const date = new Date(dateString);
    return isNaN(date.getTime()) ? new Date() : date;
  } catch (error) {
    console.error("Error parsing date:", error, "for date:", dateString);
    return new Date();
  }
};

/**
 * Formats a date to YYYY-MM-DD string
 * @param date - The date to format
 * @returns A date string in YYYY-MM-DD format
 */
export const getLocalDateString = (date: Date | undefined): string => {
  if (!date || !isValid(date)) return "";
  
  return format(date, "yyyy-MM-dd");
};

/**
 * Formats a date string to localized display format
 * @param dateString - The date string to format
 * @returns A formatted date string for display
 */
export const formatDisplayDate = (dateString: string): string => {
  try {
    if (!dateString) return "Invalid Date";
    
    // If it's an ISO string with timezone info
    if (dateString.includes('T') && (dateString.includes('+') || dateString.includes('Z'))) {
      // Extract just the date part (YYYY-MM-DD)
      const datePart = dateString.split('T')[0];
      const [year, month, day] = datePart.split('-').map(num => parseInt(num, 10));
      
      // Create a date object using the calendar date from the string
      const date = new Date(year, month - 1, day);
      
      if (isNaN(date.getTime())) return "Invalid Date";
      
      return date.toLocaleDateString("en-US", {
        weekday: "long",
        year: "numeric",
        month: "long",
        day: "numeric",
      });
    }
    
    // For simple date strings
    const date = new Date(dateString);
    if (isNaN(date.getTime())) return "Invalid Date";

    return date.toLocaleDateString("en-US", {
      weekday: "long",
      year: "numeric",
      month: "long",
      day: "numeric",
    });
  } catch (error) {
    console.error("Date parsing error:", error, "for date:", dateString);
    return "Invalid Date";
  }
};

/**
 * Formats a date range for display
 * @param range - The DateRange to format
 * @returns A formatted date range string
 */
export const formatDateRange = (range: DateRange | undefined): string => {
  if (!range?.from) return "All dates";
  
  const fromStr = format(range.from, "MMM d, yyyy");
  
  if (!range.to) return `From ${fromStr}`;
  
  const toStr = format(range.to, "MMM d, yyyy");
  return `${fromStr} - ${toStr}`;
};

/**
 * Converts a DateRange to filter string parameters
 * @param range - The DateRange to convert
 * @returns An object with startDate and endDate strings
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
 * Safely converts a Date object to an ISO string in the local timezone
 * @param date - The date to convert
 * @returns An ISO string representing the date in local timezone
 */
export const toLocalISOString = (date: Date): string => {
  if (!isValid(date)) return '';
  
  // Create an ISO string that preserves the local date
  const offset = date.getTimezoneOffset();
  const localDate = new Date(date.getTime() - offset * 60 * 1000);
  const isoString = localDate.toISOString();
  
  // Add the timezone offset
  const tzOffset = -offset;
  const hours = Math.floor(Math.abs(tzOffset) / 60).toString().padStart(2, '0');
  const minutes = (Math.abs(tzOffset) % 60).toString().padStart(2, '0');
  const tzString = `${tzOffset >= 0 ? '+' : '-'}${hours}:${minutes}`;
  
  return isoString.replace('Z', tzString);
};

/**
 * Creates a Date object set to midnight in the local timezone
 * @param year - The year
 * @param month - The month (0-11)
 * @param day - The day of the month
 * @returns A Date object set to midnight in local timezone
 */
export const createLocalMidnightDate = (year: number, month: number, day: number): Date => {
  return new Date(year, month, day, 0, 0, 0, 0);
}; 