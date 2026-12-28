import type { TransactionType } from './transaction';

export interface Category {
  id: number;
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
  isSystem: boolean;
  /** The signed-in user's transactions in this category (from the category list). */
  transactionCount: number;
  /** The signed-in user's recurring rules in this category (from the category list). */
  recurringTransactionCount?: number;
  /** The signed-in user's budgets in this category (from the category list). */
  budgetCount?: number;
  /** Expense/income can't change any more: something already uses the category. */
  typeLocked?: boolean;
}

export interface CreateCategoryRequest {
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
}

export interface UpdateCategoryRequest {
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
}

export interface Tag {
  id: number;
  name: string;
  description?: string;
  color: string;
  createdAt: string;
  updatedAt: string;
  /** Transactions with this tag; only the tag list has it. */
  transactionCount?: number;
}

export interface CreateTagRequest {
  name: string;
  description?: string;
  color?: string;
}

export interface UpdateTagRequest {
  name: string;
  description?: string;
  color: string;
}

export interface TagSuggestion {
  id: number;
  name: string;
  color: string;
  usageCount: number;
}
