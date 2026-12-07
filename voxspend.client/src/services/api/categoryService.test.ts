import { beforeEach, describe, expect, it, vi } from "vitest";
import { TransactionType } from "@/types";

const get = vi.fn();
const post = vi.fn();
const put = vi.fn();
const del = vi.fn();

vi.mock("./apiClient", () => ({
  default: {
    get: (...args: unknown[]) => get(...args),
    post: (...args: unknown[]) => post(...args),
    put: (...args: unknown[]) => put(...args),
    delete: (...args: unknown[]) => del(...args),
  },
}));

const { default: categoryService } = await import("./categoryService");

describe("categoryService", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("fetches all categories", async () => {
    const items = [{ id: 1, name: "Coffee" }];
    get.mockResolvedValueOnce({ data: items });

    await expect(categoryService.getCategories()).resolves.toEqual(items);
    expect(get).toHaveBeenCalledWith("/categories");
  });

  it("fetches a category by id", async () => {
    const item = { id: 7, name: "Pets" };
    get.mockResolvedValueOnce({ data: item });

    await expect(categoryService.getCategoryById(7)).resolves.toEqual(item);
    expect(get).toHaveBeenCalledWith("/categories/7");
  });

  it("creates a category", async () => {
    const req = {
      name: "Books",
      description: "Reading",
      icon: "book",
      color: "#112233",
      symbol: "",
      type: TransactionType.Expense,
    };
    const created = { id: 9, ...req };
    post.mockResolvedValueOnce({ data: created });

    await expect(categoryService.createCategory(req)).resolves.toEqual(created);
    expect(post).toHaveBeenCalledWith("/categories", req);
  });

  it("updates a category", async () => {
    const req = {
      name: "Books & Notes",
      description: "Reading",
      icon: "book",
      color: "#112233",
      symbol: "",
      type: TransactionType.Expense,
    };
    const updated = { id: 9, ...req };
    put.mockResolvedValueOnce({ data: updated });

    await expect(categoryService.updateCategory(9, req)).resolves.toEqual(updated);
    expect(put).toHaveBeenCalledWith("/categories/9", req);
  });

  it("deletes an unused category without moveTo", async () => {
    del.mockResolvedValueOnce({ data: undefined });

    await categoryService.deleteCategory(9);
    expect(del).toHaveBeenCalledWith("/categories/9", undefined);
  });

  it("deletes a used category with moveTo query param", async () => {
    del.mockResolvedValueOnce({ data: undefined });

    await categoryService.deleteCategory(9, 101);
    expect(del).toHaveBeenCalledWith("/categories/9", { params: { moveTo: 101 } });
  });
});
