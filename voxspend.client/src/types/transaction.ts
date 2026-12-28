import type { Tag } from './category';
import type { CurrencyCodeType } from './currency';

export enum TransactionType {
  Expense = 0,
  Income = 1,
  TransferOut = 2,
  TransferIn = 3,
}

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

  originalVoiceText?: string;
  processedText?: string;
  voiceProvider?: string;
  isVoiceGenerated?: boolean;

  merchantName?: string;
  location?: string;

  transferPairId?: string;
  exchangeRate?: number;
  originalAmount?: number;
  originalCurrency?: string;

  createdAt: string;
  updatedAt: string;
}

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

  originalCurrency?: CurrencyCodeType;
  originalAmount?: number;
  exchangeRate?: number;
}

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

  originalCurrency?: CurrencyCodeType;
  originalAmount?: number;
  exchangeRate?: number;
}

export interface TransactionFilter {
  startDate?: string;
  endDate?: string;
  categoryId?: number;
  categoryIds?: number[];
  type?: TransactionType;
  accountId?: number;
  tagId?: number;
  currency?: string;
  minAmount?: number;
  maxAmount?: number;
  searchTerm?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDescending?: boolean;
}

export interface TransactionSummary {
  totalAmount: number;
  items: {
    id: number | string;
    name: string;
    amount: number;
    percentage: number;
  }[];
}

export interface ExtractedTransaction {
  amount: number;
  description: string;
  suggestedCategoryId?: number;
  suggestedCategoryName?: string;
  transactionDate?: string;
  location?: string;
}
