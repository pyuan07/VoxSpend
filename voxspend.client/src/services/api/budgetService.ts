import apiClient from "./apiClient";

/** A monthly spending limit for one expense category, in the user's default currency. */
export interface Budget {
  id: number;
  categoryId: number;
  categoryName?: string | null;
  categoryIcon?: string | null;
  categoryColor?: string | null;
  amount: number;
  notes?: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface SaveBudgetRequest {
  categoryId: number;
  amount: number;
  notes?: string;
}

/** ok below 80% of the limit, warning from 80%, exceeded from 100%. */
export type BudgetState = "ok" | "warning" | "exceeded";

export interface BudgetStatusItem {
  budgetId: number;
  categoryId: number;
  categoryName?: string | null;
  categoryIcon?: string | null;
  categoryColor?: string | null;
  limit: number;
  spent: number;
  /** Negative when the budget is exceeded. */
  remaining: number;
  percent: number;
  state: BudgetState;
}

export interface BudgetStatus {
  year: number;
  month: number;
  timeZone: string;
  currency: string;
  warningCount: number;
  exceededCount: number;
  items: BudgetStatusItem[];
}

/** The browser's IANA time zone, so month boundaries match what the user sees. */
const localTimeZone = (): string | undefined => {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
  } catch {
    return undefined;
  }
};

export const budgetService = {
  async getBudgets(): Promise<Budget[]> {
    const response = await apiClient.get<Budget[]>("/budgets");
    return response.data ?? [];
  },

  async getStatus(year: number, month: number): Promise<BudgetStatus> {
    const response = await apiClient.get<BudgetStatus>("/budgets/status", {
      params: { year, month, timeZone: localTimeZone() },
    });
    return response.data;
  },

  async createBudget(request: SaveBudgetRequest): Promise<Budget> {
    const response = await apiClient.post<Budget>("/budgets", request);
    return response.data;
  },

  async updateBudget(id: number, request: SaveBudgetRequest): Promise<Budget> {
    const response = await apiClient.put<Budget>(`/budgets/${id}`, request);
    return response.data;
  },

  async deleteBudget(id: number): Promise<void> {
    await apiClient.delete(`/budgets/${id}`);
  },
};
