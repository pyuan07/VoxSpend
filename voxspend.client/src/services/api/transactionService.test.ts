import { beforeEach, describe, expect, it, vi } from "vitest";
import { TransactionType } from "@/types";

const get = vi.fn();
const post = vi.fn();
const put = vi.fn();
const del = vi.fn();
vi.mock("./apiClient", () => ({
  default: {
    get: (...args: unknown[]) => get(...args),
    post: (...args: unknown[]) => post(...args),
    put: (...args: unknown[]) => put(...args),
    delete: (...args: unknown[]) => del(...args),
  },
}));

const { default: transactionService } = await import("./transactionService");

const sentParams = () => (get.mock.calls[0][1] as { params: URLSearchParams }).params.toString();

describe("transactionService", () => {
  beforeEach(() => {
    [get, post, put, del].forEach((fn) => fn.mockReset());
  });

  it("sends every set filter, with one categoryIds entry per category", async () => {
    get.mockResolvedValueOnce({ data: { items: [], pagination: {} } });
    await transactionService.getTransactions({
      startDate: "2026-01-01",
      endDate: "2026-01-31",
      categoryIds: [3, 7],
      type: TransactionType.Expense,
      currency: "MYR",
      minAmount: 0,
      maxAmount: 100,
      searchTerm: "coffee",
      sortBy: "amount",
      sortDescending: false,
      pageNumber: 2,
      pageSize: 50,
    });
    expect(get.mock.calls[0][0]).toBe("/transactions");
    expect(sentParams()).toBe(
      `startDate=2026-01-01&endDate=2026-01-31&categoryIds=3&categoryIds=7&type=${TransactionType.Expense}` +
        "&currency=MYR&minAmount=0&maxAmount=100&searchTerm=coffee&sortBy=amount&sortDescending=false&page=2&pageSize=50"
    );
  });

  it("falls back to the single categoryId and sends nothing for an empty filter", async () => {
    get.mockResolvedValue({ data: { items: [] } });
    await transactionService.getTransactions({ categoryIds: [], categoryId: 4 });
    expect(sentParams()).toBe("categoryIds=4");
    get.mockClear();
    await transactionService.getTransactions();
    expect(sentParams()).toBe("");
  });

  it("returns an empty first page when the API sends no data", async () => {
    get.mockResolvedValueOnce({ data: null });
    const page = await transactionService.getTransactions();
    expect(page.items).toEqual([]);
    expect(page.pagination).toMatchObject({ currentPage: 1, totalCount: 0, hasNext: false });
  });

  it("asks for totals with the list's filter", async () => {
    get.mockResolvedValueOnce({ data: { count: 2, byCurrency: [] } });
    await transactionService.getTotals({ startDate: "2026-02-01", categoryIds: [1], searchTerm: "a b" });
    expect(get).toHaveBeenCalledWith("/transactions/totals?startDate=2026-02-01&categoryIds=1&searchTerm=a+b");
  });

  it("sends the account and tag filters to the list and its totals", async () => {
    get.mockResolvedValue({ data: null });
    await transactionService.getTransactions({ type: TransactionType.Income, accountId: 2, tagId: 5 });
    expect(sentParams()).toBe(`type=${TransactionType.Income}&accountId=2&tagId=5`);
    get.mockClear();
    await transactionService.getTotals({ type: TransactionType.Income, accountId: 2, tagId: 5 });
    expect(get).toHaveBeenCalledWith(`/transactions/totals?type=${TransactionType.Income}&accountId=2&tagId=5`);
  });

  it("reads the currency review and the number fixed, defaulting when empty", async () => {
    get.mockResolvedValueOnce({ data: null });
    await expect(transactionService.getCurrencyReview()).resolves.toEqual([]);
    post.mockResolvedValueOnce({ data: { fixed: 3 } });
    await expect(transactionService.fixCurrencyReview([1, 2, 3])).resolves.toBe(3);
    expect(post).toHaveBeenCalledWith("/transactions/currency-review/fix", { transactionIds: [1, 2, 3] });
    post.mockResolvedValueOnce({ data: null });
    await expect(transactionService.fixCurrencyReview([])).resolves.toBe(0);
  });

  it("creates, batches, updates, reads and deletes", async () => {
    post.mockResolvedValue({ data: { id: 1 } });
    put.mockResolvedValue({ data: { id: 1 } });
    get.mockResolvedValue({ data: { id: 1 } });
    del.mockResolvedValue({ data: null });

    await transactionService.createTransaction({ amount: 1 } as never);
    expect(post).toHaveBeenCalledWith("/transactions", { amount: 1 });
    await transactionService.createTransactionBatch([{ amount: 1 }] as never);
    expect(post).toHaveBeenCalledWith("/transactions/batch", [{ amount: 1 }]);
    await transactionService.updateTransaction(5, { amount: 2 } as never);
    expect(put).toHaveBeenCalledWith("/transactions/5", { amount: 2 });
    await expect(transactionService.getTransactionById(5)).resolves.toEqual({ id: 1 });
    expect(get).toHaveBeenCalledWith("/transactions/5");
    await transactionService.deleteTransaction(5);
    expect(del).toHaveBeenCalledWith("/transactions/5");
  });

  it("asks for a summary grouped by category by default", async () => {
    get.mockResolvedValueOnce({ data: {} });
    await transactionService.getTransactionSummary("2026-01-01", "2026-01-31");
    expect(get).toHaveBeenCalledWith("/transactions/summary", {
      params: { startDate: "2026-01-01", endDate: "2026-01-31", groupBy: "category" },
    });
  });
});
