// =================================================================
// Type definitions for the application
// This file defines all the core types used throughout the application
// =================================================================

// ==================== Common Types ====================
/**
 * Standard API response wrapper
 */
export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  errorCode?: string;
  timestamp?: string;
  data?: T;
}

/**
 * Pagination metadata matching backend PaginationMetadata
 */
export interface PaginationMetadata {
  currentPage: number;
  totalPages: number;
  pageSize: number;
  totalCount: number;
  hasNext: boolean;
  hasPrevious: boolean;
}

/**
 * Standard paginated response structure
 */
export interface PagedResponse<T> {
  items: T[];
  pagination: PaginationMetadata;
}

// ==================== User Types ====================
/**
 * User entity matching UserDto
 */
export interface User {
  id: string;
  email: string;
  username: string;
  isEmailVerified: boolean;
  defaultCurrency: string;
  defaultLanguage: string;
  lastLogin?: string;
  createdAt: string;
  firstName?: string;
  lastName?: string;
  profileImageUrl?: string;
}

/**
 * Login request matching LoginUserDto
 */
export interface LoginRequest {
  email: string;
  password: string;
  rememberMe?: boolean;
}

/**
 * Registration request matching RegisterUserDto
 */
export interface RegisterRequest {
  email: string;
  username: string;
  password: string;
  confirmPassword: string;
  defaultCurrency?: string;
}

/**
 * Update user profile matching UpdateUserDto
 */
export interface UpdateUserRequest {
  username: string;
  defaultCurrency: string;
}

/**
 * Change password request matching ChangePasswordDto
 */
export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

/**
 * Forgot password request
 */
export interface ForgotPasswordRequest {
  email: string;
}

/**
 * Reset password request
 */
export interface ResetPasswordRequest {
  email: string;
  token: string;
  newPassword: string;
  confirmPassword: string;
}

/**
 * Refresh token request
 */
export interface RefreshTokenRequest {
  refreshToken: string;
}

// ==================== Auth Types ====================
/**
 * Authentication response
 */
export interface AuthResponse {
  token: string;
  refreshToken: string;
  user: User;
}

/**
 * Auth state for managing authentication in the application
 */
export interface AuthState {
  user: User | null;
  token: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  error: string | null;
}

// ==================== Category Types ====================
/**
 * Category entity matching CategoryDto
 */
export interface Category {
  id: number;
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
  isSystem: boolean;
  transactionCount: number;
}

/**
 * Create category request matching CreateCategoryDto
 */
export interface CreateCategoryRequest {
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
}

/**
 * Update category request matching UpdateCategoryDto
 */
export interface UpdateCategoryRequest {
  name: string;
  description: string;
  icon: string;
  color: string;
  symbol: string;
  type: TransactionType;
}

// ==================== Tag Types ====================
/**
 * Tag entity matching TagDto
 */
export interface Tag {
  id: number;
  name: string;
  description?: string;
  color: string;
  createdAt: string;
  updatedAt: string;
}

/**
 * Create tag request matching CreateTagDto
 */
export interface CreateTagRequest {
  name: string;
  description?: string;
  color?: string;
}

/**
 * Update tag request matching UpdateTagDto
 */
export interface UpdateTagRequest {
  name: string;
  description?: string;
  color: string;
}

/**
 * Tag suggestion for autocomplete matching TagSuggestionDto
 */
export interface TagSuggestion {
  id: number;
  name: string;
  color: string;
  usageCount: number;
}

// ==================== Transaction Types ====================
/**
 * Transaction types enum matching TransactionType enum
 */
export enum TransactionType {
  Expense = 0,
  Income = 1,
}

// Re-export currency types from dedicated currency module
export { CurrencyCode, type CurrencyCodeType, type CurrencyInfo } from './currency';
export { getCurrencyInfo, getCurrencySymbol, getCurrencyName, getCurrencyDecimalPlaces, isValidCurrencyCode, getAllCurrencies, getCommonCurrencies } from './currency';

/**
 * Transaction entity matching TransactionDto
 */
export interface Transaction {
  id: number;
  description: string;
  amount: number;
  currency: string;
  transactionDate: string;
  type: TransactionType;
  categoryId: number;
  categoryName: string;
  categoryIcon: string;
  categoryColor: string;
  categorySymbol: string;
  notes?: string;
  tags?: Tag[];
  createdAt: string;
  updatedAt: string;
}

/**
 * Create transaction request matching CreateTransactionDto
 */
export interface CreateTransactionRequest {
  description: string;
  amount: number;
  currency: CurrencyCodeType;
  transactionDate: string;
  type: TransactionType;
  categoryId: number;
  notes?: string;
  tagIds?: number[];
}

/**
 * Update transaction request matching UpdateTransactionDto
 */
export interface UpdateTransactionRequest {
  description: string;
  amount: number;
  currency: CurrencyCodeType;
  transactionDate: string;
  type: TransactionType;
  categoryId: number;
  notes?: string;
  tagIds?: number[];
}

/**
 * Transaction filter matching TransactionFilterDto
 */
export interface TransactionFilter {
  startDate?: string;
  endDate?: string;
  categoryId?: number;
  categoryIds?: number[];
  type?: TransactionType;
  currency?: string;
  minAmount?: number;
  maxAmount?: number;
  searchTerm?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDescending?: boolean;
}

/**
 * Transaction summary for reporting
 */
export interface TransactionSummary {
  totalAmount: number;
  items: {
    id: number | string;
    name: string;
    amount: number;
    percentage: number;
  }[];
}

/**
 * Extracted transaction from receipts or other sources
 */
export interface ExtractedTransaction {
  amount: number;
  description: string;
  suggestedCategoryId?: number;
  suggestedCategoryName?: string;
  transactionDate?: string;
  location?: string;
}
