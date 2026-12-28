import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { isDeletePending, scheduleDelete, cancelAllDeletes } from "@/lib/undoableDelete";
import { clearSessionState } from "./resetSessionStores";
import { useAccountStore } from "./accountStore";
import { useCategoryStore } from "./categoryStore";
import { useQuickAddStore } from "./quickAddStore";
import { useRecurringTransactionStore } from "./recurringTransactionStore";
import { useTagStore } from "./tagStore";
import { useTransactionStore } from "./transactionStore";
import { useUserStore } from "./userStore";
import { useVoiceStore } from "./voiceStore";
import { useOAuthStore } from "./useOAuthStore";

describe("clearSessionState", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    window.localStorage.clear();
    window.sessionStorage.clear();
  });

  afterEach(() => {
    cancelAllDeletes();
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  it("resets all user-scoped stores, cancels pending deletes, and removes storage keys", () => {
    const userReset = vi.spyOn(useUserStore.getState(), "resetState");
    const voiceReset = vi.spyOn(useVoiceStore.getState(), "resetState");
    const pendingCommit = vi.fn();

    scheduleDelete("tx-99", pendingCommit, 5000);
    expect(isDeletePending("tx-99")).toBe(true);

    useAccountStore.setState({ accounts: [{ id: 1 } as never], defaultAccount: { id: 1 } as never, error: "err", isLoading: true });
    useCategoryStore.setState({ categories: [{ id: 1 } as never], filteredCategories: [{ id: 1 } as never], isInitialized: true, error: "err", isLoading: true });
    useTransactionStore.getState().showOnly({ accountId: 5, tagId: 3 });
    useTransactionStore.setState({ transactions: [{ id: 1 } as never], selectedTransaction: { id: 1 } as never, loadedPages: 3, isLoadingMore: true, error: "err" });
    useTagStore.setState({ tags: [{ id: 1 } as never], suggestions: [{ id: 1 } as never], error: "err", isLoading: true });
    useRecurringTransactionStore.setState({ rules: [{ id: 1 } as never], pending: [{ id: 2 } as never], isLoading: false, loadError: "err" });
    useQuickAddStore.setState({ isOpen: true, savedAt: 12345, defaultDate: "2026-01-01", lastSavedIds: [1, 2] });
    useOAuthStore.setState({ isLoading: true });

    window.localStorage.setItem("voxspend.payWithAccount", "7");
    window.sessionStorage.setItem("voxspend.travelHintDismissed", "true");
    window.sessionStorage.setItem("voxspend.oauth.state", "state-123");
    window.sessionStorage.setItem("voxspend.currencyReviewDismissed", "1");

    clearSessionState();

    expect(userReset).toHaveBeenCalledOnce();
    expect(voiceReset).toHaveBeenCalledOnce();
    expect(isDeletePending("tx-99")).toBe(false);
    vi.advanceTimersByTime(6000);
    expect(pendingCommit).not.toHaveBeenCalled();

    expect(useAccountStore.getState()).toMatchObject({ accounts: [], defaultAccount: null, isLoading: false, error: null });
    expect(useCategoryStore.getState()).toMatchObject({ categories: [], filteredCategories: [], isLoading: false, error: null, isInitialized: false });
    expect(useTransactionStore.getState()).toMatchObject({ transactions: [], selectedTransaction: null, isLoading: false, error: null, loadedPages: 1, isLoadingMore: false });
    expect(useTransactionStore.getState().filter.accountId).toBeUndefined();
    expect(useTransactionStore.getState().filter.tagId).toBeUndefined();
    expect(useTagStore.getState()).toMatchObject({ tags: [], suggestions: [], isLoading: false, error: null });
    expect(useRecurringTransactionStore.getState()).toMatchObject({ rules: [], pending: [], isLoading: true, loadError: null });
    expect(useQuickAddStore.getState()).toMatchObject({ isOpen: false, savedAt: 0, defaultDate: undefined, lastSavedIds: [] });
    expect(useOAuthStore.getState()).toMatchObject({ isLoading: false });

    expect(window.localStorage.getItem("voxspend.payWithAccount")).toBeNull();
    expect(window.sessionStorage.getItem("voxspend.travelHintDismissed")).toBeNull();
    expect(window.sessionStorage.getItem("voxspend.oauth.state")).toBeNull();
    expect(window.sessionStorage.getItem("voxspend.currencyReviewDismissed")).toBeNull();
  });

  it("ignores storage removal errors in restricted browser environments", () => {
    vi.spyOn(Storage.prototype, "removeItem").mockImplementation(() => {
      throw new Error("SecurityError");
    });

    expect(() => clearSessionState()).not.toThrow();
  });
});
