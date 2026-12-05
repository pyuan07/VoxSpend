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

/** Sign shown in front of a signed total: "+" for money in, "−" (minus sign) for money out, nothing for zero. */
export function amountSign(amount: number): string {
  if (amount > 0) return "+";
  if (amount < 0) return "−";
  return "";
}

/** Text colour class for a signed total: income green, expense red, zero muted. */
export function amountTone(amount: number): string {
  if (amount > 0) return "text-income";
  if (amount < 0) return "text-expense";
  return "text-muted-foreground";
}

/** True for a number above zero; false for zero, negatives, NaN (an empty or unparsable input) and missing values. */
export function isPositive(value: number | null | undefined): boolean {
  return typeof value === "number" && value > 0;
}
