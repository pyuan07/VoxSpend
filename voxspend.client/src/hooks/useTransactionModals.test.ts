import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import "@/lib/i18n";
import { useTransactionStore } from "@/stores/transactionStore";
import type { Transaction, UpdateTransactionRequest } from "@/types";
import { useTransactionModals } from "./useTransactionModals";

const transaction = { id: 1, type: 0, description: "Lunch" } as Transaction;
const changes = { description: "Dinner" } as UpdateTransactionRequest;
const updateTransaction = vi.fn();

describe("useTransactionModals: saving an edit", () => {
  beforeEach(() => {
    updateTransaction.mockReset().mockResolvedValue(undefined);
    useTransactionStore.setState({ updateTransaction });
  });

  it("is done as soon as the save is, without waiting for the page to reload", async () => {
    const onTransactionChange = vi.fn(() => new Promise<void>(() => {})); // a reload that never ends
    const { result } = renderHook(() => useTransactionModals({ onTransactionChange }));
    act(() => result.current.editTransaction(transaction));

    await act(() => result.current.handleUpdateTransaction(1, changes));

    expect(onTransactionChange).toHaveBeenCalledTimes(1);
    expect(result.current.isEditModalOpen).toBe(false);
    expect(result.current.isSubmitting).toBe(false);
  });

  it("keeps the editor open and reports the error when the save fails", async () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    updateTransaction.mockRejectedValue(new Error("offline"));
    const { result } = renderHook(() => useTransactionModals());
    act(() => result.current.editTransaction(transaction));

    await act(() => expect(result.current.handleUpdateTransaction(1, changes)).rejects.toThrow("offline"));
    expect(result.current.isEditModalOpen).toBe(true);
  });
});
