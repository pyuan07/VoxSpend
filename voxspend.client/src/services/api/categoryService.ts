import apiClient from "./apiClient";
import {
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest,
} from "../../types";

const categoryService = {
  /**
   * Get all categories
   * @returns Promise with categories data
   */
  getCategories: async (): Promise<Category[]> => {
    const response = await apiClient.get<Category[]>("/categories");
    return response.data;
  },

  /**
   * Get category by ID
   * @param id Category ID
   * @returns Promise with category data
   */
  getCategoryById: async (id: number): Promise<Category> => {
    const response = await apiClient.get<Category>(`/categories/${id}`);
    return response.data;
  },

  /**
   * Create a new category
   * @param category Category data to create
   * @returns Promise with created category
   */
  createCategory: async (
    category: CreateCategoryRequest
  ): Promise<Category> => {
    const response = await apiClient.post<Category>("/categories", category);
    return response.data;
  },

  /**
   * Update an existing category
   * @param id Category ID to update
   * @param category Updated category data
   * @returns Promise with updated category
   */
  updateCategory: async (
    id: number,
    category: UpdateCategoryRequest
  ): Promise<Category> => {
    const response = await apiClient.put<Category>(`/categories/${id}`,category);
    return response.data;
  },

  /**
   * Delete one of the user's categories
   * @param id Category ID to delete
   * @param moveTo Category (same type) that takes over its transactions, recurring rules and budgets;
   *   required when the category is in use
   */
  deleteCategory: async (id: number, moveTo?: number): Promise<void> => {
    await apiClient.delete(`/categories/${id}`, moveTo === undefined ? undefined : { params: { moveTo } });
  },
};

export default categoryService;
