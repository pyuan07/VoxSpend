import type { CurrencyCodeType } from './currency';
import type { TransactionType } from './transaction';

export type RecurrencePattern = 'Daily' | 'Weekly' | 'Monthly' | 'Quarterly' | 'Annually';

export const RECURRENCE_PATTERNS: readonly RecurrencePattern[] = [
  'Daily',
  'Weekly',
  'Monthly',
  'Quarterly',
  'Annually',
];

export type RecurringTransactionStatus = 'Active' | 'Paused' | 'Expired' | 'Cancelled' | 'Completed';

export type ExecutionStatus = 'Pending' | 'Approved' | 'Executed' | 'Cancelled' | 'Failed';

export interface RecurringTransaction {
  id: number;
  name: string;
  description: string;
  amount: number;
  currency: CurrencyCodeType;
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
  endDate?: string | null;
  /** IANA time zone the schedule runs in */
  timeZoneId: string;
  requiresApproval: boolean;
  status: RecurringTransactionStatus;
  lastExecutedDate?: string | null;
  nextExecutionDate?: string | null;
  executionCount: number;
  notes?: string | null;
  createdAt: string;
  updatedAt: string;
}

interface RecurringTransactionRequestBase {
  name: string;
  description?: string;
  amount: number;
  currency: CurrencyCodeType;
  type: TransactionType;
  categoryId: number;
  accountId: number;
  pattern: RecurrencePattern;
  recurrenceInterval: number;
  /** ISO date-time with the user's offset; the end day is inclusive */
  endDate?: string | null;
  /** IANA time zone of the browser, e.g. "Asia/Kuala_Lumpur" */
  timeZoneId: string;
  requiresApproval: boolean;
  notes?: string;
}

export interface CreateRecurringTransactionRequest extends RecurringTransactionRequestBase {
  /** ISO date-time of local midnight on the first day, with the user's offset */
  startDate: string;
  isEnabled: boolean;
}

export type UpdateRecurringTransactionRequest = RecurringTransactionRequestBase;

export interface RecurringTransactionExecution {
  id: number;
  recurringTransactionId: number;
  transactionId?: number | null;
  scheduledDate: string;
  executedDate?: string | null;
  status: ExecutionStatus;
  executedAmount?: number | null;
  notes?: string | null;
  statusReason?: string | null;
  createdAt: string;
  updatedAt: string;
  recurringTransaction?: RecurringTransaction;
}

export interface ApproveExecutionRequest {
  modifiedAmount?: number;
  notes?: string;
}

export interface RejectExecutionRequest {
  reason: string;
  pauseRecurringTransaction?: boolean;
}
