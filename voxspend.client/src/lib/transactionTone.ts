import { TransactionType } from "@/types";

export const isTransferType = (type: TransactionType): boolean =>
  type === TransactionType.TransferOut || type === TransactionType.TransferIn;

/** Money leaving the account: expenses and the outgoing leg of a transfer. */
export const isOutflowType = (type: TransactionType): boolean =>
  type === TransactionType.Expense || type === TransactionType.TransferOut;

type Tone = "transfer" | "expense" | "income";

const toneOf = (type: TransactionType): Tone => {
  if (isTransferType(type)) return "transfer";
  return isOutflowType(type) ? "expense" : "income";
};

const TEXT: Record<Tone, string> = { transfer: "text-transfer", expense: "text-expense", income: "text-income" };
const BACKGROUND: Record<Tone, string> = {
  transfer: "bg-transfer/10",
  expense: "bg-destructive/10",
  income: "bg-success/10",
};

/** Text colour for an amount: transfers neutral blue, money out red, money in green. */
export const amountTextClass = (type: TransactionType): string => TEXT[toneOf(type)];

/** Matching tinted background, e.g. for the transaction detail header. */
export const amountBackgroundClass = (type: TransactionType): string => BACKGROUND[toneOf(type)];

/** "−" for money out, "+" for money in (transfers by direction). */
export const amountSign = (type: TransactionType): string => (isOutflowType(type) ? "−" : "+");
