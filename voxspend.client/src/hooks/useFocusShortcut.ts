import { RefObject, useEffect } from "react";
import { isTypingTarget } from "./useQuickAddShortcut";

/**
 * Press `key` (default "/", as on GitHub and Gmail) to move focus to the given field, e.g. the
 * transaction search. Ignored while typing, with modifier keys, or while a dialog is open.
 */
export function useFocusShortcut(ref: RefObject<HTMLElement | null>, key = "/"): void {
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key !== key || event.repeat) return;
      if (event.ctrlKey || event.metaKey || event.altKey) return;
      if (isTypingTarget(event.target)) return;
      if (document.querySelector('[role="dialog"][data-state="open"]')) return;
      const target = ref.current;
      if (!target) return;
      event.preventDefault();
      target.focus();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [ref, key]);
}
