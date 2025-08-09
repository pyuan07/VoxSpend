import {
  CurrencyDollarIcon,
  MicrophoneIcon,
} from "@heroicons/react/24/outline";
import { formatCurrency } from "../../lib/formatters";
import { renderCategoryIcon } from "../../lib/categorySymbolMapping";
import { TransactionType } from "../../types";
import { format } from 'date-fns';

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
  isVoiceGenerated?: boolean;
}

interface RecentTransactionsProps {
  transactions?: Transaction[];
}


const RecentTransactions = ({ transactions = [] }: RecentTransactionsProps) => {
  return (
    <div className="bg-white shadow rounded-lg">
      <div className="px-4 py-5 sm:px-6">
        <h3 className="text-lg leading-6 font-medium text-gray-900">
          Recent Transactions
        </h3>
        <p className="mt-1 max-w-2xl text-sm text-gray-500">
          Your latest spending activities
        </p>
      </div>
      <div className="border-t border-gray-200">
        {transactions.length === 0 ? (
          <div className="px-4 py-8 text-center">
            <CurrencyDollarIcon className="h-12 w-12 mx-auto text-gray-400 mb-4" />
            <p className="text-gray-500 mb-2">No recent transactions</p>
            <p className="text-sm text-gray-400">Start recording your expenses to see them here</p>
          </div>
        ) : (
          <ul className="divide-y divide-gray-200">
            {transactions.map((transaction) => {
              const isExpense = transaction.type === TransactionType.Expense;
              
              return (
                <li
                  key={transaction.id}
                  className="px-4 py-4 sm:px-6 hover:bg-gray-50"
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
                        <p className="text-sm font-medium text-gray-900">
                          {transaction.description}
                        </p>
                        <p className="text-sm text-gray-500">
                          {transaction.category?.name || 'Uncategorized'} • {' '}
                          {format(new Date(transaction.transactionDate), 'MMM d, yyyy')}
                          {transaction.isVoiceGenerated && (
                            <span className="ml-2 text-xs text-blue-600">
                              (Voice Generated)
                            </span>
                          )}
                        </p>
                      </div>
                    </div>
                    <div className={`text-sm font-medium ${isExpense ? 'text-red-600' : 'text-green-600'}`}>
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
      <div className="px-4 py-4 sm:px-6 border-t border-gray-200">
        <div className="flex justify-center">
          <button className="text-sm font-medium text-primary-600 hover:text-primary-500">
            View all transactions
          </button>
        </div>
      </div>
    </div>
  );
};

export default RecentTransactions;
