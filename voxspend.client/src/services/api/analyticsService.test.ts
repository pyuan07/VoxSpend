import { beforeEach, describe, expect, it, vi } from "vitest";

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
      { responseType: "blob" }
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

    expect(get).toHaveBeenCalledWith("/transactions/export/csv", { responseType: "blob" });
    expect(clicked[0].download).toMatch(/\.csv$/);
  });

  it("propagates apiClient errors without creating a download link", async () => {
    get.mockRejectedValueOnce(new Error("Server Error"));

    await expect(analyticsService.exportToCsv()).rejects.toThrow("Server Error");
    expect(clicked).toHaveLength(0);
  });
});
