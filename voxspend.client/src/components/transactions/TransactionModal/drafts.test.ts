import { describe, expect, it } from "vitest";
import { Account, Category, CurrencyCode, TransactionType } from "@/types";
import { blankDraft, datePart, draftIssues, isValidDraft, todayLocal, withDate } from "./drafts";

const categories = [
  { id: 1, name: "Food", type: TransactionType.Expense },
  { id: 9, name: "Other Expenses", type: TransactionType.Expense },
] as Category[];
const accounts = [
  { id: 1, name: "Cash", isDefault: false },
  { id: 2, name: "Bank", isDefault: true },
] as Account[];

describe("drafts", () => {
  it("a blank draft defaults to today, the default account and the 'Other' category", () => {
    const draft = blankDraft(categories, accounts, CurrencyCode.USD);
    expect(datePart(draft.transactionDate)).toBe(todayLocal());
    expect(draft).toMatchObject({ accountId: 2, categoryId: 9, amount: 0, currency: "USD" });
  });

  it("a blank draft can be dated (recording for a day picked on the calendar)", () => {
    const draft = blankDraft(categories, accounts, CurrencyCode.USD, "2026-11-03");
    expect(datePart(draft.transactionDate)).toBe("2026-11-03");
  });

  it("todayLocal is the local calendar day", () => {
    expect(todayLocal()).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });

  it("withDate keeps the time and offset", () => {
    expect(withDate("2026-11-29T08:15:00+08:00", "2026-11-03")).toBe("2026-11-03T08:15:00+08:00");
  });

  it("lists the missing required fields in card order", () => {
    const draft = blankDraft(categories, accounts, CurrencyCode.USD);
    expect(draftIssues(draft)).toEqual(["amount"]);
    expect(isValidDraft(draft)).toBe(false);
    expect(draftIssues({ ...draft, amount: 5, categoryId: 0, accountId: 0 })).toEqual(["category", "account"]);
    expect(isValidDraft({ ...draft, amount: 5 })).toBe(true);
  });
});
