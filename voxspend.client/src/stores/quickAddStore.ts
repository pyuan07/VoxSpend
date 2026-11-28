import { create } from "zustand";

interface QuickAddState {
  /** Whether the app-wide "add transaction" sheet is open. */
  isOpen: boolean;
  /** Bumped after every successful save, so pages showing totals can refetch. */
  savedAt: number;
  open: () => void;
  close: () => void;
  markSaved: () => void;
}

/**
 * The add-transaction sheet is owned by the layout, so any page (and the phone's bottom bar)
 * can open it without carrying its own copy of the modal.
 */
export const useQuickAddStore = create<QuickAddState>((set) => ({
  isOpen: false,
  savedAt: 0,
  open: () => set({ isOpen: true }),
  close: () => set({ isOpen: false }),
  markSaved: () => set({ savedAt: Date.now() }),
}));
