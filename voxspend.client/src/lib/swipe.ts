/** Width of the actions revealed by swiping a list row left (two 72px buttons). */
export const SWIPE_ACTIONS_WIDTH = 144;
/** Movement before a touch counts as a swipe rather than a tap or a scroll. */
export const SWIPE_SLOP = 8;

/** Where the row sits while dragging: from fully closed (0) to fully open (-width), a little rubber-band past it. */
export function dragOffset(start: number, dx: number, width = SWIPE_ACTIONS_WIDTH): number {
  const raw = start + dx;
  if (raw > 0) return 0;
  if (raw < -width) return -width + (raw + width) / 4;
  return raw;
}

/** Open (true) or closed when the finger lifts: past half-way opens, a quick flick decides on its own. */
export function shouldOpen(offset: number, velocity: number, width = SWIPE_ACTIONS_WIDTH): boolean {
  if (velocity < -0.5) return true;
  if (velocity > 0.5) return false;
  return offset < -width / 2;
}

/** Whether a move is a horizontal swipe (rather than a vertical scroll) once it passes the slop. */
export function isHorizontalSwipe(dx: number, dy: number): boolean | null {
  if (Math.abs(dx) < SWIPE_SLOP && Math.abs(dy) < SWIPE_SLOP) return null; // not decided yet
  return Math.abs(dx) > Math.abs(dy);
}
