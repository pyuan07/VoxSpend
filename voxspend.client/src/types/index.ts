// =================================================================
// Type definitions for the application
// This file defines all the core types used throughout the application
// =================================================================

import type { CurrencyCodeType } from './currency';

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
  page: number;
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
  TransferOut = 2,
  TransferIn = 3,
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
  accountId: number;
  accountName?: string;
  notes?: string;
  tags?: Tag[];
  
  // Voice Processing Fields
  originalVoiceText?: string;
  processedText?: string;
  voiceProvider?: string;
  isVoiceGenerated?: boolean;
  
  // Enhanced transaction fields
  merchantName?: string;
  location?: string;
  
  // Transfer fields
  transferPairId?: string;
  exchangeRate?: number;
  originalAmount?: number;
  originalCurrency?: string;
  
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
  accountId: number;
  notes?: string;
  tagIds?: number[];
  
  // Cross-currency transaction fields
  originalCurrency?: CurrencyCodeType;
  originalAmount?: number;
  exchangeRate?: number;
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
  accountId: number;
  notes?: string;
  tagIds?: number[];
  
  // Cross-currency transaction fields  
  originalCurrency?: CurrencyCodeType;
  originalAmount?: number;
  exchangeRate?: number;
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

// ==================== Account Types ====================
/**
 * Account types enum matching AccountType enum
 */
export enum AccountType {
  Checking = 0,
  Savings = 1,
  CreditCard = 2,
  Cash = 3,
  Investment = 4,
  Loan = 5,
  Other = 6,
}

/**
 * Account entity matching AccountDto
 */
export interface Account {
  id: number;
  name: string;
  description?: string;
  type: AccountType;
  balance: number;
  currency: string;
  icon: string;
  color: string;
  isActive: boolean;
  isDefault: boolean;
  createdAt: string;
  updatedAt: string;
}

/**
 * Create account request matching CreateAccountDto
 */
export interface CreateAccountRequest {
  name: string;
  description?: string;
  type: AccountType;
  balance?: number;
  currency: CurrencyCodeType;
  icon?: string;
  color?: string;
  isDefault?: boolean;
}

/**
 * Update account request matching UpdateAccountDto
 */
export interface UpdateAccountRequest {
  name: string;
  description?: string;
  type: AccountType;
  balance: number;
  currency: CurrencyCodeType;
  icon: string;
  color: string;
  isActive: boolean;
  isDefault: boolean;
}

/**
 * Account with transaction statistics matching AccountWithStatsDto
 */
export interface AccountWithStats extends Account {
  transactionCount: number;
  totalIncome: number;
  totalExpenses: number;
  lastTransactionDate?: string;
}

/**
 * Update balance request
 */
export interface UpdateBalanceRequest {
  balance: number;
}

// ==================== Recurring Transaction Types ====================
/**
 * Recurrence pattern enum matching RecurrencePattern
 */
export enum RecurrencePattern {
  Custom = 0,
  Monthly = 1,
  Quarterly = 3,
  SemiAnnually = 6,
  Annually = 12,
}

/**
 * Recurring transaction status enum matching RecurringTransactionStatus
 */
export enum RecurringTransactionStatus {
  Active = 0,
  Paused = 1,
  Expired = 2,
  Cancelled = 3,
  Completed = 4,
}

/**
 * Execution status enum matching ExecutionStatus
 */
export enum ExecutionStatus {
  Pending = 0,
  Approved = 1,
  Executed = 2,
  Failed = 3,
  Cancelled = 4,
  Skipped = 5,
}

/**
 * Recurring transaction entity matching RecurringTransactionDto
 */
export interface RecurringTransaction {
  id: number;
  userId: string;
  name: string;
  description: string;
  amount: number;
  currency: string;
  type: TransactionType;
  categoryId: number;
  categoryName?: string;
  categoryIcon: string;
  categoryColor: string;
  categorySymbol: string;
  accountId: number;
  accountName?: string;
  pattern: RecurrencePattern;
  recurrenceInterval: number;
  startDate: string;
  endDate?: string;
  maxOccurrences?: number;
  requiresApproval: boolean;
  daysBeforeNotification: number;
  status: RecurringTransactionStatus;
  lastExecutedDate?: string;
  nextExecutionDate?: string;
  executionCount: number;
  notes?: string;
  createdAt: string;
  updatedAt: string;
}

/**
 * Create recurring transaction request matching CreateRecurringTransactionDto
 */
export interface CreateRecurringTransactionRequest {
  name: string;
  description: string;
  amount: number;
  currency: CurrencyCodeType;
  type: TransactionType;
  categoryId: number;
  accountId: number;
  pattern: RecurrencePattern;
  recurrenceInterval?: number;
  startDate: string;
  endDate?: string;
  maxOccurrences?: number;
  requiresApproval?: boolean;
  daysBeforeNotification?: number;
  notes?: string;
}

/**
 * Update recurring transaction request matching UpdateRecurringTransactionDto
 */
export interface UpdateRecurringTransactionRequest {
  name: string;
  description: string;
  amount: number;
  currency: CurrencyCodeType;
  type: TransactionType;
  categoryId: number;
  accountId: number;
  pattern: RecurrencePattern;
  recurrenceInterval: number;
  endDate?: string;
  maxOccurrences?: number;
  requiresApproval: boolean;
  daysBeforeNotification: number;
  status: RecurringTransactionStatus;
  notes?: string;
}

/**
 * Recurring transaction filter matching RecurringTransactionFilterDto
 */
export interface RecurringTransactionFilter {
  status?: RecurringTransactionStatus;
  type?: TransactionType;
  categoryId?: number;
  accountId?: number;
  pattern?: RecurrencePattern;
  startDate?: string;
  endDate?: string;
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
}

/**
 * Recurring transaction execution entity matching RecurringTransactionExecutionDto
 */
export interface RecurringTransactionExecution {
  id: number;
  recurringTransactionId: number;
  transactionId?: number;
  scheduledDate: string;
  executedDate?: string;
  status: ExecutionStatus;
  executedAmount?: number;
  notes?: string;
  statusReason?: string;
  processedByUserId?: string;
  createdAt: string;
  updatedAt: string;
  recurringTransaction?: RecurringTransaction;
  transaction?: Transaction;
}

/**
 * Approve execution request matching ApproveExecutionDto
 */
export interface ApproveExecutionRequest {
  modifiedAmount?: number;
  notes?: string;
  executeImmediately?: boolean;
}

/**
 * Reject execution request matching RejectExecutionDto
 */
export interface RejectExecutionRequest {
  reason: string;
  pauseRecurringTransaction?: boolean;
}

/**
 * Bulk execution action request matching BulkExecutionActionDto
 */
export interface BulkExecutionActionRequest {
  executionIds: number[];
  action: BulkExecutionAction;
  reason?: string;
}

/**
 * Bulk execution action enum matching BulkExecutionAction
 */
export enum BulkExecutionAction {
  Approve = 'Approve',
  Reject = 'Reject',
  Cancel = 'Cancel',
  Execute = 'Execute',
}

/**
 * Execution summary matching ExecutionSummaryDto
 */
export interface ExecutionSummary {
  recurringTransactionId: number;
  totalExecutions: number;
  successfulExecutions: number;
  failedExecutions: number;
  pendingExecutions: number;
  totalAmount: number;
  averageAmount: number;
  nextScheduledDate?: string;
  lastExecutionDate?: string;
}

