import {
  ShoppingBagIcon,
  HomeIcon,
  TruckIcon,
  WifiIcon,
  CurrencyDollarIcon,
  MicrophoneIcon,
} from "@heroicons/react/24/outline";
import { formatCurrency } from "../../lib/formatters";
import { TransactionType } from "../../types";

interface Transaction {
  id: number;
  description: string;
  amount: number;
  transactionDate: string;
  type: TransactionType;
  category?: {
    id: number;
    name: string;
    color: string;
  };
  isVoiceGenerated?: boolean;
  confidenceScore?: number;
}

interface RecentTransactionsProps {
  transactions?: Transaction[];
}

const getCategoryIcon = (categoryName?: string) => {
  if (!categoryName) return CurrencyDollarIcon;
  
  const name = categoryName.toLowerCase();
  if (name.includes('food') || name.includes('dining')) return ShoppingBagIcon;
  if (name.includes('transport') || name.includes('gas')) return TruckIcon;
  if (name.includes('housing') || name.includes('rent')) return HomeIcon;
  if (name.includes('utilities') || name.includes('internet')) return WifiIcon;
  return ShoppingBagIcon;
};

const getCategoryColor = (categoryColor?: string) => {
  if (!categoryColor) return "bg-gray-100 text-gray-600";
  
  // Convert hex to Tailwind-like colors (simplified)
  const colors = [
    "bg-blue-100 text-blue-600",
    "bg-green-100 text-green-600", 
    "bg-yellow-100 text-yellow-600",
    "bg-purple-100 text-purple-600",
    "bg-red-100 text-red-600",
    "bg-indigo-100 text-indigo-600",
  ];
  
  return colors[Math.abs(categoryColor?.charCodeAt(0) || 0) % colors.length];
};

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
              const IconComponent = getCategoryIcon(transaction.category?.name);
              const iconColor = getCategoryColor(transaction.category?.color);
              const isExpense = transaction.type === TransactionType.Expense;
              
              return (
                <li
                  key={transaction.id}
                  className="px-4 py-4 sm:px-6 hover:bg-gray-50"
                >
                  <div className="flex items-center justify-between">
                    <div className="flex items-center">
                      <div className={`p-2 rounded-md ${iconColor} relative`}>
                        <IconComponent className="h-5 w-5" />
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
                          {new Date(transaction.transactionDate).toLocaleDateString()}
                          {transaction.isVoiceGenerated && transaction.confidenceScore && (
                            <span className="ml-2 text-xs text-blue-600">
                              ({Math.round(transaction.confidenceScore * 100)}% confidence)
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
