import apiClient from './apiClient';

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


class TransferService {
  async executeTransfer(request: TransferRequest): Promise<TransferResult> {
    const response = await apiClient.post<TransferResult>('/transfer/execute', request);
    return response.data;
  }
}

const transferService = new TransferService();
export default transferService;
