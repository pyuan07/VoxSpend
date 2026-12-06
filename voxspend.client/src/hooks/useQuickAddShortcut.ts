import { useEffect } from "react";
import { useQuickAddStore } from "@/stores/quickAddStore";

/** Key that opens the add-transaction sheet from anywhere in the app ("N" for new). */
export const QUICK_ADD_KEY = "n";

export const isTypingTarget = (target: EventTarget | null): boolean => {
  if (!(target instanceof HTMLElement)) return false;
  return target.isContentEditable || ["INPUT", "TEXTAREA", "SELECT"].includes(target.tagName);
};

/**
 * Press N to record a transaction. Ignored while typing, with modifier keys (so browser shortcuts
 * keep working), or while any dialog is open.
 */
export function useQuickAddShortcut(): void {
  const open = useQuickAddStore((state) => state.open);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key.toLowerCase() !== QUICK_ADD_KEY || event.repeat) return;
      if (event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return;
      if (isTypingTarget(event.target)) return;
      if (document.querySelector('[role="dialog"][data-state="open"]')) return;
      event.preventDefault();
      open();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open]);
}
