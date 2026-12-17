import { Account, Category, CreateTransactionRequest, CurrencyCodeType, TransactionType } from "@/types";
import type { TFunction } from "i18next";
import { isPositive } from "@/lib/money";
import { categoryDisplayName } from "@/lib/categoryName";

/** A transaction the user is still reviewing in the add-transaction modal. */
export interface TransactionDraft extends CreateTransactionRequest {
  key: string;
  /** AI certainty, 0–1. Cleared once the user edits the draft. */
  confidence?: number;
  processedText?: string;
  originalVoiceText?: string;
  isVoiceGenerated?: boolean;
}

/** Below this the AI was unsure, so the draft is highlighted for the user to check. */
export const LOW_CONFIDENCE = 0.7;

let nextKey = 0;
const newKey = () => `draft-${Date.now()}-${nextKey++}`;

export const needsReview = (draft: TransactionDraft) =>
  draft.confidence !== undefined && draft.confidence < LOW_CONFIDENCE;

/** Fields a draft can't be saved without, in the order they appear on the card. */
export type DraftField = "amount" | "category" | "account" | "charged";

/**
 * The required fields this draft is still missing (empty = it can be saved). With the accounts, a draft in
 * another currency than its account also needs the amount charged to the account (filled from the day's
 * rate, or typed when there is none), so a balance never moves 1:1 across currencies.
 */
export const draftIssues = (draft: TransactionDraft, accounts: Account[] = []): DraftField[] => {
  const issues: DraftField[] = [];
  if (!isPositive(draft.amount)) issues.push("amount");
  if (!isPositive(draft.categoryId)) issues.push("category");
  if (!isPositive(draft.accountId)) issues.push("account");
  else if (needsConversion(draft, accounts) && !hasCharged(draft, accounts)) issues.push("charged");
  return issues;
};

export const isValidDraft = (draft: TransactionDraft, accounts: Account[] = []) => draftIssues(draft, accounts).length === 0;

/** The currency of the draft's account, when known. */
export const accountCurrencyOf = (draft: Pick<TransactionDraft, "accountId">, accounts: Account[]) =>
  accounts.find((a) => a.id === draft.accountId)?.currency as CurrencyCodeType | undefined;

/** Paid in another currency than the account it is charged to. */
export const needsConversion = (draft: TransactionDraft, accounts: Account[]) => {
  const accountCurrency = accountCurrencyOf(draft, accounts);
  return !!accountCurrency && accountCurrency !== draft.currency;
};

/** The draft carries the amount charged to its account, in the account's currency. */
export const hasCharged = (draft: TransactionDraft, accounts: Account[]) =>
  (draft.originalAmount ?? 0) > 0 && draft.originalCurrency === accountCurrencyOf(draft, accounts);

/** Decimals the account amount is rounded to (whole yen, won, dong and rupiah). */
const decimalsOf = (currency?: string) => (currency && ["JPY", "KRW", "VND", "IDR"].includes(currency) ? 0 : 2);
const roundTo = (value: number, decimals: number) => Math.round(value * 10 ** decimals) / 10 ** decimals;

/**
 * A new paid amount: the charged amount follows at the same rate (rate = paid units per 1 account unit,
 * as the API stores it). Without a rate there is nothing to follow.
 */
export function withAmount(draft: TransactionDraft, amount: number): TransactionDraft {
  const next = { ...draft, amount };
  if (draft.exchangeRate && draft.exchangeRate > 0 && draft.originalCurrency) {
    next.originalAmount = amount > 0 ? roundTo(amount / draft.exchangeRate, decimalsOf(draft.originalCurrency)) : undefined;
  }
  return next;
}

/** The user typed what the account was charged: keep it, and the rate it implies. */
export function withCharged(draft: TransactionDraft, charged: number, accountCurrency: CurrencyCodeType): TransactionDraft {
  if (!isPositive(charged)) return { ...draft, originalAmount: undefined, originalCurrency: undefined, exchangeRate: undefined };
  return {
    ...draft,
    originalAmount: charged,
    originalCurrency: accountCurrency,
    exchangeRate: draft.amount > 0 ? Math.round((draft.amount / charged) * 1e8) / 1e8 : undefined,
  };
}

