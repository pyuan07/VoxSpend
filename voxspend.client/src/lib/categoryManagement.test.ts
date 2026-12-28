import { describe, expect, it } from "vitest";
import { Category, TransactionType } from "@/types";
import {
  categorySections,
  iconTileStyle,
  isDuplicateName,
  mostUsedFirst,
  moveTargets,
  suggestedMoveTarget,
  usageCount,
} from "./categoryManagement";

const category = (id: number, name: string, overrides: Partial<Category> = {}): Category => ({
  id,
  name,
  description: "",
  icon: "utensils",
  color: "#3B82F6",
  symbol: "",
  type: TransactionType.Expense,
  isSystem: false,
  transactionCount: 0,
  ...overrides,
});

const food = category(101, "Food & Dining", { isSystem: true, description: "Restaurants and groceries" });
const other = category(199, "Other Expenses", { isSystem: true });
const salary = category(201, "Salary", { isSystem: true, type: TransactionType.Income });
const coffee = category(1, "Coffee", { description: "Cafés, bubble tea", transactionCount: 3 });
const pets = category(2, "Pets", { recurringTransactionCount: 1 });
const all = [food, other, salary, coffee, pets];

/** Stands in for the translated name: built-ins get a prefix so sorting and search see the shown name. */
const shown = (c: Category) => (c.isSystem ? `~${c.name}` : c.name);

describe("mostUsedFirst", () => {
  it("puts used categories first and keeps the order of the rest", () => {
    expect(mostUsedFirst([food, other, pets, coffee]).map((c) => c.id)).toEqual([coffee.id, pets.id, food.id, other.id]);
  });
});

describe("categorySections", () => {
  it("splits one type into the user's own and built-in categories, sorted by the shown name", () => {
    const { own, builtIn } = categorySections(all, TransactionType.Expense, "", shown);
    expect(own.map((c) => c.id)).toEqual([coffee.id, pets.id]);
    expect(builtIn.map((c) => c.id)).toEqual([food.id, other.id]);
  });

  it("lists income categories on the income tab only", () => {
    const { own, builtIn } = categorySections(all, TransactionType.Income, "", shown);
    expect(own).toEqual([]);
    expect(builtIn).toEqual([salary]);
  });

  it("searches the shown name, the stored name and the description, ignoring case and spaces", () => {
    expect(categorySections(all, TransactionType.Expense, "  BUBBLE ", shown).own).toEqual([coffee]);
    expect(categorySections(all, TransactionType.Expense, "grocer", shown).builtIn).toEqual([food]);
    expect(categorySections(all, TransactionType.Expense, "~other", shown).builtIn).toEqual([other]);
    expect(categorySections(all, TransactionType.Expense, "nothing like this", shown)).toEqual({ own: [], builtIn: [] });
  });
});

describe("moving a deleted category's records", () => {
  it("offers other categories of the same type, own first", () => {
    expect(moveTargets(all, coffee, shown).map((c) => c.id)).toEqual([pets.id, food.id, other.id]);
  });

  it("suggests the built-in Other category of that type", () => {
    expect(suggestedMoveTarget(moveTargets(all, coffee, shown))).toBe(other);
  });

  it("falls back to the first target, or nothing", () => {
    expect(suggestedMoveTarget([pets, food])).toBe(pets);
    expect(suggestedMoveTarget([])).toBeUndefined();
  });
});

describe("usageCount", () => {
  it("adds transactions, recurring rules, and budgets", () => {
    expect(usageCount(coffee)).toBe(3);
    expect(usageCount(pets)).toBe(1);
    expect(usageCount(category(3, "Groceries", { budgetCount: 2 }))).toBe(2);
    expect(usageCount({ transactionCount: 0, budgetCount: 2 })).toBe(2);
    expect(usageCount({ transactionCount: 2, recurringTransactionCount: 4, budgetCount: 1 })).toBe(7);
  });
});

describe("isDuplicateName", () => {
  it("matches the user's own names, ignoring case and spaces", () => {
    expect(isDuplicateName(all, " coffee ")).toBe(true);
    expect(isDuplicateName(all, "Tea")).toBe(false);
  });

  it("ignores the category being edited, built-ins and empty names", () => {
    expect(isDuplicateName(all, "Coffee", coffee.id)).toBe(false);
    expect(isDuplicateName(all, "Salary")).toBe(false);
    expect(isDuplicateName(all, "  ")).toBe(false);
  });
});

describe("iconTileStyle", () => {
  it("tints six- and three-digit hex colours", () => {
    expect(iconTileStyle("#3B82F6")).toEqual({ backgroundColor: "#3B82F626", color: "#3B82F6" });
    expect(iconTileStyle("#abc")).toEqual({ backgroundColor: "#aabbcc26", color: "#aabbcc" });
  });

  it("leaves anything else to the theme", () => {
    expect(iconTileStyle("")).toBeUndefined();
    expect(iconTileStyle(null)).toBeUndefined();
    expect(iconTileStyle("red")).toBeUndefined();
  });
});
