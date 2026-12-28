import { useEffect, useState } from "react";
import currencyService from "@/services/api/currencyService";

/**
 * Today's rate from each currency to `target` (1 unit = rate units of the target). A currency is missing
 * until its rate arrives, and stays missing when there is none.
 */
export function useRatesTo(target: string | undefined, currencies: string[]): Record<string, number | undefined> {
  const [loaded, setLoaded] = useState<{ target?: string; rates: Record<string, number | undefined> }>({ rates: {} });
  const key = [...new Set(currencies)].filter((c) => c !== target).sort((a, b) => a.localeCompare(b)).join(",");

  useEffect(() => {
    if (!target || !key) return;
    let current = true;
    void Promise.all(
      key.split(",").map(async (currency) => {
        try {
          const result = await currencyService.getExchangeRate(currency, target);
          return [currency, result.isAvailable ? result.rate : undefined] as const;
        } catch {
          return [currency, undefined] as const;
        }
      })
    ).then((pairs) => {
      if (current) setLoaded({ target, rates: Object.fromEntries(pairs) });
    });
    return () => {
      current = false;
    };
  }, [target, key]);

  // Rates to another target (the report currency was just changed) would be wrong ones
  return loaded.target === target ? loaded.rates : {};
}
