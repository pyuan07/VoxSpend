import { AccountType } from "@/types";

/** i18n key under `accountTypes.` for an account type (the labels are translated, never shown raw). */
export const accountTypeKey = (type: AccountType): string =>
  ({
    [AccountType.Checking]: "checking",
    [AccountType.Savings]: "savings",
    [AccountType.CreditCard]: "creditCard",
    [AccountType.Cash]: "cash",
    [AccountType.Investment]: "investment",
    [AccountType.Loan]: "loan",
    [AccountType.Other]: "other",
  })[type] ?? "other";

/**
 * Amounts in several currencies added up in one currency: each converted at its rate (1 unit = rate
 * units of the target). Null when a needed rate is missing, so the caller shows the per-currency
 * figures instead of a wrong total.
 */
export function totalIn(
  amounts: { currency: string; amount: number }[],
  target: string,
  rates: Record<string, number | undefined>
): number | null {
  let total = 0;
  for (const { currency, amount } of amounts) {
    if (amount === 0) continue;
    const rate = currency === target ? 1 : rates[currency];
    if (!rate || rate <= 0) return null;
    total += amount * rate;
  }
  return Math.round(total * 100) / 100;
}
