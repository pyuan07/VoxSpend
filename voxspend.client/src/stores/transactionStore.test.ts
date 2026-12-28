import { beforeEach, describe, expect, it, vi } from "vitest";
import { Transaction, TransactionType } from "@/types";

const getTransactions = vi.fn();
const deleteTransaction = vi.fn();
vi.mock("../services/api/transactionService", () => ({
  default: {
    getTransactions: (...args: unknown[]) => getTransactions(...args),
    deleteTransaction: (...args: unknown[]) => deleteTransaction(...args),
  },
}));

const { useTransactionStore } = await import("./transactionStore");

const tx = (id: number): Transaction =>
  ({
    id,
    description: `Item ${id}`,
    amount: id,
    currency: "USD",
    transactionDate: "2026-11-29T12:00:00",
    type: TransactionType.Expense,
    categoryId: 1,
    categoryName: "Food",
    categoryIcon: "",
    categoryColor: "#ef4444",
    categorySymbol: "",
    accountId: 1,
  }) as Transaction;

/** A fake API holding `total` rows, paged like the real one. */
const serve = (total: number) =>
  getTransactions.mockImplementation(async (filter: { pageNumber: number; pageSize: number }) => {
    const all = Array.from({ length: total }, (_, i) => tx(i + 1));
    const start = (filter.pageNumber - 1) * filter.pageSize;
    return { items: all.slice(start, start + filter.pageSize), pagination: { totalCount: total } };
  });

const state = () => useTransactionStore.getState();

describe("transaction store: load more, refresh and hide", () => {
  beforeEach(() => {
    getTransactions.mockReset();
    deleteTransaction.mockReset();
    useTransactionStore.getState().resetFilter();
    useTransactionStore.setState({ transactions: [], loadedPages: 1, isLoadingMore: false, error: null });
    getTransactions.mockReset();
  });

  it("loads the first page and the total", async () => {
    serve(45);
    await state().fetchTransactions();
    expect(state().transactions).toHaveLength(20);
    expect(state().pagination).toMatchObject({ totalCount: 45, pageNumber: 1, pageSize: 20, totalPages: 3 });
  });

  it("appends the next page with Load more, and stops at the end", async () => {
    serve(45);
    await state().fetchTransactions();
    await state().loadMoreTransactions();
    expect(state().transactions).toHaveLength(40);
    expect(state().loadedPages).toBe(2);
    await state().loadMoreTransactions();
    expect(state().transactions).toHaveLength(45);

    getTransactions.mockClear();
    await state().loadMoreTransactions();
    expect(getTransactions).not.toHaveBeenCalled();
  });

  it("does not show a row twice if it shifted to the next page", async () => {
    getTransactions.mockResolvedValueOnce({ items: [tx(1), tx(2)], pagination: { totalCount: 4 } });
    await state().fetchTransactions();
    getTransactions.mockResolvedValueOnce({ items: [tx(2), tx(3)], pagination: { totalCount: 4 } });
    await state().loadMoreTransactions();
    expect(state().transactions.map((t) => t.id)).toEqual([1, 2, 3]);
  });

  it("a refresh reloads every page already shown, in one request", async () => {
    serve(45);
    await state().fetchTransactions();
    await state().loadMoreTransactions();
    getTransactions.mockClear();

    await state().fetchTransactions();
    expect(getTransactions).toHaveBeenCalledOnce();
    expect(getTransactions.mock.calls[0][0]).toMatchObject({ pageNumber: 1, pageSize: 40 });
    expect(state().transactions).toHaveLength(40);
  });

  it("a new filter starts from the first page again", async () => {
    serve(45);
    await state().fetchTransactions();
    await state().loadMoreTransactions();
    state().setFilter({ searchTerm: "lunch" });
    expect(state().loadedPages).toBe(1);
    expect(state().filter.pageNumber).toBe(1);
  });

  it("keeps the rows and reports an error when Load more fails", async () => {
    serve(45);
    await state().fetchTransactions();
    getTransactions.mockRejectedValueOnce(new Error("Network down"));
    await state().loadMoreTransactions();
    expect(state().transactions).toHaveLength(20);
    expect(state()).toMatchObject({ isLoadingMore: false, error: "Network down" });
  });

  it("hides a row at once (pending delete with undo)", async () => {
    serve(3);
    await state().fetchTransactions();
    state().hideTransaction(2);
    expect(state().transactions.map((t) => t.id)).toEqual([1, 3]);
    expect(state().pagination.totalCount).toBe(2);
  });

  it("starts over with only the given filters for a link from another page", () => {
    state().setFilter({ searchTerm: "coffee", categoryIds: [1] });
    state().showOnly({ accountId: 7 });
    expect(state().filter).toMatchObject({ accountId: 7, searchTerm: "", categoryIds: [] });
    expect(state().loadedPages).toBe(1);
  });

  it("ignores an older answer that arrives after a newer one", async () => {
    let answerFirst: (page: unknown) => void = () => undefined;
    getTransactions.mockReturnValueOnce(new Promise((resolve) => (answerFirst = resolve)));
    const first = state().fetchTransactions();
    serve(2);
    await state().fetchTransactions();
    answerFirst({ items: [{ id: 99 }], pagination: { totalCount: 1 } });
    await first;
    expect(state().transactions.map((t) => t.id)).toEqual([1, 2]);
  });

  it("drops a further page of a list whose filter has changed", async () => {
    serve(45);
    await state().fetchTransactions();
    const more = state().loadMoreTransactions();
    state().setFilter({ searchTerm: "coffee" });
    await more;
    expect(state()).toMatchObject({ isLoadingMore: false, loadedPages: 1 });
    expect(state().transactions).toHaveLength(20);
  });

  it("deletes through the API and reloads", async () => {
    serve(3);
    deleteTransaction.mockResolvedValueOnce(undefined);
    await state().deleteTransaction(3);
    expect(deleteTransaction).toHaveBeenCalledWith(3);
    expect(getTransactions).toHaveBeenCalled();
  });
});
