import React from "react";
import { Button } from "@/components/ui/button";
import { CreateTransactionRequest } from "../../../types";
import { formatCurrency } from "@/lib/formatters";
import { parseDate, getLocalDateString } from "@/lib/dateUtils";
import { 
  ShoppingBag, 
  Coffee, 
  CreditCard, 
  DollarSign, 
  Car, 
  ChevronDownIcon, 
  ChevronUpIcon, 
  PlusCircleIcon, 
  PencilIcon, 
  XIcon, 
  Mic
} from "lucide-react";
import { useCategoryStore } from "../../../stores/categoryStore";

interface PendingTransactionsListProps {
  transactions: CreateTransactionRequest[];
  expandedIndex: number | null;
  onExpand: (index: number | null) => void;
  onEdit: (index: number, e?: React.MouseEvent) => void;
  onRemove: (index: number) => void;
  onAddNew: () => void;
  showAddNew: boolean;
  onVoiceInput?: () => Promise<void>;
  isRecording?: boolean;
  isProcessing?: boolean;
}

const PendingTransactionsList: React.FC<PendingTransactionsListProps> = ({
  transactions,
  expandedIndex,
  onExpand,
  onEdit,
  onRemove,
  onAddNew,
  showAddNew,
  onVoiceInput,
  isRecording,
  isProcessing
}) => {
  // Get categories from store
  const { categories } = useCategoryStore();

  // Get category by ID
  const getCategoryById = (categoryId?: number) => {
    if (!categoryId) return undefined;
    return categories.find(cat => cat.id === categoryId);
  };

  // Get category icon based on name
  const getCategoryIcon = (category: any | undefined) => {
    if (!category) return <ShoppingBag className="h-4 w-4" />;
    
    // Try to match known icons from category name
    const name = category.name.toLowerCase();
    
    if (
      name.includes("coffee") ||
      name.includes("dining") ||
      name.includes("restaurant")
    ) {
      return <Coffee className="h-4 w-4" />;
    } else if (
      name.includes("card") ||
      name.includes("payment") ||
      name.includes("bill")
    ) {
      return <CreditCard className="h-4 w-4" />;
    } else if (
      name.includes("salary") ||
      name.includes("income") ||
      name.includes("revenue")
    ) {
      return <DollarSign className="h-4 w-4" />;
    } else if (
      name.includes("transport") ||
      name.includes("travel") ||
      name.includes("car") ||
      name.includes("bus") ||
      name.includes("taxi")
    ) {
      return <Car className="h-4 w-4" />;
    }
    
    // Default case
    return <ShoppingBag className="h-4 w-4" />;
  };

  return (
    <div className="mb-6">
      <div className="flex justify-between items-center mb-3">
        <h3 className="text-sm font-medium text-gray-500">
          {transactions.length > 0 
            ? `Pending Transactions (${transactions.length})` 
            : "No Pending Transactions"}
        </h3>
        {transactions.length > 0 && (
          <div className="flex gap-2">
            <Button 
              variant="ghost" 
              size="sm"
              className="text-xs h-7 px-2"
              onClick={() => onExpand(expandedIndex === null ? 0 : null)}
            >
              {expandedIndex === null ? "Expand First" : "Collapse All"}
            </Button>
          </div>
        )}
      </div>

      {transactions.length > 0 ? (
        <div className="space-y-2 border rounded-md p-1">
          {transactions.map((pendingTx, index) => {
            const isExpanded = expandedIndex === index;
            const category = getCategoryById(pendingTx.categoryId);
            
            return (
              <div 
                key={index} 
                className="border rounded-md overflow-hidden shadow-sm"
              >
                {/* Summary Row */}
                <div 
                  className="p-3 flex justify-between items-center cursor-pointer hover:bg-gray-50"
                  onClick={() => onExpand(index)}
                >
                  <div className="flex items-center">
                    <div className="w-5 h-5 rounded-full flex items-center justify-center mr-2 text-white"
                         style={{ backgroundColor: category?.color || '#e5e7eb' }}>
                      {getCategoryIcon(category)}
                    </div>
                    <div>
                      <div className="font-medium text-sm">{pendingTx.description}</div>
                      <div className="text-xs text-gray-500">
                        {category?.name || "No category"}
                      </div>
                    </div>
                  </div>
                  <div className="flex items-center gap-2">
                    <span className={pendingTx.type === 0 ? "text-red-600 font-medium text-sm" : "text-green-600 font-medium text-sm"}>
                      {pendingTx.type === 0 ? "-" : "+"}{formatCurrency(pendingTx.amount, pendingTx.currency)}
                    </span>
                    <div className="flex">
                      <Button 
                        variant="ghost" 
                        size="sm"
                        className="h-7 w-7 p-0 rounded-full hover:bg-blue-50"
                        onClick={(e) => onEdit(index, e)}
                      >
                        <PencilIcon className="h-3.5 w-3.5 text-blue-600" />
                      </Button>
                      <Button 
                        variant="ghost" 
                        size="sm"
                        className="h-7 w-7 p-0 rounded-full hover:bg-red-50"
                        onClick={(e) => {
                          e.stopPropagation();
                          onRemove(index);
                        }}
                      >
                        <XIcon className="h-3.5 w-3.5 text-red-600" />
                      </Button>
                      <div className="flex h-7 w-7 items-center justify-center">
                        {isExpanded ? (
                          <ChevronUpIcon className="h-4 w-4 text-gray-500" />
                        ) : (
                          <ChevronDownIcon className="h-4 w-4 text-gray-500" />
                        )}
                      </div>
                    </div>
                  </div>
                </div>
                
                {/* Expanded Details */}
                {isExpanded && (
                  <div className="px-3 pb-3 pt-1 border-t bg-gray-50">
                    <div className="space-y-2 text-xs">
                      <div>
                        <span className="text-gray-500">Date:</span>{" "}
                        <span className="font-medium">
                          {getLocalDateString(parseDate(pendingTx.transactionDate))}
                        </span>
                      </div>
                      {pendingTx.notes && (
                        <div>
                          <span className="text-gray-500">Notes:</span>{" "}
                          <span>{pendingTx.notes}</span>
                        </div>
                      )}
                    </div>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      ) : (
        <div className="text-center py-6 border rounded-md bg-gray-50">
          <p className="text-gray-500">No pending transactions yet</p>
        </div>
      )}

      {showAddNew && (
        <div className="mt-4 flex gap-2">
          <Button 
            onClick={onAddNew} 
            variant="outline" 
            className="flex-1 py-4 border-dashed"
          >
            <PlusCircleIcon className="h-5 w-5 mr-2" />
            Add New Transaction
          </Button>
          
          {/* Show voice recording button only when there are no transactions */}
          {transactions.length === 0 && onVoiceInput && !isRecording && !isProcessing && (
            <Button 
              onClick={onVoiceInput}
              className="bg-blue-600 hover:bg-blue-700 text-white py-4"
            >
              <Mic className="h-5 w-5 mr-2" />
              Voice Input
            </Button>
          )}
        </div>
      )}
    </div>
  );
};

export default PendingTransactionsList; 