import apiClient from './apiClient';
import type { Account } from '../../types';

// Main transfer interface - no more "simple" vs "complex" duplication
export interface TransferRequest {
  fromAccountId: number;
  toAccountId: number;
  amount?: number; // For amount-based transfers
  customExchangeRate?: number;
  description?: string;
  transferType?: string;
  transferBalance?: boolean; // For delete operations
  transferTransactions?: boolean; // For delete operations
  transferDate?: string; // User's intended transfer date in ISO format
}

export interface TransferResult {
  success: boolean;
  message: string;
  transactionsTransferred: number;
  balanceTransferred: number;
  convertedBalance: number;
  exchangeRateUsed?: number;
  errorDetails?: string;
}


export interface TransferPreview {
  fromAccount: Account;
  toAccount: Account;
  transactionCount: number;
  fromBalance: number;
  fromCurrency: string;
  convertedBalance: number;
  toCurrency: string;
  exchangeRate: number;
  requiresCurrencyConversion: boolean;
  isDefaultRate: boolean;
  rateLastUpdated: string;
}

export interface ExchangeRateResponse {
  fromCurrency: string;
  toCurrency: string;
  rate?: number;
  isAvailable: boolean;
  lastUpdated: string;
}

export interface TransactionDto {
  id: number;
  description: string;
  amount: number;
  currency: string;
  type: number; // TransactionType enum value
  transactionDate: string;
  categoryId: number;
  categoryName: string;
  accountId: number;
  accountName: string;
  notes?: string;
  transferPairId?: string;
  exchangeRate?: number;
  originalAmount?: number;
  createdAt: string;
  updatedAt: string;
}

export interface TransferSummary {
  transferPairId?: string;
  outgoingTransaction?: TransactionDto;
  incomingTransaction?: TransactionDto;
  transferDate: string;
  fromAmount: number;
  toAmount: number;
  fromCurrency: string;
  toCurrency: string;
  exchangeRate?: number;
  description?: string;
}

class TransferService {
  // Main transfer execution method
  async executeTransfer(request: TransferRequest): Promise<TransferResult> {
    const response = await apiClient.post<TransferResult>('/transfer/execute', request);
    return response.data;
  }

  // DEPRECATED: Preview-based flow - use Currency API + local calculations instead
  async getTransferPreview(request: TransferRequest): Promise<TransferPreview> {
    console.warn('getTransferPreview is deprecated. Use Currency API + local calculations instead.');
    const response = await apiClient.post<TransferPreview>('/transfer/preview', request);
    return response.data;
  }


  async getTransferHistory(): Promise<TransferSummary[]> {
    const response = await apiClient.get<TransferSummary[]>('/transfer/history');
    return response.data;
  }

  // MOVED: Exchange rate methods moved to CurrencyService for better separation
  // Use currencyService.getExchangeRate() and currencyService.updateExchangeRates() instead
}

const transferService = new TransferService();
export default transferService;