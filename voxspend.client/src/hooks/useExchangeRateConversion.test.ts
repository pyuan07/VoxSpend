import { useEffect } from "react";
import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  computeExchangeRate,
  computeTargetAmount,
  useExchangeRateConversion,
} from "./useExchangeRateConversion";
import currencyService, { type ExchangeRateResponse } from "@/services/api/currencyService";

vi.mock("@/services/api/currencyService", () => ({
  default: {
    getExchangeRate: vi.fn(),
  },
}));

function mockRate(
  fromCurrency: string,
  toCurrency: string,
  rate: number,
  isAvailable = true
): ExchangeRateResponse {
  return {
    fromCurrency,
    toCurrency,
    rate,
    isAvailable,
    lastUpdated: "2026-01-01T00:00:00Z",
    source: "test",
    age: "0m",
  };
}

describe("exchange rate pure helpers", () => {
  it("computes target amount in divide and multiply directions", () => {
    expect(computeTargetAmount(5000, 125, "divide")).toBe("40.00");
    expect(computeTargetAmount(100, 1.35, "multiply")).toBe("135.00");
    expect(computeTargetAmount(0, 1.35, "multiply")).toBe("");
    expect(computeTargetAmount(100, 0, "divide")).toBe("");
  });

  it("computes exchange rate in divide and multiply directions", () => {
    expect(computeExchangeRate(5000, 40, "divide")).toBe("125.0000");
    expect(computeExchangeRate(100, 135, "multiply")).toBe("1.3500");
    expect(computeExchangeRate(0, 40, "divide")).toBe("");
    expect(computeExchangeRate(100, 0, "multiply")).toBe("");
  });
});

