/** Height of the phone's top bar (h-14), not counting the safe-area inset above it. */
export const MOBILE_HEADER_HEIGHT = "3.5rem";

/** Scroll moves smaller than this (px) don't change the bar. */
export const SCROLL_THRESHOLD = 8;

interface HideOnScrollOptions {
  /** Ignore smaller moves, so jitter and momentum don't make the bar flicker. */
  threshold?: number;
  /** Always shown this close to the top of the page. */
  revealWithin?: number;
}

/**
 * Whether the phone's top bar should be hidden after the page scrolled from `previousY` to `y`:
 * hidden while scrolling down, shown again on any clear scroll up or near the top.
 */
export function headerHiddenAfterScroll(
  previousY: number,
  y: number,
  wasHidden: boolean,
  { threshold = SCROLL_THRESHOLD, revealWithin = 56 }: HideOnScrollOptions = {}
): boolean {
  if (y <= revealWithin) return false;
  const delta = y - previousY;
  if (delta > threshold) return true;
  if (delta < -threshold) return false;
  return wasHidden;
}
