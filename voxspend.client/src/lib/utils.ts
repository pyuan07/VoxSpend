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
export function debounce<T extends (...args: never[]) => unknown>(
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
 * Text colour that stays readable on a user-chosen background (tags, categories).
 * Picks near-black or white, whichever contrasts more with `hex` (WCAG relative luminance).
 * Falls back to white for anything that isn't a #rgb / #rrggbb colour.
 */
export function readableTextColor(hex: string | null | undefined): string {
  const match = /^#?([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(hex?.trim() ?? "")
  if (!match) return "#ffffff"
  const digits = match[1].length === 3 ? match[1].replace(/./g, (c) => c + c) : match[1]
  const [r, g, b] = [0, 2, 4].map((i) => {
    const channel = Number.parseInt(digits.slice(i, i + 2), 16) / 255
    return channel <= 0.03928 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4
  })
  const luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b
  // Contrast with white is 1.05 / (L + 0.05); with #111827 (L ≈ 0.0103) it is (L + 0.05) / 0.0603.
  return 1.05 / (luminance + 0.05) >= (luminance + 0.05) / 0.0603 ? "#ffffff" : "#111827"
}
