/**
 * Frontend mapping of account types to Lucide React icons
 * This provides consistent account icons using outline Lucide icons
 */

import React from 'react';
import {
  Building2,      // Checking - bank building
  PiggyBank,      // Savings - piggy bank
  CreditCard,     // Credit Card - credit card
  Banknote,       // Cash - banknote
  TrendingUp,     // Investment - trending up
  HandCoins,      // Loan - hand coins
  Wallet,         // Other/Default - wallet
} from 'lucide-react';
import { AccountType } from '../types';

export interface AccountIconMapping {
  [key: number]: React.ComponentType<any>;
}

/**
 * Map account types to their corresponding Lucide React icons
 */
export const accountIconMap: AccountIconMapping = {
  [AccountType.Checking]: Building2,     // Bank building for checking accounts
  [AccountType.Savings]: PiggyBank,      // Piggy bank for savings
  [AccountType.CreditCard]: CreditCard,  // Credit card icon
  [AccountType.Cash]: Banknote,          // Banknote for cash
  [AccountType.Investment]: TrendingUp,  // Trending up for investments
  [AccountType.Loan]: HandCoins,         // Hand coins for loans
  [AccountType.Other]: Wallet,           // Wallet for other types
};

/**
 * Get Lucide icon component for an account type
 */
export const getAccountIcon = (accountType: AccountType): React.ComponentType<any> => {
  return accountIconMap[accountType] || Wallet; // Default to wallet if type not found
};

/**
 * Render account icon component with consistent styling
 */
export const renderAccountIcon = (
  accountType: AccountType,
  className: string = "w-4 h-4"
): React.ReactElement => {
  const IconComponent = getAccountIcon(accountType);
  
  return React.createElement(IconComponent, { 
    className,
    'aria-label': `Account type icon`
  });
};

/**
 * Get account type display name
 */
export const getAccountTypeName = (accountType: AccountType): string => {
  switch (accountType) {
    case AccountType.Checking: return 'Checking';
    case AccountType.Savings: return 'Savings';
    case AccountType.CreditCard: return 'Credit Card';
    case AccountType.Cash: return 'Cash';
    case AccountType.Investment: return 'Investment';
    case AccountType.Loan: return 'Loan';
    case AccountType.Other: return 'Other';
    default: return 'Unknown';
  }
};