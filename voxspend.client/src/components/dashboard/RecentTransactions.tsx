import {
  CurrencyDollarIcon,
  MicrophoneIcon,
} from "@heroicons/react/24/outline";
import { useTranslation } from "react-i18next";
import { formatCurrency } from "../../lib/formatters";
import { renderCategoryIcon } from "../../lib/categorySymbolMapping";
import { TransactionType, Tag } from "../../types";
import { format } from 'date-fns';
import { TagList } from "../ui/tag-badge";

interface Transaction {
  id: number;
  description: string;
  amount: number;
  transactionDate: string;
  type: TransactionType;
  categorySymbol?: string;
  category?: {
    id: number;
    name: string;
    color: string;
    symbol?: string;
  };
  tags?: Tag[];
  isVoiceGenerated?: boolean;
}

interface RecentTransactionsProps {
  transactions?: Transaction[];
}


const RecentTransactions = ({ transactions = [] }: RecentTransactionsProps) => {
  const { t } = useTranslation();

  return (
    <div className="bg-card border border-border shadow rounded-lg">
      <div className="px-4 py-5 sm:px-6">
        <h3 className="text-lg leading-6 font-medium text-foreground">
          {t('recentTransactions')}
        </h3>
        <p className="mt-1 max-w-2xl text-sm text-muted-foreground">
          Your latest spending activities
        </p>
      </div>
      <div className="border-t border-border">
        {transactions.length === 0 ? (
          <div className="px-4 py-8 text-center">
            <CurrencyDollarIcon className="h-12 w-12 mx-auto text-muted-foreground mb-4" />
            <p className="text-muted-foreground mb-2">No recent {t('transactions')}</p>
            <p className="text-sm text-muted-foreground">Start recording your expenses to see them here</p>
          </div>
        ) : (
          <ul className="divide-y divide-border">
            {transactions.map((transaction) => {
              const isExpense = transaction.type === TransactionType.Expense;
              
              return (
                <li
                  key={transaction.id}
                  className="px-4 py-4 sm:px-6 hover:bg-muted/50"
                >
                  <div className="flex items-center justify-between">
                    <div className="flex items-center">
                      <div 
                        className="w-10 h-10 rounded-full flex items-center justify-center text-white relative"
                        style={{ backgroundColor: transaction.category?.color || '#e5e7eb' }}
                      >
                        {renderCategoryIcon(transaction.category?.name || '', transaction.type, "w-5 h-5 text-white")}
                        {transaction.isVoiceGenerated && (
                          <MicrophoneIcon className="h-3 w-3 absolute -top-1 -right-1 text-blue-500" />
                        )}
                      </div>
                      <div className="ml-4">
                        <p className="text-sm font-medium text-foreground">
                          {transaction.description}
                        </p>
                        <p className="text-sm text-muted-foreground">
                          {transaction.category?.name || 'Uncategorized'} • {' '}
                          {format(new Date(transaction.transactionDate), 'MMM d, yyyy')}
                          {transaction.isVoiceGenerated && (
                            <span className="ml-2 text-xs text-blue-600 dark:text-blue-400">
                              (Voice Generated)
                            </span>
                          )}
                        </p>
                        {transaction.tags && transaction.tags.length > 0 && (
                          <div className="mt-1">
                            <TagList 
                              tags={transaction.tags} 
                              maxVisible={2} 
                              size="sm" 
                              showIcon={false}
                            />
                          </div>
                        )}
                      </div>
                    </div>
                    <div className={`text-sm font-medium ${
                      isExpense 
                        ? 'text-red-600 dark:text-red-400' 
                        : 'text-green-600 dark:text-green-400'
                    }`}>
                      {isExpense ? '-' : '+'}
                      {formatCurrency(transaction.amount)}
                    </div>
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </div>
      <div className="px-4 py-4 sm:px-6 border-t border-border">
        <div className="flex justify-center">
          <button className="text-sm font-medium text-primary hover:text-primary/80">
            View all {t('transactions')}
          </button>
        </div>
      </div>
    </div>
  );
};

export default RecentTransactions;