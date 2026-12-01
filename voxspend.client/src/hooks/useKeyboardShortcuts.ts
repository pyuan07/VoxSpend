import { useEffect, useRef } from "react";
import { isTypingTarget } from "./useQuickAddShortcut";

/** "g" then one of these keys (within GO_TO_WINDOW_MS) opens the page, as in Gmail and GitHub. */
export const GO_TO_KEYS: Record<string, string> = {
  d: "/dashboard",
  t: "/transactions",
  c: "/calendar",
  b: "/budgets",
  r: "/reports",
  a: "/accounts",
  k: "/assistant",
  p: "/profile",
};

export const GO_TO_WINDOW_MS = 1200;

export type ShortcutAction = { kind: "goto"; path: string } | { kind: "help" } | null;

/**
 * What a key press means, given the previous plain key press (if any) and when it happened.
 * Pure, so the sequence logic can be tested without a DOM.
 */
export function resolveShortcut(
  key: string,
  previous: { key: string; at: number } | null,
  now: number
): ShortcutAction {
  if (key === "?") return { kind: "help" };
  const lower = key.toLowerCase();
  if (previous && previous.key === "g" && now - previous.at <= GO_TO_WINDOW_MS && GO_TO_KEYS[lower]) {
    return { kind: "goto", path: GO_TO_KEYS[lower] };
  }
  return null;
}

/**
 * App-wide keyboard shortcuts for desktop users: "?" shows the list, "g" + a letter goes to a page.
 * Ignored while typing, with Ctrl/Cmd/Alt, or while a dialog is open.
 */
export function useKeyboardShortcuts(handlers: { navigate: (path: string) => void; showHelp: () => void }): void {
  const latest = useRef(handlers);
  latest.current = handlers;

  useEffect(() => {
    let previous: { key: string; at: number } | null = null;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.repeat || event.ctrlKey || event.metaKey || event.altKey) return;
      if (isTypingTarget(event.target)) return;
      if (document.querySelector('[role="dialog"][data-state="open"]')) return;
      const now = Date.now();
      const action = resolveShortcut(event.key, previous, now);
      previous = { key: event.key.toLowerCase(), at: now };
      if (!action) return;
      event.preventDefault();
      previous = null;
      if (action.kind === "help") latest.current.showHelp();
      else latest.current.navigate(action.path);
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);
}
