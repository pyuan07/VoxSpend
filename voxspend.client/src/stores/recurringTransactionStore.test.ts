import { beforeEach, describe, expect, it, vi } from "vitest";
import type { RecurringTransaction, RecurringTransactionExecution } from "@/types";

const service = {
  getRecurringTransactions: vi.fn(),
  getPendingApprovals: vi.fn(),
  createRecurringTransaction: vi.fn(),
  updateRecurringTransaction: vi.fn(),
  deleteRecurringTransaction: vi.fn(),
  pauseRecurringTransaction: vi.fn(),
  resumeRecurringTransaction: vi.fn(),
  approveExecution: vi.fn(),
  rejectExecution: vi.fn(),
};
vi.mock("../services/api/recurringTransactionService", () => ({ default: service }));

const { useRecurringTransactionStore } = await import("./recurringTransactionStore");
const state = () => useRecurringTransactionStore.getState();

const rule = (id: number, extra: Partial<RecurringTransaction> = {}) => ({ id, name: `Rule ${id}`, ...extra }) as RecurringTransaction;
const execution = (id: number, recurringTransactionId: number) =>
  ({ id, recurringTransactionId }) as RecurringTransactionExecution;

describe("recurring transaction store", () => {
  beforeEach(() => {
    Object.values(service).forEach((fn) => fn.mockReset());
    useRecurringTransactionStore.setState({ rules: [], pending: [], isLoading: true, loadError: null });
  });

  it("starts loading and loads rules and pending approvals together", async () => {
    expect(state().isLoading).toBe(true);
    service.getRecurringTransactions.mockResolvedValue({ items: [rule(1)] });
    service.getPendingApprovals.mockResolvedValue({ items: [execution(5, 1)] });
    await state().load();
    expect(state()).toMatchObject({ rules: [rule(1)], pending: [execution(5, 1)], isLoading: false, loadError: null });
  });

  it("treats missing pages as empty lists", async () => {
    service.getRecurringTransactions.mockResolvedValue({});
    service.getPendingApprovals.mockResolvedValue({});
    await state().load();
    expect(state().rules).toEqual([]);
    expect(state().pending).toEqual([]);
  });

  it("keeps the server message when loading fails", async () => {
    service.getRecurringTransactions.mockRejectedValue(new Error("Feature disabled"));
    service.getPendingApprovals.mockResolvedValue({ items: [] });
    await state().load();
    expect(state()).toMatchObject({ isLoading: false, loadError: "Feature disabled" });

    service.getRecurringTransactions.mockRejectedValue("offline");
    await state().load();
    expect(state().loadError).toBe("offline");
  });

  it("refreshes silently without showing the loading state", async () => {
    useRecurringTransactionStore.setState({ isLoading: false, loadError: "old" });
    let finish!: (value: unknown) => void;
    service.getRecurringTransactions.mockReturnValue(new Promise((resolve) => (finish = resolve)));
    service.getPendingApprovals.mockResolvedValue({ items: [] });
    const pending = state().load({ silent: true });
    expect(state()).toMatchObject({ isLoading: false, loadError: "old" });
    finish({ items: [rule(2)] });
    await pending;
    expect(state()).toMatchObject({ rules: [rule(2)], loadError: null });
  });

  it("adds a created rule at the top and replaces updated, paused and resumed ones", async () => {
    useRecurringTransactionStore.setState({ rules: [rule(1), rule(2)] });
    service.createRecurringTransaction.mockResolvedValue(rule(3));
    await state().create({} as never);
    expect(state().rules.map((r) => r.id)).toEqual([3, 1, 2]);

    service.updateRecurringTransaction.mockResolvedValue(rule(1, { name: "Rent" }));
    await state().update(1, {} as never);
    expect(state().rules.find((r) => r.id === 1)?.name).toBe("Rent");

    service.pauseRecurringTransaction.mockResolvedValue(rule(2, { name: "Paused" }));
    await state().pause(2);
    expect(state().rules.find((r) => r.id === 2)?.name).toBe("Paused");

    service.resumeRecurringTransaction.mockResolvedValue(rule(2, { name: "Resumed" }));
    await state().resume(2);
    expect(state().rules.find((r) => r.id === 2)?.name).toBe("Resumed");
    expect(state().rules).toHaveLength(3);
  });

  it("removes a rule along with its pending approvals", async () => {
    useRecurringTransactionStore.setState({ rules: [rule(1), rule(2)], pending: [execution(10, 1), execution(11, 2)] });
    service.deleteRecurringTransaction.mockResolvedValue(undefined);
    await state().remove(1);
    expect(state().rules.map((r) => r.id)).toEqual([2]);
    expect(state().pending.map((e) => e.id)).toEqual([11]);
  });

  it("lets action errors reach the caller and leaves the lists alone", async () => {
    useRecurringTransactionStore.setState({ rules: [rule(1)] });
    service.deleteRecurringTransaction.mockRejectedValue(new Error("nope"));
    await expect(state().remove(1)).rejects.toThrow("nope");
    expect(state().rules).toHaveLength(1);
  });

  it("reloads both lists after approving or rejecting", async () => {
    service.getRecurringTransactions.mockResolvedValue({ items: [rule(1)] });
    service.getPendingApprovals.mockResolvedValue({ items: [] });
    service.approveExecution.mockResolvedValue({});
    service.rejectExecution.mockResolvedValue({});

    await state().approve(5);
    expect(service.approveExecution).toHaveBeenCalledWith(5, {});
    await state().reject(6, { reason: "duplicate" } as never);
    expect(service.rejectExecution).toHaveBeenCalledWith(6, { reason: "duplicate" });
    expect(service.getRecurringTransactions).toHaveBeenCalledTimes(2);
  });
});
