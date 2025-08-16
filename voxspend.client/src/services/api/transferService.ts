import apiClient from './apiClient';

// New simplified interface for the two-step flow
export interface SimpleTransferRequest {
  fromAccountId: number;
  toAccountId: number;
  amount: number;
  exchangeRate?: number; // Required if cross-currency, from Currency API
  description?: string;
}

export interface SimpleTransferResult {
  success: boolean;
  message: string;
  transferRecordId?: number;
  amountTransferred: number;
  convertedAmount: number;
  fromCurrency: string;
  toCurrency: string;
  exchangeRateUsed?: number;
}

// Legacy interfaces (for backward compatibility during transition)
export interface TransferRequest {
  fromAccountId: number;
  toAccountId: number;
  amount?: number; // For amount-based transfers
  customExchangeRate?: number;
  description?: string;
  transferType?: string;
  transferBalance?: boolean; // For delete operations
  transferTransactions?: boolean; // For delete operations
}

export interface TransferResult {
  success: boolean;
  message: string;
  transferRecordId?: number;
  transactionsTransferred: number;
  balanceTransferred: number;
  convertedBalance: number;
  exchangeRateUsed?: number;
  errorDetails?: string;
}

export interface TransferPreview {
  fromAccount: any; // Account type
  toAccount: any; // Account type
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

export interface TransferRecord {
  id: number;
  fromAccountId: number;
  toAccountId: number;
  fromAmount: number;
  fromCurrency: string;
  toAmount: number;
  toCurrency: string;
  exchangeRate?: number;
  transactionCount: number;
  transferType: string;
  description?: string;
  createdAt: string;
  fromAccount: any;
  toAccount: any;
}

class TransferService {
  // NEW: Simplified transfer execution using the two-step flow
  async executeTransfer(request: SimpleTransferRequest): Promise<SimpleTransferResult> {
    const response = await apiClient.post<SimpleTransferResult>('/transfer/execute', request);
    return response.data;
  }

  // DEPRECATED: Preview-based flow - use Currency API + local calculations instead
  async getTransferPreview(request: TransferRequest): Promise<TransferPreview> {
    console.warn('getTransferPreview is deprecated. Use Currency API + local calculations instead.');
    const response = await apiClient.post<TransferPreview>('/transfer/preview', request);
    return response.data;
  }

  // DEPRECATED: Legacy transfer method - use simplified executeTransfer instead
  async executeLegacyTransfer(request: TransferRequest): Promise<TransferResult> {
    console.warn('executeLegacyTransfer is deprecated. Use simplified executeTransfer instead.');
    const response = await apiClient.post<TransferResult>('/transfer/execute', request);
    return response.data;
  }


  async getTransferHistory(page = 1, pageSize = 50): Promise<TransferRecord[]> {
    const response = await apiClient.get<TransferRecord[]>(
      `/transfer/history?page=${page}&pageSize=${pageSize}`
    );
    return response.data;
  }

  // MOVED: Exchange rate methods moved to CurrencyService for better separation
  // Use currencyService.getExchangeRate() and currencyService.updateExchangeRates() instead
}

const transferService = new TransferService();
export default transferService;