describe("useExchangeRateConversion", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("fetches rate and computes target amount when currencies differ", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "JPY", 125));

    const { result } = renderHook(() =>
      useExchangeRateConversion({
        fromCurrency: "SGD",
        toCurrency: "JPY",
        primaryAmount: "5000",
        direction: "divide",
      })
    );

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("125.0000");
    });
    expect(result.current.targetAmount).toBe("40.00");
  });

  it("sets sameCurrencyRate without calling API when currencies match", () => {
    const { result } = renderHook(() =>
      useExchangeRateConversion({
        fromCurrency: "USD",
        toCurrency: "USD",
        primaryAmount: "100",
        direction: "multiply",
        sameCurrencyRate: "1.0",
      })
    );

    expect(currencyService.getExchangeRate).not.toHaveBeenCalled();
    expect(result.current.exchangeRate).toBe("1.0");
    expect(result.current.targetAmount).toBe("");
  });

  it("switches to amount mode when rate is unavailable and no fallback is provided", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "ARS", 0, false));

    const { result } = renderHook(() =>
      useExchangeRateConversion({
        fromCurrency: "SGD",
        toCurrency: "ARS",
        primaryAmount: "100",
        direction: "divide",
      })
    );

    await waitFor(() => {
      expect(result.current.rateMode).toBe("amount");
    });
    expect(result.current.exchangeRate).toBe("");
  });

  it("applies fallbackRateOnUnavailable when API fails", async () => {
    vi.mocked(currencyService.getExchangeRate).mockRejectedValueOnce(new Error("network"));

    const { result } = renderHook(() =>
      useExchangeRateConversion({
        fromCurrency: "SGD",
        toCurrency: "USD",
        primaryAmount: "50",
        direction: "multiply",
        fallbackRateOnUnavailable: "1.0",
      })
    );

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("1.0");
    });
    expect(result.current.targetAmount).toBe("50.00");
  });

  it("ignores stale responses when currency pair changes mid-flight", async () => {
    let resolveFirst!: (val: ExchangeRateResponse) => void;
    const firstPromise = new Promise<ExchangeRateResponse>((r) => {
      resolveFirst = r;
    });

    vi.mocked(currencyService.getExchangeRate)
      .mockReturnValueOnce(firstPromise)
      .mockResolvedValueOnce(mockRate("SGD", "EUR", 0.7));

    const { result, rerender } = renderHook(
      ({ toCurrency }: { toCurrency: string }) =>
        useExchangeRateConversion({
          fromCurrency: "SGD",
          toCurrency,
          primaryAmount: "100",
          direction: "multiply",
        }),
      { initialProps: { toCurrency: "USD" } }
    );

    rerender({ toCurrency: "EUR" });

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("0.7000");
    });

    // Resolve the older USD request later; it must not overwrite EUR's 0.7000
    await act(async () => {
      resolveFirst(mockRate("SGD", "USD", 0.75));
      await firstPromise;
    });

    expect(result.current.exchangeRate).toBe("0.7000");
  });

  it("recalculates on manual rate, target amount, and primary amount changes", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "USD", 0.75));

    const { result } = renderHook(() =>
      useExchangeRateConversion({
        fromCurrency: "SGD",
        toCurrency: "USD",
        primaryAmount: "100",
        direction: "multiply",
      })
    );

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("0.7500");
    });

    act(() => {
      result.current.handleRateChange("0.80");
    });
    expect(result.current.targetAmount).toBe("80.00");

    act(() => {
      result.current.syncWithPrimaryAmount("200");
    });
    expect(result.current.targetAmount).toBe("160.00");

    act(() => {
      result.current.setRateMode("amount");
    });
    act(() => {
      result.current.handleTargetAmountChange("150");
    });
    expect(result.current.exchangeRate).toBe("1.5000");
  });

  it("resets rateMode to rate and calculates targetAmount when switching from unavailable pair to available pair", async () => {
    vi.mocked(currencyService.getExchangeRate)
      .mockResolvedValueOnce(mockRate("SGD", "ARS", 0, false))
      .mockResolvedValueOnce(mockRate("SGD", "USD", 0.75, true));

    const { result, rerender } = renderHook(
      ({ toCurrency }: { toCurrency: string }) =>
        useExchangeRateConversion({
          fromCurrency: "SGD",
          toCurrency,
          primaryAmount: "100",
          direction: "multiply",
        }),
      { initialProps: { toCurrency: "ARS" } }
    );

    await waitFor(() => {
      expect(result.current.rateMode).toBe("amount");
    });
    expect(result.current.exchangeRate).toBe("");
    expect(result.current.targetAmount).toBe("");

    rerender({ toCurrency: "USD" });

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("0.7500");
    });
    expect(result.current.rateMode).toBe("rate");
    expect(result.current.targetAmount).toBe("75.00");
  });

  it("resets rateMode to rate when switching from unavailable pair to same currency", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "ARS", 0, false));

    const { result, rerender } = renderHook(
      ({ toCurrency }: { toCurrency: string }) =>
        useExchangeRateConversion({
          fromCurrency: "SGD",
          toCurrency,
          primaryAmount: "100",
          direction: "divide",
          sameCurrencyRate: "1.0",
        }),
      { initialProps: { toCurrency: "ARS" } }
    );

    await waitFor(() => {
      expect(result.current.rateMode).toBe("amount");
    });

    rerender({ toCurrency: "SGD" });

    await waitFor(() => {
      expect(result.current.rateMode).toBe("rate");
    });
    expect(result.current.exchangeRate).toBe("1.0");
    expect(result.current.targetAmount).toBe("");
  });

  it("keeps syncWithPrimaryAmount referentially stable across manual edits and prevents effect re-runs", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "USD", 0.75));
    const effectSpy = vi.fn();

    const { result } = renderHook(
      ({ currentAmount }: { currentAmount: string }) => {
        const conversion = useExchangeRateConversion({
          fromCurrency: "SGD",
          toCurrency: "USD",
          primaryAmount: currentAmount,
          direction: "multiply",
        });

        const { syncWithPrimaryAmount } = conversion;
        useEffect(() => {
          effectSpy(currentAmount);
          syncWithPrimaryAmount(currentAmount);
        }, [currentAmount, syncWithPrimaryAmount]);

        return conversion;
      },
      { initialProps: { currentAmount: "100" } }
    );

    await waitFor(() => {
      expect(result.current.exchangeRate).toBe("0.7500");
    });

    const initialSyncRef = result.current.syncWithPrimaryAmount;
    const callsAfterMount = effectSpy.mock.calls.length;
    expect(callsAfterMount).toBe(1);

    act(() => {
      result.current.handleRateChange("0.80");
    });
    expect(result.current.syncWithPrimaryAmount).toBe(initialSyncRef);
    expect(effectSpy).toHaveBeenCalledTimes(callsAfterMount);

    act(() => {
      result.current.setRateMode("amount");
    });
    expect(result.current.syncWithPrimaryAmount).toBe(initialSyncRef);
    expect(effectSpy).toHaveBeenCalledTimes(callsAfterMount);

    act(() => {
      result.current.handleTargetAmountChange("150");
    });
    expect(result.current.syncWithPrimaryAmount).toBe(initialSyncRef);
    expect(effectSpy).toHaveBeenCalledTimes(callsAfterMount);
    expect(result.current.exchangeRate).toBe("1.5000");

    // Verify syncWithPrimaryAmount still uses latest targetAmount in amount mode
    act(() => {
      result.current.syncWithPrimaryAmount("200");
    });
    expect(result.current.exchangeRate).toBe("0.7500");

    // Verify syncWithPrimaryAmount still uses latest exchangeRate in rate mode
    act(() => {
      result.current.setRateMode("rate");
    });
    act(() => {
      result.current.handleRateChange("0.90");
    });
    expect(result.current.syncWithPrimaryAmount).toBe(initialSyncRef);
    act(() => {
      result.current.syncWithPrimaryAmount("300");
    });
    expect(result.current.targetAmount).toBe("270.00");
  });

  it("syncWithPrimaryAmount computes exchangeRate in amount mode even when exchangeRate started empty", async () => {
    vi.mocked(currencyService.getExchangeRate).mockResolvedValueOnce(mockRate("SGD", "ARS", 0, false));

    const { result, rerender } = renderHook(
      ({ currentAmount }: { currentAmount: string }) => {
        const conversion = useExchangeRateConversion({
          fromCurrency: "SGD",
          toCurrency: "ARS",
          primaryAmount: currentAmount,
          direction: "multiply",
        });

        const { syncWithPrimaryAmount } = conversion;
        useEffect(() => {
          syncWithPrimaryAmount(currentAmount);
        }, [currentAmount, syncWithPrimaryAmount]);

        return conversion;
      },
      { initialProps: { currentAmount: "" } }
    );

    await waitFor(() => {
      expect(result.current.rateMode).toBe("amount");
    });
    expect(result.current.exchangeRate).toBe("");

    // User enters targetAmount while primaryAmount is empty, so exchangeRate remains ''
    act(() => {
      result.current.handleTargetAmountChange("200");
    });
    expect(result.current.targetAmount).toBe("200");
    expect(result.current.exchangeRate).toBe("");

    // Now primaryAmount is entered; syncWithPrimaryAmount should compute exchangeRate
    rerender({ currentAmount: "100" });

    expect(result.current.exchangeRate).toBe("2.0000");
  });
});
