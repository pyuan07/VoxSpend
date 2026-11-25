import { type ClassValue, clsx } from "clsx"
import { twMerge } from "tailwind-merge"

/**
 * Combines class names and merges Tailwind CSS classes properly
 * @param inputs - Class values to be combined
 * @returns Combined and merged class string
 */
export function cn(...inputs: ClassValue[]): string {
  return twMerge(clsx(inputs))
}

/**
 * Creates a debounced function that delays invoking the provided function
 * until after the specified wait time has elapsed since the last time it was invoked
 * @param fn - The function to debounce
 * @param ms - The number of milliseconds to delay
 * @returns Debounced function
 */
export function debounce<T extends (...args: any[]) => any>(
  fn: T,
  ms = 300
): (...args: Parameters<T>) => void {
  let timeoutId: ReturnType<typeof setTimeout>
  
  return function(...args: Parameters<T>) {
    clearTimeout(timeoutId)
    timeoutId = setTimeout(() => fn(...args), ms)
  }
}

/**
 * Generates a random color in hex format
 * @returns Random hex color string
 */
export function generateRandomColor(): string {
  return `#${Math.floor(Math.random() * 16777215).toString(16).padStart(6, '0')}`
}

/**
 * Creates a unique ID with an optional prefix
 * @param prefix - Optional prefix for the ID
 * @returns Unique ID string
 */
export function generateId(prefix = 'id'): string {
  return `${prefix}-${Math.random().toString(36).substring(2, 9)}`
}

/**
 * Safely parses JSON with error handling
 * @param json - JSON string to parse
 * @param fallback - Default value to return if parsing fails
 * @returns Parsed object or fallback value
 */
export function safeJsonParse<T>(json: string, fallback: T): T {
  try {
    return JSON.parse(json) as T
  } catch {
    return fallback
  }
}

/**
 * Shape of the errors our catch blocks read: Axios errors (response.status / response.data)
 * and plain Error objects (message).
 */
export interface ApiError {
  message?: string
  code?: string
  response?: {
    status?: number
    data?: {
      message?: string
      Message?: string
      errors?: Record<string, string[]>
      [key: string]: unknown
    }
  }
}

/**
 * Narrows a caught value (typed `unknown`) to {@link ApiError} for safe property access.
 */
export function asApiError(caught: unknown): ApiError {
  if (caught && typeof caught === "object") {
    return caught as ApiError
  }
  return { message: typeof caught === "string" ? caught : String(caught) }
}
