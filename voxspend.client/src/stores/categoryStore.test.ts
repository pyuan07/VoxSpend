import { beforeEach, describe, expect, it, vi } from "vitest";
import { Category, TransactionType } from "@/types";

const getCategories = vi.fn();
const deleteCategory = vi.fn();
vi.mock("../services/api/categoryService", () => ({
  default: {
    getCategories: (...args: unknown[]) => getCategories(...args),
    deleteCategory: (...args: unknown[]) => deleteCategory(...args),
  },
}));

const { useCategoryStore } = await import("./categoryStore");

const category = (id: number, transactionCount = 0): Category => ({
  id,
  name: `Category ${id}`,
  description: "",
  icon: "utensils",
  color: "#3B82F6",
  symbol: "",
  type: TransactionType.Expense,
  isSystem: false,
  transactionCount,
});

const state = () => useCategoryStore.getState();

describe("category store", () => {
  beforeEach(() => {
    getCategories.mockReset();
    deleteCategory.mockReset();
    useCategoryStore.setState({ categories: [], filteredCategories: [], isInitialized: false, isLoading: false, error: null });
  });

  it("loads once per session unless forced", async () => {
    getCategories.mockResolvedValue([category(1)]);
    await state().fetchCategories();
    await state().fetchCategories();
    expect(getCategories).toHaveBeenCalledTimes(1);

    getCategories.mockResolvedValue([category(1, 5)]);
    await state().fetchCategories(true);
    expect(getCategories).toHaveBeenCalledTimes(2);
    expect(state().categories[0].transactionCount).toBe(5);
  });

  it("deletes with a move target and drops the category from both lists", async () => {
    useCategoryStore.setState({ categories: [category(1), category(2)], filteredCategories: [category(1), category(2)] });
    deleteCategory.mockResolvedValue(undefined);

    await state().deleteCategory(1, 2);

    expect(deleteCategory).toHaveBeenCalledWith(1, 2);
    expect(state().categories.map((c) => c.id)).toEqual([2]);
    expect(state().filteredCategories.map((c) => c.id)).toEqual([2]);
  });

  it("keeps the category and reports the error when the delete fails", async () => {
    useCategoryStore.setState({ categories: [category(1)], filteredCategories: [category(1)] });
    deleteCategory.mockRejectedValue(new Error("Category 'Category 1' is still used by transactions."));

    await expect(state().deleteCategory(1)).rejects.toThrow("still used");

    expect(deleteCategory).toHaveBeenCalledWith(1, undefined);
    expect(state().categories).toHaveLength(1);
    expect(state().error).toContain("still used");
    expect(state().isLoading).toBe(false);
  });

  it("preserves existing categories and sets error when forced refresh fails", async () => {
    const existing = [category(1, 2), category(2, 0)];
    useCategoryStore.setState({
      categories: existing,
      filteredCategories: existing,
      isInitialized: true,
      isLoading: false,
      error: null,
    });
    getCategories.mockRejectedValue(new Error("Network down"));

    await state().fetchCategories(true);

    expect(state().categories).toEqual(existing);
    expect(state().filteredCategories).toEqual(existing);
    expect(state().error).toBe("Network down");
    expect(state().isLoading).toBe(false);
  });
});
