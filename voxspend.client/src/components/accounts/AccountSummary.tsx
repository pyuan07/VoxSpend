import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAccountStore } from '../../stores/accountStore';
import { useUserStore } from '@/stores/userStore';
import currencyService from '@/services/api/currencyService';
import { totalIn } from '@/lib/money';
import { Card, CardContent } from '../ui';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import { AccountType } from '../../types';
import { renderAccountIcon } from '../../lib/accountSymbolMapping';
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
  const profile = useUserStore((s) => s.profile);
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



  // Calculate totals by currency for summary cards
  const summaryByCurrency = allCurrencies.map(currency => {
    const currencyAccounts = accountsByCurrency[currency];
    
    // Spending lowers every balance, so money owed (card or loan debt, an overdraft) is a negative
    // balance and an overpaid card is an asset, whatever the account type.
    const assets = currencyAccounts
      .filter(account => account.balance > 0)
      .reduce((total, account) => total + account.balance, 0);

    const liabilities = currencyAccounts
      .filter(account => account.balance < 0)
      .reduce((total, account) => total - account.balance, 0);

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

  // Several currencies: one total in the report currency at today's rates (a balance is a "now" figure)
  const reportCurrency = profile?.defaultCurrency;
  const [rates, setRates] = useState<Record<string, number | undefined>>({});
  const currencyKey = allCurrencies.join(",");
  useEffect(() => {
    if (!reportCurrency || allCurrencies.length < 2) return;
    let current = true;
    Promise.all(
      allCurrencies
        .filter((c) => c !== reportCurrency)
        .map(async (c) => {
          try {
            const r = await currencyService.getExchangeRate(c, reportCurrency);
            return [c, r.isAvailable ? r.rate : undefined] as const;
          } catch {
            return [c, undefined] as const;
          }
        })
    )
      .then((pairs) => {
        if (current) setRates(Object.fromEntries(pairs));
      })
      .catch(() => undefined); // each rate already falls back to undefined; nothing else can fail
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [reportCurrency, currencyKey]);
  const convertedNetWorth =
    reportCurrency && allCurrencies.length > 1 ? totalIn(summarySection.netWorth, reportCurrency, rates) : null;

  if (activeAccounts.length === 0) {
    return null;
  }

  return (
    <div>
      {/* Net worth first and largest (what people come here to see), with assets and liabilities under it */}
      <Card>
        <CardContent className="p-5 sm:p-6">
          <div className="flex items-start justify-between gap-3">
            <div className="min-w-0">
              <p className="flex items-center gap-2 text-sm font-medium text-muted-foreground">
                <TrendingUp className="h-4 w-4 text-primary" aria-hidden />
                {t('netWorth', 'Net Worth')}
              </p>
              {convertedNetWorth !== null && reportCurrency ? (
                <>
                  <p
                    className={`mt-1 truncate text-3xl font-semibold tabular-nums sm:text-4xl ${convertedNetWorth < 0 ? 'text-destructive' : 'text-foreground'}`}
                  >
                    {formatCurrency(convertedNetWorth, reportCurrency as CurrencyCode)}
                  </p>
                  <p className="mt-1 text-xs text-muted-foreground">
                    {t('ux.netWorthConverted', { currency: reportCurrency })}
                    {': '}
                    {summarySection.netWorth.map((item) => formatCurrency(item.amount, item.currency as CurrencyCode)).join(' · ')}
                  </p>
                </>
              ) : (
              <div className="mt-1 space-y-0.5">
                {summarySection.netWorth.map((item) => (
                  <p
                    key={`networth-${item.currency}`}
                    className={`truncate text-3xl font-semibold tabular-nums sm:text-4xl ${item.amount < 0 ? 'text-destructive' : 'text-foreground'}`}
                  >
                    {formatCurrency(item.amount, item.currency as CurrencyCode)}
                  </p>
                ))}
              </div>
              )}
            </div>
            <span className="shrink-0 rounded-full bg-muted px-2.5 py-1 text-xs font-medium text-muted-foreground">
              <Building className="mr-1 inline h-3.5 w-3.5 align-[-2px]" aria-hidden />
              {t('ux.accountCount', { count: summarySection.totalAccounts })}
            </span>
          </div>

          <dl className="mt-5 grid grid-cols-2 gap-4 border-t border-border pt-4">
            <div className="min-w-0">
              <dt className="flex items-center gap-1.5 text-xs text-muted-foreground">
                <DollarSign className="h-3.5 w-3.5 text-success" aria-hidden />
                {t('assets', 'Assets')}
              </dt>
              {summarySection.assets.map((item) => (
                <dd key={`assets-${item.currency}`} className="mt-0.5 truncate font-semibold tabular-nums text-success">
                  {formatCurrency(item.amount, item.currency as CurrencyCode)}
                </dd>
              ))}
            </div>
            <div className="min-w-0">
              <dt className="flex items-center gap-1.5 text-xs text-muted-foreground">
                <CreditCard className="h-3.5 w-3.5 text-destructive" aria-hidden />
                {t('liabilities', 'Liabilities')}
              </dt>
              {summarySection.liabilities.map((item) => (
                <dd
                  key={`liabilities-${item.currency}`}
                  className={`mt-0.5 truncate font-semibold tabular-nums ${item.amount > 0 ? 'text-destructive' : 'text-foreground'}`}
                >
                  {formatCurrency(item.amount, item.currency as CurrencyCode)}
                </dd>
              ))}
            </div>
          </dl>

          {/* Breakdown by type and currency: folded into this card instead of a card of its own */}
          <button
            type="button"
            onClick={() => setIsBreakdownExpanded(!isBreakdownExpanded)}
            aria-expanded={isBreakdownExpanded}
            aria-controls="account-breakdown"
            className="-mx-2 mt-4 flex w-[calc(100%+1rem)] items-center justify-between rounded-md px-2 py-1.5 text-left text-sm font-medium text-primary transition-colors hover:bg-muted/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          >
            {t('accountBreakdown', 'Account Breakdown')}
            {isBreakdownExpanded ? (
              <ChevronDown className="h-4 w-4" aria-hidden />
            ) : (
              <ChevronRight className="h-4 w-4" aria-hidden />
            )}
          </button>
          {isBreakdownExpanded && (
            <div id="account-breakdown" className="mt-3">
              <div className="space-y-4">
                {Object.entries(accountsByCurrency).map(([currency, currencyAccounts]) => (
                  <div key={currency} className="space-y-3">
                    <h4 className="border-b pb-2 text-sm font-semibold text-muted-foreground">
                      {currency} ({t('ux.accountCount', { count: currencyAccounts.length })})
                    </h4>
                    <div className="space-y-1">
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
                                    ({t('ux.accountCount', { count })})
                                  </span>
                                </div>
                              </div>
                              <span className={`font-bold ${
                                [AccountType.CreditCard, AccountType.Loan].includes(typedType) && total > 0
                                  ? 'text-destructive' 
                                  : 'text-success'
                              }`}>
                                {formatCurrency(total, currency as CurrencyCode)}
                              </span>
                            </div>
                          );
                        })
                      }
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
};