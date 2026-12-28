import { useCallback, useRef, useState } from "react";

export interface AccountPreferences {
  defaultCurrency: string;
  /** "auto" = server default */
  voiceLanguage: string;
}

/**
 * Preferences that save as soon as one is changed. The new choice shows at once; saves run one after
 * another, each with every choice made so far, so two quick changes can't overwrite each other.
 * If a save fails, the fields go back to what is stored.
 */
export function useAutoSavedPreferences(
  stored: AccountPreferences,
  save: (preferences: AccountPreferences) => Promise<void>,
  { onSaved, onError }: { onSaved: () => void; onError: (error: unknown) => void }
) {
  const [pending, setPending] = useState<Partial<AccountPreferences>>({});
  const latest = useRef<Partial<AccountPreferences>>({});
  const queue = useRef<Promise<void>>(Promise.resolve());

  const change = useCallback(
    (update: Partial<AccountPreferences>): Promise<void> => {
      latest.current = { ...latest.current, ...update };
      const choices = latest.current;
      setPending(choices);

      queue.current = queue.current.then(async () => {
        // A newer change (which includes this one) is already waiting, or an earlier save failed
        if (latest.current !== choices) return;
        try {
          await save({ ...stored, ...choices });
          onSaved();
        } catch (error) {
          latest.current = {};
          onError(error);
        } finally {
          // `stored` now holds the saved values; keep the choices only if there are newer ones to save
          if (latest.current === choices) latest.current = {};
          setPending(latest.current);
        }
      });
      return queue.current;
    },
    [stored, save, onSaved, onError]
  );

  return { values: { ...stored, ...pending }, change };
}
