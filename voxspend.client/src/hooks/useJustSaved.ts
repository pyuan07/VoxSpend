import { useEffect, useState } from "react";
import { useQuickAddStore } from "@/stores/quickAddStore";

/** How long rows that were just saved stay highlighted. */
export const JUST_SAVED_MS = 2500;

/**
 * Ids of the transactions the add sheet saved a moment ago (empty again after JUST_SAVED_MS),
 * so lists can flash them and the user sees where the new entries landed.
 */
export function useJustSaved(): ReadonlySet<number> {
  const savedAt = useQuickAddStore((s) => s.savedAt);
  const lastSavedIds = useQuickAddStore((s) => s.lastSavedIds);
  const [ids, setIds] = useState<ReadonlySet<number>>(new Set());

  useEffect(() => {
    const age = Date.now() - savedAt;
    if (!savedAt || lastSavedIds.length === 0 || age >= JUST_SAVED_MS) {
      setIds(new Set());
      return;
    }
    setIds(new Set(lastSavedIds));
    const timer = setTimeout(() => setIds(new Set()), JUST_SAVED_MS - age);
    return () => clearTimeout(timer);
  }, [savedAt, lastSavedIds]);

  return ids;
}
