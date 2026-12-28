import { cancelAllDeletes } from "@/lib/undoableDelete";
import { useAccountStore } from "./accountStore";
import { useCategoryStore } from "./categoryStore";
import { useQuickAddStore } from "./quickAddStore";
import { useRecurringTransactionStore } from "./recurringTransactionStore";
import { useTagStore } from "./tagStore";
import { useTransactionStore } from "./transactionStore";
import { useUserStore } from "./userStore";
import { useVoiceStore } from "./voiceStore";

const USER_LOCAL_STORAGE_KEYS = ["voxspend.payWithAccount"];
const USER_SESSION_STORAGE_KEYS = [
  "voxspend.travelHintDismissed",
  "voxspend.oauth.state",
  "voxspend.currencyReviewDismissed",
];

const sessionResetHooks = new Set<() => void>();

/** Registers an external store reset callback without introducing circular module imports. */
export function registerSessionReset(hook: () => void): void {
  sessionResetHooks.add(hook);
}

function safeRemove(storage: Storage | undefined, keys: string[]): void {
  if (!storage) return;
  for (const key of keys) {
    try {
      storage.removeItem(key);
    } catch {
      // Ignore storage access errors in restricted privacy modes
    }
  }
}

/**
 * Resets all user-scoped Zustand stores, pending delete timers, active voice recorders,
 * and client storage keys when switching accounts or signing out.
 */
export function clearSessionState(): void {
  cancelAllDeletes();
  useUserStore.getState().resetState();
  useVoiceStore.getState().resetState();

  useAccountStore.setState({
    accounts: [],
    defaultAccount: null,
    isLoading: false,
    error: null,
  });

  useCategoryStore.setState({
    categories: [],
    filteredCategories: [],
    isLoading: false,
    error: null,
    isInitialized: false,
  });

  // The last user's account, tag or search must not filter the next user's list
  useTransactionStore.getState().resetFilter();
  useTransactionStore.setState({
    transactions: [],
    selectedTransaction: null,
    isLoading: false,
    error: null,
    summary: null,
    loadedPages: 1,
    isLoadingMore: false,
    pagination: {
      totalCount: 0,
      pageNumber: 1,
      pageSize: 20,
      totalPages: 0,
    },
  });

  useTagStore.setState({
    tags: [],
    suggestions: [],
    isLoading: false,
    error: null,
  });

  useRecurringTransactionStore.setState({
    rules: [],
    pending: [],
    isLoading: true,
    loadError: null,
  });

  useQuickAddStore.setState({
    isOpen: false,
    savedAt: 0,
    defaultDate: undefined,
    lastSavedIds: [],
  });

  for (const reset of sessionResetHooks) {
    reset();
  }

  if (typeof window !== "undefined") {
    safeRemove(window.localStorage, USER_LOCAL_STORAGE_KEYS);
    safeRemove(window.sessionStorage, USER_SESSION_STORAGE_KEYS);
  }
}
