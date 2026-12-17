import type { CurrencyCodeType } from './currency';

export enum AccountType {
  Checking = 0,
  Savings = 1,
  CreditCard = 2,
  Cash = 3,
  Investment = 4,
  Loan = 5,
  Other = 6,
}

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
  /** Has transactions, so the currency can no longer change. */
  currencyLocked?: boolean;
}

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

export interface UpdateAccountRequest {
  name: string;
  description?: string;
  type: AccountType;
  /** Only when the user corrected it; left out, the stored balance stays. */
  balance?: number;
  currency: CurrencyCodeType;
  icon: string;
  color: string;
  isActive: boolean;
  isDefault: boolean;
}
