import { describe, expect, it } from "vitest";
import { TransactionType } from "@/types";
import {
  amountBackgroundClass,
  amountSign,
  amountTextClass,
  isOutflowType,
  isTransferType,
} from "./transactionTone";

describe("transaction tone", () => {
  it.each([
    [TransactionType.Expense, "text-expense", "bg-destructive/10", "−"],
    [TransactionType.Income, "text-income", "bg-success/10", "+"],
    [TransactionType.TransferOut, "text-transfer", "bg-transfer/10", "−"],
    [TransactionType.TransferIn, "text-transfer", "bg-transfer/10", "+"],
  ])("type %s → %s, %s, %s", (type, text, background, sign) => {
    expect(amountTextClass(type)).toBe(text);
    expect(amountBackgroundClass(type)).toBe(background);
    expect(amountSign(type)).toBe(sign);
  });

  it("classifies transfers and outflows", () => {
    expect(isTransferType(TransactionType.TransferIn)).toBe(true);
    expect(isTransferType(TransactionType.Income)).toBe(false);
    expect(isOutflowType(TransactionType.TransferOut)).toBe(true);
    expect(isOutflowType(TransactionType.TransferIn)).toBe(false);
  });
});
