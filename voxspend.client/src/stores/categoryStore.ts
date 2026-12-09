// src/stores/categoryStore.ts
import { create } from "zustand";
import categoryService from "../services/api/categoryService";
import { Category, CreateCategoryRequest, UpdateCategoryRequest } from "../types";

interface CategoryStore {
  categories: Category[];
  filteredCategories: Category[];
  isLoading: boolean;
  error: string | null;
  isInitialized: boolean;

  /** Loads the list once per session; `force` reloads it (fresh usage counts for the Categories page). */
  fetchCategories: (force?: boolean) => Promise<void>;
  createCategory: (data: CreateCategoryRequest) => Promise<Category>;
  updateCategory: (id: number, data: UpdateCategoryRequest) => Promise<Category>;
  /** `moveTo` moves its transactions, recurring rules and budgets to that category first. */
  deleteCategory: (id: number, moveTo?: number) => Promise<void>;
  filterByType: (type?: number) => void;
  clearError: () => void;
}

export const useCategoryStore = create<CategoryStore>((set, get) => ({
  categories: [],
  filteredCategories: [],
  isLoading: false,
  error: null,
  isInitialized: false,

  fetchCategories: async (force = false) => {
    // If categories are already fetched and available, don't fetch again
    const { categories, isInitialized, isLoading } = get();
    if (!force && isInitialized && categories.length > 0 && !isLoading) {
      return;
    }

    set({ isLoading: true, error: null });
    try {
      const categories = await categoryService.getCategories();
      set({ 
        categories, 
        filteredCategories: categories, 
        isLoading: false,
        isInitialized: true 
      });
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: error instanceof Error ? error.message : "Failed to load categories",
      });
    }
  },

  createCategory: async (data) => {
    set({ isLoading: true, error: null });
    try {
      const category = await categoryService.createCategory(data);
      set((state) => ({
        categories: [...state.categories, category],
        filteredCategories: [...state.filteredCategories, category],
        isLoading: false,
      }));
      return category;
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: error instanceof Error ? error.message : "Failed to create category",
      });
      throw error;
    }
  },

  updateCategory: async (id: number, data) => {
    set({ isLoading: true, error: null });
    try {
      const category = await categoryService.updateCategory(id, data);
      set((state) => ({
        categories: state.categories.map((c) => (c.id === id ? category : c)),
        filteredCategories: state.filteredCategories.map((c) =>
          c.id === id ? category : c
        ),
        isLoading: false,
      }));
      return category;
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: error instanceof Error ? error.message : "Failed to update category",
      });
      throw error;
    }
  },

  deleteCategory: async (id: number, moveTo?: number) => {
    set({ isLoading: true, error: null });
    try {
      await categoryService.deleteCategory(id, moveTo);
      set((state) => ({
        categories: state.categories.filter((c) => c.id !== id),
        filteredCategories: state.filteredCategories.filter((c) => c.id !== id),
        isLoading: false,
      }));
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: error instanceof Error ? error.message : "Failed to delete category",
      });
      throw error;
    }
  },

  filterByType: (type?: number) => {
    const { categories } = get();
    if (type === undefined) {
      set({ filteredCategories: categories });
    } else {
      const filtered = categories.filter((category) => {
        if (category.type === undefined) return true;
        return category.type === type;
      });
      set({ filteredCategories: filtered });
    }
  },

  clearError: () => set({ error: null }),
}));
