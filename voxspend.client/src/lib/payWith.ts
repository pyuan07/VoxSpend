/**
 * The add sheet's "Pay with" account: remembered while the user is recording a run of transactions,
 * then back to the default account, so a one-off USD purchase doesn't make tomorrow's lunch USD.
 * The memory lasts PAY_WITH_TTL_MS since the last use and never past the end of the local day.
 * Explicit words always win per item ("20 美金", "用 Wise 卡") and don't change it.
 */
export const PAY_WITH_TTL_MS = 6 * 60 * 60 * 1000;

interface Remembered {
  accountId: number;
  /** Last time it was chosen or used to save, ms since epoch. */
  at: number;
}

const sameLocalDay = (a: Date, b: Date) => a.toDateString() === b.toDateString();

/** The remembered account id, or undefined when there is none or it has expired. */
export function readPayWith(raw: string | null | undefined, now: Date = new Date()): number | undefined {
  if (!raw) return undefined;
  try {
    const value = JSON.parse(raw) as Partial<Remembered>;
    if (typeof value?.accountId !== "number" || typeof value.at !== "number") return undefined;
    const age = now.getTime() - value.at;
    if (age < 0 || age >= PAY_WITH_TTL_MS || !sameLocalDay(new Date(value.at), now)) return undefined;
    return value.accountId;
  } catch {
    return undefined; // older plain-number format or junk: start from the default
  }
}

export const writePayWith = (accountId: number, now: Date = new Date()): string =>
  JSON.stringify({ accountId, at: now.getTime() } satisfies Remembered);
