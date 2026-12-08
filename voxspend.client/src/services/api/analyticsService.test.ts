import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const get = vi.fn();
vi.mock("./apiClient", () => ({
  default: { get: (...args: unknown[]) => get(...args), defaults: { baseURL: "/api" } },
}));

const auth = { token: "old" as string | null, refreshTokens: vi.fn() };
vi.mock("@/stores/useAuthStore", () => ({ useAuthStore: { getState: () => auth } }));

const { analyticsService } = await import("./analyticsService");

const file = (status = 200) =>
  new Response(status === 200 ? "a,b\n1,2" : "nope", { status, statusText: status === 200 ? "OK" : "Unauthorized" });

const fetchMock = vi.fn();
const authHeaders = () => fetchMock.mock.calls.map(([, init]) => (init as RequestInit).headers);

describe("analyticsService exports", () => {
  let clicked: HTMLAnchorElement[];

  beforeEach(() => {
    auth.token = "old";
    auth.refreshTokens.mockReset();
    fetchMock.mockReset();
    vi.stubGlobal("fetch", fetchMock);
    window.URL.createObjectURL = vi.fn(() => "blob:file");
    window.URL.revokeObjectURL = vi.fn();
    clicked = [];
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (this: HTMLAnchorElement) {
      clicked.push(this);
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  it("downloads a CSV of the filtered transactions", async () => {
    fetchMock.mockResolvedValueOnce(file());
    await analyticsService.exportToCsv({
      startDate: "2026-01-01",
      endDate: "2026-01-31",
      searchTerm: "coffee",
      categoryIds: [2, 5],
    });
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/transactions/export/csv?startDate=2026-01-01&endDate=2026-01-31&searchTerm=coffee&categoryIds=2&categoryIds=5",
      { method: "GET", headers: { Authorization: "Bearer old" } }
    );
    expect(clicked).toHaveLength(1);
    expect(clicked[0].download).toMatch(/^transactions_\d{4}-\d{2}-\d{2}\.csv$/);
    expect(clicked[0].isConnected).toBe(false);
    expect(window.URL.revokeObjectURL).toHaveBeenCalledWith("blob:file");
  });

  it("downloads Excel as .xlsx with no filter", async () => {
    fetchMock.mockResolvedValueOnce(file());
    await analyticsService.exportToExcel();
    expect(fetchMock.mock.calls[0][0]).toBe("/api/transactions/export/excel?");
    expect(clicked[0].download).toMatch(/\.xlsx$/);
  });

  it("renews an expired access token and retries once", async () => {
    fetchMock.mockResolvedValueOnce(file(401)).mockResolvedValueOnce(file());
    auth.refreshTokens.mockImplementation(async () => {
      auth.token = "new";
      return true;
    });
    await analyticsService.exportToCsv();
    expect(auth.refreshTokens).toHaveBeenCalledTimes(1);
    expect(authHeaders()).toEqual([{ Authorization: "Bearer old" }, { Authorization: "Bearer new" }]);
    expect(clicked).toHaveLength(1);
  });

  it("fails without retrying when the session can't be renewed", async () => {
    fetchMock.mockResolvedValueOnce(file(401));
    auth.refreshTokens.mockResolvedValue(false);
    await expect(analyticsService.exportToExcel()).rejects.toThrow("Export failed: Unauthorized - nope");
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(clicked).toHaveLength(0);
  });

  it("doesn't refresh for other errors, and sends no header when signed out", async () => {
    auth.token = null;
    fetchMock.mockResolvedValueOnce(new Response("boom", { status: 500, statusText: "Server Error" }));
    await expect(analyticsService.exportToCsv()).rejects.toThrow("Export failed: Server Error - boom");
    expect(auth.refreshTokens).not.toHaveBeenCalled();
    expect(authHeaders()).toEqual([{}]);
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
    expect(get).toHaveBeenCalledWith("/transactions/analytics/monthly?year=2026&month=3");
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
