import { create } from 'zustand';
import {
  RecurringTransaction,
  RecurringTransactionExecution,
  CreateRecurringTransactionRequest,
  UpdateRecurringTransactionRequest,
  RejectExecutionRequest,
  ApproveExecutionRequest,
} from '../types';
import recurringTransactionService from '../services/api/recurringTransactionService';

interface RecurringTransactionState {
  rules: RecurringTransaction[];
  pending: RecurringTransactionExecution[];
  /** True until the first load finishes (and while reloading after an error). */
  isLoading: boolean;
  /** Server message of the last failed load; actions throw instead so the caller can show a toast. */
  loadError: string | null;

  /** `silent` refreshes without showing the loading state. */
  load: (_options?: { silent?: boolean }) => Promise<void>;
  create: (_data: CreateRecurringTransactionRequest) => Promise<void>;
  update: (_id: number, _data: UpdateRecurringTransactionRequest) => Promise<void>;
  remove: (_id: number) => Promise<void>;
  pause: (_id: number) => Promise<void>;
  resume: (_id: number) => Promise<void>;
  approve: (_executionId: number, _data?: ApproveExecutionRequest) => Promise<void>;
  reject: (_executionId: number, _data: RejectExecutionRequest) => Promise<void>;
}

const messageOf = (error: unknown): string =>
  error instanceof Error && error.message ? error.message : String(error);

const replaceRule = (rules: RecurringTransaction[], updated: RecurringTransaction) =>
  rules.map((rule) => (rule.id === updated.id ? updated : rule));

export const useRecurringTransactionStore = create<RecurringTransactionState>()((set, get) => ({
  rules: [],
  pending: [],
  isLoading: true,
  loadError: null,

  load: async ({ silent = false } = {}) => {
    if (!silent) set({ isLoading: true, loadError: null });
    try {
      const [rules, pending] = await Promise.all([
        recurringTransactionService.getRecurringTransactions(),
        recurringTransactionService.getPendingApprovals(),
      ]);
      set({ rules: rules.items ?? [], pending: pending.items ?? [], isLoading: false, loadError: null });
    } catch (error) {
      set({ loadError: messageOf(error), isLoading: false });
    }
  },

  create: async (data) => {
    const created = await recurringTransactionService.createRecurringTransaction(data);
    set({ rules: [created, ...get().rules] });
  },

  update: async (id, data) => {
    const updated = await recurringTransactionService.updateRecurringTransaction(id, data);
    set({ rules: replaceRule(get().rules, updated) });
  },

  remove: async (id) => {
    await recurringTransactionService.deleteRecurringTransaction(id);
    set({
      rules: get().rules.filter((rule) => rule.id !== id),
      pending: get().pending.filter((execution) => execution.recurringTransactionId !== id),
    });
  },

  pause: async (id) => {
    const updated = await recurringTransactionService.pauseRecurringTransaction(id);
    set({ rules: replaceRule(get().rules, updated) });
  },

  resume: async (id) => {
    const updated = await recurringTransactionService.resumeRecurringTransaction(id);
    set({ rules: replaceRule(get().rules, updated) });
  },

  approve: async (executionId, data = {}) => {
    await recurringTransactionService.approveExecution(executionId, data);
    // The rule's counters changed too, so reload both lists.
    await get().load({ silent: true });
  },

  reject: async (executionId, data) => {
    await recurringTransactionService.rejectExecution(executionId, data);
    await get().load({ silent: true });
  },
}));