/** A rate for the draft (paid units per 1 account unit): the charged amount computed from it. */
export function withRate(draft: TransactionDraft, rate: number, accountCurrency: CurrencyCodeType): TransactionDraft {
  return {
    ...draft,
    exchangeRate: rate,
    originalCurrency: accountCurrency,
    originalAmount: draft.amount > 0 ? roundTo(draft.amount / rate, decimalsOf(accountCurrency)) : undefined,
  };
}

/** The currency or account changed: the old conversion no longer applies. */
export const withoutCharged = (draft: TransactionDraft): TransactionDraft => ({
  ...draft,
  originalAmount: undefined,
  originalCurrency: undefined,
  exchangeRate: undefined,
});

/**
 * What the drafts take from (or add to) the accounts, per account currency: the charged amount for
 * converted drafts, else the amount. Expenses negative, income positive.
 */
export function accountTotals(drafts: TransactionDraft[], accounts: Account[]): [CurrencyCodeType, number][] {
  const totals = new Map<CurrencyCodeType, number>();
  for (const d of drafts) {
    const converted = needsConversion(d, accounts) && hasCharged(d, accounts);
    const currency = converted ? (d.originalCurrency as CurrencyCodeType) : d.currency;
    const value = converted ? (d.originalAmount ?? 0) : d.amount;
    const signed = d.type === TransactionType.Income ? value : -value;
    totals.set(currency, (totals.get(currency) ?? 0) + signed);
  }
  return [...totals.entries()];
}

export const fromExtracted = (transactions: CreateTransactionRequest[]): TransactionDraft[] =>
  transactions.map((tx) => ({ ...tx, key: newKey() }));

export function blankDraft(
  categories: Category[],
  accounts: Account[],
  currency: CurrencyCodeType,
  /** "YYYY-MM-DD"; defaults to today */
  date?: string,
  /** The account picked in the sheet ("Pay with"); else the default account */
  accountId?: number
): TransactionDraft {
  const account = accounts.find((a) => a.id === accountId) ?? accounts.find((a) => a.isDefault) ?? accounts[0];
  return {
    key: newKey(),
    description: "",
    amount: 0,
    // A hand-entered draft is in the paying account's currency unless the user changes it
    currency: (account?.currency as CurrencyCodeType) || currency,
    type: TransactionType.Expense,
    transactionDate: `${date ?? todayLocal()}T12:00:00${localOffset()}`,
    categoryId: fallbackCategoryId(categories, TransactionType.Expense),
    accountId: account?.id ?? 0,
  };
}

/** The "Other …" category of a type, or the first one of that type. */
export function fallbackCategoryId(categories: Category[], type: TransactionType): number {
  const ofType = categories.filter((c) => c.type === type);
  return (ofType.find((c) => c.name.toLowerCase().startsWith("other")) ?? ofType[0])?.id ?? 0;
}

/**
 * What gets sent to the API: drop the UI-only fields. A draft without a note is saved under its category's
 * name, else "Transaction", both in the user's language.
 */
export function toRequest(draft: TransactionDraft, categories: Category[], t: TFunction): CreateTransactionRequest {
  const request: Partial<TransactionDraft> = {
    ...draft,
    description:
      draft.description.trim() ||
      categoryDisplayName(t, categories.find((c) => c.id === draft.categoryId)?.name) ||
      t("defaultTransactionName"),
  };
  delete request.key;
  delete request.confidence;
  return request as CreateTransactionRequest;
}

/** "2026-11-19T12:30:00+08:00" → "2026-11-19" (the date as the user sees it, no time-zone shift). */
export const datePart = (isoWithOffset: string) => isoWithOffset.slice(0, 10);

export const withDate = (isoWithOffset: string, date: string) =>
  isoWithOffset.length > 10 ? date + isoWithOffset.slice(10) : `${date}T12:00:00${localOffset()}`;

export function todayLocal() {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

function localOffset() {
  const minutes = -new Date().getTimezoneOffset();
  const sign = minutes >= 0 ? "+" : "-";
  const abs = Math.abs(minutes);
  return `${sign}${String(Math.floor(abs / 60)).padStart(2, "0")}:${String(abs % 60).padStart(2, "0")}`;
}
