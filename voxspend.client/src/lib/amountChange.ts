/** What a period is compared with; each has its own wording under `ux.change.*`. */
export type ChangeBasis = "lastMonth" | "sameDays" | "previousPeriod";

export interface AmountChange {
  kind: "more" | "less" | "same";
  /** How much more or less, never negative. */
  amount: number;
}

/** The difference in money, which stays readable where a percentage doesn't (from $5 to $63 is "+1160%"). */
export function amountChange(current: number, previous: number): AmountChange {
  const difference = Math.round((current - previous) * 100) / 100;
  if (difference === 0) return { kind: "same", amount: 0 };
  return { kind: difference > 0 ? "more" : "less", amount: Math.abs(difference) };
}
