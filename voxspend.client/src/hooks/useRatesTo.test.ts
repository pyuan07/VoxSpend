import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const getExchangeRate = vi.fn();
vi.mock("@/services/api/currencyService", () => ({ default: { getExchangeRate } }));

const { useRatesTo } = await import("./useRatesTo");

describe("useRatesTo", () => {
  // Braces: a returned function would be run as the cleanup
  beforeEach(() => {
    getExchangeRate.mockReset();
  });

  it("loads each foreign currency once and leaves out the ones without a rate", async () => {
    getExchangeRate.mockImplementation(async (from: string) => {
      if (from === "JPY") throw new Error("offline");
      return from === "MYR" ? { isAvailable: true, rate: 0.25 } : { isAvailable: false };
    });
    const { result } = renderHook(() => useRatesTo("USD", ["MYR", "USD", "JPY", "MYR", "EUR"]));

    await waitFor(() => expect(result.current.MYR).toBe(0.25));
    expect(result.current.JPY).toBeUndefined();
    expect(result.current.EUR).toBeUndefined();
    expect(getExchangeRate.mock.calls.map(([from]) => from)).toEqual(["EUR", "JPY", "MYR"]);
  });

  it("asks for nothing when there is nothing to convert, and never reuses rates for another target", async () => {
    renderHook(() => useRatesTo(undefined, ["MYR"]));
    renderHook(() => useRatesTo("USD", ["USD"]));
    expect(getExchangeRate).not.toHaveBeenCalled();

    getExchangeRate.mockResolvedValueOnce({ isAvailable: true, rate: 0.25 }).mockReturnValue(new Promise(() => {}));
    const { result, rerender } = renderHook(({ target }) => useRatesTo(target, ["MYR"]), { initialProps: { target: "USD" } });
    await waitFor(() => expect(result.current.MYR).toBe(0.25));
    rerender({ target: "EUR" });
    expect(result.current).toEqual({});
  });
});
