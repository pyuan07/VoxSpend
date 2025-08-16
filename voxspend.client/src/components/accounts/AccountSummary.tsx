import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAccountStore } from '../../stores/accountStore';
import { Card, CardContent, CardHeader, CardTitle } from '../ui';
import { formatCurrency } from '../../lib/formatters';
import { AccountType } from '../../types';
import { getAccountIcon, renderAccountIcon } from '../../lib/accountSymbolMapping';
import { 
  DollarSign,
  CreditCard, 
  TrendingUp,
  Building,
  ChevronDown,
  ChevronRight
} from 'lucide-react';

export const AccountSummary: React.FC = () => {
  const { t } = useTranslation();
  const { accounts, fetchAccounts } = useAccountStore();
  const [isBreakdownExpanded, setIsBreakdownExpanded] = useState(false);

  useEffect(() => {
    if (accounts.length === 0) {
      fetchAccounts();
    }
  }, [accounts.length, fetchAccounts]);

  const activeAccounts = accounts.filter(account => account.isActive);

  // Group accounts by currency
  const accountsByCurrency = activeAccounts.reduce((acc, account) => {
    if (!acc[account.currency]) {
      acc[account.currency] = [];
    }
    acc[account.currency].push(account);
    return acc;
  }, {} as Record<string, typeof activeAccounts>);

  // Calculate totals by account type and currency
  const calculateTotalByType = (type: AccountType, currency?: string) => {
    const accountsToCalculate = currency 
      ? activeAccounts.filter(account => account.currency === currency && account.type === type)
      : activeAccounts.filter(account => account.type === type);
      
    return accountsToCalculate.reduce((total, account) => {
      // For debt accounts (credit cards, loans), we want to show the debt amount
      if (type === AccountType.CreditCard || type === AccountType.Loan) {
        return total + Math.abs(account.balance);
      }
      return total + account.balance;
    }, 0);
  };

  // Get all currencies used
  const allCurrencies = Object.keys(accountsByCurrency);
  const hasMultipleCurrencies = allCurrencies.length > 1;

  // Get primary currency (most common among accounts)
  const primaryCurrency = activeAccounts.length > 0 
    ? activeAccounts.reduce((acc, account) => {
        acc[account.currency] = (acc[account.currency] || 0) + 1;
        return acc;
      }, {} as Record<string, number>)
    : {};

  const mainCurrency = Object.keys(primaryCurrency).length > 0 
    ? Object.entries(primaryCurrency).reduce((a, b) => a[1] > b[1] ? a : b)[0]
    : 'USD';

  // Calculate totals by currency for summary cards
  const summaryByCurrency = allCurrencies.map(currency => {
    const currencyAccounts = accountsByCurrency[currency];
    
    const assets = currencyAccounts
      .filter(account => ![AccountType.CreditCard, AccountType.Loan].includes(account.type))
      .reduce((total, account) => total + account.balance, 0);

    const liabilities = currencyAccounts
      .filter(account => [AccountType.CreditCard, AccountType.Loan].includes(account.type))
      .reduce((total, account) => total + Math.abs(account.balance), 0);

    return {
      currency,
      assets,
      liabilities,
      netWorth: assets - liabilities,
      accountCount: currencyAccounts.length
    };
  });

  // Create summary sections for multi-currency display
  const summarySection = {
    assets: summaryByCurrency.map(s => ({ currency: s.currency, amount: s.assets })),
    liabilities: summaryByCurrency.map(s => ({ currency: s.currency, amount: s.liabilities })),
    netWorth: summaryByCurrency.map(s => ({ currency: s.currency, amount: s.netWorth })),
    totalAccounts: activeAccounts.length
  };

  if (activeAccounts.length === 0) {
    return null;
  }

  return (
    <div className="space-y-6">
      {/* Summary Cards */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Assets Card */}
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              {t('assets', 'Assets')}
            </CardTitle>
            <div className="w-8 h-8 rounded-full bg-green-100 flex items-center justify-center">
              <DollarSign className="w-4 h-4 text-green-600" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="space-y-1">
              {summarySection.assets.map((item) => (
                <div key={`assets-${item.currency}`} className="text-lg font-bold text-green-600">
                  {formatCurrency(item.amount, item.currency as any)}
                </div>
              ))}
            </div>
          </CardContent>
        </Card>

        {/* Liabilities Card */}
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              {t('liabilities', 'Liabilities')}
            </CardTitle>
            <div className="w-8 h-8 rounded-full bg-red-100 flex items-center justify-center">
              <CreditCard className="w-4 h-4 text-red-600" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="space-y-1">
              {summarySection.liabilities.map((item) => (
                <div key={`liabilities-${item.currency}`} className="text-lg font-bold text-red-600">
                  {formatCurrency(item.amount, item.currency as any)}
                </div>
              ))}
            </div>
          </CardContent>
        </Card>

        {/* Net Worth Card */}
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              {t('netWorth', 'Net Worth')}
            </CardTitle>
            <div className="w-8 h-8 rounded-full bg-blue-100 flex items-center justify-center">
              <TrendingUp className="w-4 h-4 text-blue-600" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="space-y-1">
              {summarySection.netWorth.map((item) => (
                <div key={`networth-${item.currency}`} className={`text-lg font-bold ${
                  item.amount >= 0 ? 'text-green-600' : 'text-red-600'
                }`}>
                  {formatCurrency(item.amount, item.currency as any)}
                </div>
              ))}
            </div>
          </CardContent>
        </Card>

        {/* Total Accounts Card */}
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              {t('totalAccounts', 'Total Accounts')}
            </CardTitle>
            <div className="w-8 h-8 rounded-full bg-gray-100 flex items-center justify-center">
              <Building className="w-4 h-4 text-gray-600" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-blue-600">
              {summarySection.totalAccounts}
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Account Type Breakdown by Currency */}
      <Card>
        <CardHeader 
          className="cursor-pointer hover:bg-muted/50 transition-colors" 
          onClick={() => setIsBreakdownExpanded(!isBreakdownExpanded)}
        >
          <div className="flex items-center justify-between">
            <CardTitle>{t('accountBreakdown', 'Account Breakdown')}</CardTitle>
            {isBreakdownExpanded ? (
              <ChevronDown className="w-5 h-5 text-muted-foreground" />
            ) : (
              <ChevronRight className="w-5 h-5 text-muted-foreground" />
            )}
          </div>
        </CardHeader>
        {isBreakdownExpanded && (
          <CardContent>
            <div className="space-y-6">
              {Object.entries(accountsByCurrency).map(([currency, currencyAccounts]) => (
                <div key={currency} className="space-y-3">
                  <h4 className="font-semibold text-lg border-b pb-2">
                    {currency} ({currencyAccounts.length} account{currencyAccounts.length > 1 ? 's' : ''})
                  </h4>
                  <div className="space-y-2 pl-4">
                    {Object.values(AccountType)
                      .filter(type => typeof type === 'number')
                      .map(type => {
                        const typedType = type as AccountType;
                        const total = calculateTotalByType(typedType, currency);
                        const count = currencyAccounts.filter(account => account.type === typedType).length;
                        
                        if (count === 0) return null;

                        const getTypeIcon = (accountType: AccountType) => {
                          return renderAccountIcon(accountType, "w-4 h-4");
                        };

                        const getTypeName = (accountType: AccountType) => {
                          switch (accountType) {
                            case AccountType.Checking: return t('accountTypes.checking', 'Checking');
                            case AccountType.Savings: return t('accountTypes.savings', 'Savings');
                            case AccountType.CreditCard: return t('accountTypes.creditCard', 'Credit Cards');
                            case AccountType.Cash: return t('accountTypes.cash', 'Cash');
                            case AccountType.Investment: return t('accountTypes.investment', 'Investments');
                            case AccountType.Loan: return t('accountTypes.loan', 'Loans');
                            default: return t('accountTypes.other', 'Other');
                          }
                        };

                        return (
                          <div key={`${currency}-${typedType}`} className="flex items-center justify-between py-2">
                            <div className="flex items-center gap-3">
                              <span className="text-lg">{getTypeIcon(typedType)}</span>
                              <div>
                                <span className="font-medium">{getTypeName(typedType)}</span>
                                <span className="text-sm text-muted-foreground ml-2">
                                  ({count} account{count > 1 ? 's' : ''})
                                </span>
                              </div>
                            </div>
                            <span className={`font-bold ${
                              [AccountType.CreditCard, AccountType.Loan].includes(typedType) && total > 0
                                ? 'text-red-600' 
                                : 'text-green-600'
                            }`}>
                              {formatCurrency(total, currency as any)}
                            </span>
                          </div>
                        );
                      })
                    }
                  </div>
                </div>
              ))}
            </div>
          </CardContent>
        )}
      </Card>
    </div>
  );
};