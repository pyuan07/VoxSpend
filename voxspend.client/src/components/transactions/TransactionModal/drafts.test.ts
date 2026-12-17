import { describe, expect, it } from "vitest";
import { Account, Category, CurrencyCode, TransactionType } from "@/types";
import {
  accountTotals,
  blankDraft,
  datePart,
  draftIssues,
  hasCharged,
  isValidDraft,
  needsConversion,
  todayLocal,
  withAmount,
  withCharged,
  withDate,
  withoutCharged,
  withRate,
  toRequest,
} from "./drafts";
import type { TFunction } from "i18next";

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

describe("drafts across currencies", () => {
  const myr = { id: 1, name: "Maybank", isDefault: true, currency: "MYR" } as Account;
  const usd = { id: 3, name: "Wise USD", isDefault: false, currency: "USD" } as Account;
  const accts = [myr, usd];
  const lunch = { ...blankDraft(categories, accts, CurrencyCode.MYR), amount: 20, currency: CurrencyCode.USD };

  it("a blank draft takes the picked account and its currency", () => {
    expect(blankDraft(categories, accts, CurrencyCode.MYR, undefined, 3)).toMatchObject({ accountId: 3, currency: "USD" });
    expect(blankDraft(categories, accts, CurrencyCode.MYR)).toMatchObject({ accountId: 1, currency: "MYR" });
  });

  it("needs the amount charged to the account before it can be saved", () => {
    expect(needsConversion(lunch, accts)).toBe(true);
    expect(draftIssues(lunch, accts)).toEqual(["charged"]);
    expect(isValidDraft(lunch)).toBe(true); // without accounts the check can't run
    const charged = withCharged(lunch, 84.1, CurrencyCode.MYR);
    expect(hasCharged(charged, accts)).toBe(true);
    expect(draftIssues(charged, accts)).toEqual([]);
    expect(charged.exchangeRate).toBeCloseTo(0.2378, 4);
    expect(withCharged(charged, 0, CurrencyCode.MYR).originalAmount).toBeUndefined();
  });

  it("keeps the charged amount in step with the paid amount at the same rate", () => {
    const rated = withRate(lunch, 0.25, CurrencyCode.MYR);
    expect(rated.originalAmount).toBe(80);
    expect(withAmount(rated, 30).originalAmount).toBe(120);
    expect(withAmount(rated, 0).originalAmount).toBeUndefined();
    expect(withAmount(lunch, 5).originalAmount).toBeUndefined();
    expect(withRate({ ...lunch, currency: CurrencyCode.USD, amount: 10 }, 0.0067, "JPY" as CurrencyCode).originalAmount).toBe(1493);
  });

  it("drops the conversion when the currency or account changes", () => {
    expect(withoutCharged(withRate(lunch, 0.25, CurrencyCode.MYR))).toMatchObject({ originalAmount: undefined, exchangeRate: undefined });
  });

  it("totals what leaves each account, in the account's currency", () => {
    const drafts = [
      withRate(lunch, 0.25, CurrencyCode.MYR),
      { ...lunch, currency: CurrencyCode.MYR, amount: 15 },
      { ...lunch, accountId: 3, amount: 5 },
      { ...lunch, type: TransactionType.Income, currency: CurrencyCode.MYR, amount: 100 },
    ];
    expect(accountTotals(drafts, accts)).toEqual([["MYR", 5], ["USD", -5]]);
  });
});

describe("toRequest", () => {
  const t = ((key: string, options?: { defaultValue?: string }) =>
    key === "categoryNames.food" ? "餐饮" : key === "defaultTransactionName" ? "交易" : options?.defaultValue ?? key) as unknown as TFunction;

  it("keeps the note and drops UI-only fields", () => {
    const request = toRequest({ ...blankDraft(categories, accounts, CurrencyCode.USD), categoryId: 1, description: "  Lunch  " }, categories, t);
    expect(request.description).toBe("Lunch");
    expect(request).not.toHaveProperty("key");
    expect(request).not.toHaveProperty("confidence");
  });

  it("falls back to the translated category name, then the translated default", () => {
    expect(toRequest({ ...blankDraft(categories, accounts, CurrencyCode.USD), categoryId: 1, description: "" }, categories, t).description).toBe("餐饮");
    expect(toRequest({ ...blankDraft(categories, accounts, CurrencyCode.USD), categoryId: 9, description: "" }, categories, t).description).toBe(
      "Other Expenses"
    );
    expect(toRequest({ ...blankDraft(categories, accounts, CurrencyCode.USD), categoryId: 42, description: "" }, categories, t).description).toBe("交易");
  });
});
