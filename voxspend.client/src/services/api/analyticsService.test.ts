import { beforeEach, describe, expect, it, vi } from "vitest";
import { TransactionType } from "@/types";

const get = vi.fn();
vi.mock("./apiClient", () => ({
  default: { get: (...args: unknown[]) => get(...args) },
}));

const { analyticsService } = await import("./analyticsService");

describe("analyticsService exports", () => {
  let clicked: HTMLAnchorElement[];

  beforeEach(() => {
    get.mockReset();
    window.URL.createObjectURL = vi.fn(() => "blob:file");
    window.URL.revokeObjectURL = vi.fn();
    clicked = [];
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (this: HTMLAnchorElement) {
      clicked.push(this);
    });
  });

  it("exports with the list's type, account and tag filters", async () => {
    get.mockResolvedValueOnce({ data: new Blob([]) });
    await analyticsService.exportToCsv({ type: TransactionType.Expense, accountId: 2, tagId: 5 });
    expect(get.mock.calls[0][0]).toBe(`/transactions/export/csv?type=${TransactionType.Expense}&accountId=2&tagId=5`);
  });

  it("asks for a period's day rates, and takes no answer as none", async () => {
    get.mockResolvedValueOnce({ data: null });
    await expect(analyticsService.getDayRates("2026-03-01", "2026-03-31")).resolves.toEqual([]);
    expect(get).toHaveBeenCalledWith("/transactions/analytics/day-rates?startDate=2026-03-01&endDate=2026-03-31");
  });

  it("downloads a CSV of the filtered transactions via apiClient", async () => {
    const blob = new Blob(["a,b\n1,2"], { type: "text/csv" });
    get.mockResolvedValueOnce({ data: blob });

    await analyticsService.exportToCsv({
      startDate: "2026-01-01",
      endDate: "2026-01-31",
      searchTerm: "coffee",
      categoryIds: [2, 5],
    });

    expect(get).toHaveBeenCalledWith(
      "/transactions/export/csv?startDate=2026-01-01&endDate=2026-01-31&searchTerm=coffee&categoryIds=2&categoryIds=5",
      { responseType: "blob", timeout: 0 }
    );
    expect(window.URL.createObjectURL).toHaveBeenCalledWith(blob);
    expect(clicked).toHaveLength(1);
    expect(clicked[0].download).toMatch(/^transactions_\d{4}-\d{2}-\d{2}\.csv$/);
    expect(clicked[0].isConnected).toBe(false);
    expect(window.URL.revokeObjectURL).toHaveBeenCalledWith("blob:file");
  });

  it("downloads CSV with no filter", async () => {
    get.mockResolvedValueOnce({ data: new Blob(["a,b"]) });

    await analyticsService.exportToCsv();

    expect(get).toHaveBeenCalledWith("/transactions/export/csv", { responseType: "blob", timeout: 0 });
    expect(clicked[0].download).toMatch(/\.csv$/);
  });

  it("propagates apiClient errors without creating a download link", async () => {
    get.mockRejectedValueOnce(new Error("Server Error"));

    await expect(analyticsService.exportToCsv()).rejects.toThrow("Server Error");
    expect(clicked).toHaveLength(0);
  });
});

describe("analyticsService reports", () => {
  beforeEach(() => get.mockReset().mockResolvedValue({ data: { ok: true } }));

  it("asks for dashboard analytics with optional dates", async () => {
    await expect(analyticsService.getDashboardAnalytics("2026-01-01", "2026-01-31")).resolves.toEqual({ ok: true });
    expect(get).toHaveBeenCalledWith("/transactions/analytics/dashboard?startDate=2026-01-01&endDate=2026-01-31");
    await analyticsService.getDashboardAnalytics();
    expect(get).toHaveBeenLastCalledWith("/transactions/analytics/dashboard?");
  });

  it("asks for a month", async () => {
    await analyticsService.getMonthlyAnalytics(2026, 3);
    expect(get).toHaveBeenCalledWith(
      expect.stringMatching(/^\/transactions\/analytics\/monthly\?year=2026&month=3&today=\d{4}-\d{2}-\d{2}$/)
    );
  });

  it("asks for a report in the given or the browser's time zone", async () => {
    await analyticsService.getReport({ startDate: "2026-01-01", endDate: "2026-06-30", accountId: 4, timeZone: "Asia/Tokyo" });
    expect(get).toHaveBeenCalledWith(
      "/transactions/analytics/report?startDate=2026-01-01&endDate=2026-06-30&timeZone=Asia%2FTokyo&accountId=4"
    );
    await analyticsService.getReport({ startDate: "2026-01-01", endDate: "2026-01-31" });
    const zone = encodeURIComponent(Intl.DateTimeFormat().resolvedOptions().timeZone);
    expect(get).toHaveBeenLastCalledWith(
      `/transactions/analytics/report?startDate=2026-01-01&endDate=2026-01-31&timeZone=${zone}`
    );
  });
});
