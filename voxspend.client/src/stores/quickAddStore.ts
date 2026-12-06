import { create } from "zustand";

interface QuickAddState {
  /** Whether the app-wide "add transaction" sheet is open. */
  isOpen: boolean;
  /** Bumped after every successful save, so pages showing totals can refetch. */
  savedAt: number;
  /** Day ("YYYY-MM-DD") new drafts default to, e.g. the day picked on the calendar; undefined = today. */
  defaultDate?: string;
  /** Ids saved by the last save, so lists can briefly highlight them. */
  lastSavedIds: number[];
  open: () => void;
  /** Open with new drafts dated `date` ("YYYY-MM-DD"), e.g. the day picked on the calendar. */
  openForDate: (date: string) => void;
  close: () => void;
  markSaved: (ids?: number[]) => void;
}

/**
 * The add-transaction sheet is owned by the layout, so any page (and the phone's bottom bar)
 * can open it without carrying its own copy of the modal.
 */
export const useQuickAddStore = create<QuickAddState>((set) => ({
  isOpen: false,
  savedAt: 0,
  lastSavedIds: [],
  open: () => set({ isOpen: true, defaultDate: undefined }),
  openForDate: (date) => set({ isOpen: true, defaultDate: /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : undefined }),
  close: () => set({ isOpen: false }),
  markSaved: (ids = []) => set({ savedAt: Date.now(), lastSavedIds: ids }),
}));
