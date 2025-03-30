import {
  ShoppingBagIcon,
  HomeIcon,
  TruckIcon,
  WifiIcon,
} from "@heroicons/react/24/outline";

// Dummy data
const transactions = [
  {
    id: 1,
    name: "Grocery Store",
    amount: 120.5,
    date: "2023-03-15",
    category: "Shopping",
    icon: ShoppingBagIcon,
    iconColor: "bg-blue-100 text-blue-600",
  },
  {
    id: 2,
    name: "Rent Payment",
    amount: 1500.0,
    date: "2023-03-01",
    category: "Housing",
    icon: HomeIcon,
    iconColor: "bg-green-100 text-green-600",
  },
  {
    id: 3,
    name: "Amazon.com",
    amount: 65.99,
    date: "2023-03-10",
    category: "Shopping",
    icon: ShoppingBagIcon,
    iconColor: "bg-blue-100 text-blue-600",
  },
  {
    id: 4,
    name: "Internet Bill",
    amount: 79.99,
    date: "2023-03-05",
    category: "Utilities",
    icon: WifiIcon,
    iconColor: "bg-purple-100 text-purple-600",
  },
  {
    id: 5,
    name: "Uber Ride",
    amount: 24.5,
    date: "2023-03-12",
    category: "Transportation",
    icon: TruckIcon,
    iconColor: "bg-yellow-100 text-yellow-600",
  },
];

const RecentTransactions = () => {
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
        <ul className="divide-y divide-gray-200">
          {transactions.map((transaction) => (
            <li
              key={transaction.id}
              className="px-4 py-4 sm:px-6 hover:bg-gray-50"
            >
              <div className="flex items-center justify-between">
                <div className="flex items-center">
                  <div className={`p-2 rounded-md ${transaction.iconColor}`}>
                    <transaction.icon className="h-5 w-5" />
                  </div>
                  <div className="ml-4">
                    <p className="text-sm font-medium text-gray-900">
                      {transaction.name}
                    </p>
                    <p className="text-sm text-gray-500">
                      {transaction.category} • {transaction.date}
                    </p>
                  </div>
                </div>
                <div className="text-sm font-medium text-gray-900">
                  -${transaction.amount.toFixed(2)}
                </div>
              </div>
            </li>
          ))}
        </ul>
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
