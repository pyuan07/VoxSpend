import { Account, Category, CreateTransactionRequest, CurrencyCodeType, TransactionType } from "@/types";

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
export type DraftField = "amount" | "category" | "account";

/** The required fields this draft is still missing (empty = it can be saved). */
export const draftIssues = (draft: TransactionDraft): DraftField[] => {
  const issues: DraftField[] = [];
  if (!(draft.amount > 0)) issues.push("amount");
  if (!(draft.categoryId > 0)) issues.push("category");
  if (!(draft.accountId > 0)) issues.push("account");
  return issues;
};

export const isValidDraft = (draft: TransactionDraft) => draftIssues(draft).length === 0;

export const fromExtracted = (transactions: CreateTransactionRequest[]): TransactionDraft[] =>
  transactions.map((tx) => ({ ...tx, key: newKey() }));

export function blankDraft(
  categories: Category[],
  accounts: Account[],
  currency: CurrencyCodeType,
  /** "YYYY-MM-DD"; defaults to today */
  date?: string
): TransactionDraft {
  const account = accounts.find((a) => a.isDefault) ?? accounts[0];
  return {
    key: newKey(),
    description: "",
    amount: 0,
    currency,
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

/** What gets sent to the API: drop the UI-only fields. */
export function toRequest(draft: TransactionDraft, categories: Category[]): CreateTransactionRequest {
  const request: Partial<TransactionDraft> = {
    ...draft,
    description: draft.description.trim() || categories.find((c) => c.id === draft.categoryId)?.name || "Transaction",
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
