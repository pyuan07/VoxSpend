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

/**
 * Currency codes enum
 */
export const CurrencyCode = {
  AED: { id: "AED", code: "AED", symbol: "د.إ" }, // United Arab Emirates Dirham
  AFN: { id: "AFN", code: "AFN", symbol: "؋" }, // Afghan Afghani
  ALL: { id: "ALL", code: "ALL", symbol: "L" }, // Albanian Lek
  AMD: { id: "AMD", code: "AMD", symbol: "֏" }, // Armenian Dram
  ANG: { id: "ANG", code: "ANG", symbol: "ƒ" }, // Netherlands Antillean Guilder
  AOA: { id: "AOA", code: "AOA", symbol: "Kz" }, // Angolan Kwanza
  ARS: { id: "ARS", code: "ARS", symbol: "$" }, // Argentine Peso
  AUD: { id: "AUD", code: "AUD", symbol: "A$" }, // Australian Dollar
  AWG: { id: "AWG", code: "AWG", symbol: "ƒ" }, // Aruban Florin
  AZN: { id: "AZN", code: "AZN", symbol: "₼" }, // Azerbaijani Manat
  BAM: { id: "BAM", code: "BAM", symbol: "KM" }, // Bosnia and Herzegovina Convertible Mark
  BBD: { id: "BBD", code: "BBD", symbol: "Bds$" }, // Barbadian Dollar
  BDT: { id: "BDT", code: "BDT", symbol: "৳" }, // Bangladeshi Taka
  BGN: { id: "BGN", code: "BGN", symbol: "лв" }, // Bulgarian Lev
  BHD: { id: "BHD", code: "BHD", symbol: ".د.ب" }, // Bahraini Dinar
  BIF: { id: "BIF", code: "BIF", symbol: "FBu" }, // Burundian Franc
  BMD: { id: "BMD", code: "BMD", symbol: "BD$" }, // Bermudian Dollar
  BND: { id: "BND", code: "BND", symbol: "B$" }, // Brunei Dollar
  BOB: { id: "BOB", code: "BOB", symbol: "Bs." }, // Bolivian Boliviano
  BRL: { id: "BRL", code: "BRL", symbol: "R$" }, // Brazilian Real
  BSD: { id: "BSD", code: "BSD", symbol: "B$" }, // Bahamian Dollar
  BTN: { id: "BTN", code: "BTN", symbol: "Nu." }, // Bhutanese Ngultrum
  BWP: { id: "BWP", code: "BWP", symbol: "P" }, // Botswana Pula
  BYN: { id: "BYN", code: "BYN", symbol: "Br" }, // Belarusian Ruble
  BZD: { id: "BZD", code: "BZD", symbol: "BZ$" }, // Belize Dollar
  CAD: { id: "CAD", code: "CAD", symbol: "C$" }, // Canadian Dollar
  CHF: { id: "CHF", code: "CHF", symbol: "CHF" }, // Swiss Franc
  CNY: { id: "CNY", code: "CNY", symbol: "¥" }, // Chinese Yuan
  EUR: { id: "EUR", code: "EUR", symbol: "€" }, // Euro
  GBP: { id: "GBP", code: "GBP", symbol: "£" }, // British Pound Sterling
  HKD: { id: "HKD", code: "HKD", symbol: "HK$" }, // Hong Kong Dollar
  INR: { id: "INR", code: "INR", symbol: "₹" }, // Indian Rupee
  JPY: { id: "JPY", code: "JPY", symbol: "¥" }, // Japanese Yen
  KRW: { id: "KRW", code: "KRW", symbol: "₩" }, // South Korean Won
  MYR: { id: "MYR", code: "MYR", symbol: "RM" }, // Malaysian Ringgit
  NOK: { id: "NOK", code: "NOK", symbol: "kr" }, // Norwegian Krone
  NZD: { id: "NZD", code: "NZD", symbol: "NZ$" }, // New Zealand Dollar
  PHP: { id: "PHP", code: "PHP", symbol: "₱" }, // Philippine Peso
  RUB: { id: "RUB", code: "RUB", symbol: "₽" }, // Russian Ruble
  SAR: { id: "SAR", code: "SAR", symbol: "ر.س" }, // Saudi Riyal
  SEK: { id: "SEK", code: "SEK", symbol: "kr" }, // Swedish Krona
  SGD: { id: "SGD", code: "SGD", symbol: "S$" }, // Singapore Dollar
  THB: { id: "THB", code: "THB", symbol: "฿" }, // Thai Baht
  TRY: { id: "TRY", code: "TRY", symbol: "₺" }, // Turkish Lira
  TWD: { id: "TWD", code: "TWD", symbol: "NT$" }, // New Taiwan Dollar
  USD: { id: "USD", code: "USD", symbol: "$" }, // United States Dollar
  VND: { id: "VND", code: "VND", symbol: "₫" }, // Vietnamese Đồng
  ZAR: { id: "ZAR", code: "ZAR", symbol: "R" } // South African Rand
} as const;

type CurrencyCodeType = keyof typeof CurrencyCode;

export type { CurrencyCodeType };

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
