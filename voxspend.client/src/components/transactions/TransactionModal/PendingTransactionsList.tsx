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
  XIcon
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
  isRecording = false,
  isProcessing = false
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
        <div className="space-y-3 border rounded-lg p-2 bg-gray-50/30">
          {transactions.map((pendingTx, index) => {
            const isExpanded = expandedIndex === index;
            const category = getCategoryById(pendingTx.categoryId);
            
            return (
              <div 
                key={index} 
                className="border rounded-lg overflow-hidden shadow-sm bg-white"
              >
                {/* Summary Row */}
                <div 
                  className="p-4 sm:p-3 flex justify-between items-center cursor-pointer hover:bg-gray-50 active:bg-gray-100 transition-colors"
                  onClick={() => onExpand(index)}
                >
                  <div className="flex items-center flex-1 min-w-0">
                    <div className="w-6 h-6 sm:w-5 sm:h-5 rounded-full flex items-center justify-center mr-3 sm:mr-2 text-white flex-shrink-0"
                         style={{ backgroundColor: category?.color || '#e5e7eb' }}>
                      {getCategoryIcon(category)}
                    </div>
                    <div className="min-w-0 flex-1">
                      <div className="font-medium text-base sm:text-sm truncate">{pendingTx.description}</div>
                      <div className="text-sm sm:text-xs text-gray-500 truncate">
                        {category?.name || "No category"}
                      </div>
                    </div>
                  </div>
                  <div className="flex items-center gap-1 sm:gap-2 flex-shrink-0">
                    {/* Amount - stack on mobile */}
                    <div className="text-right mr-2">
                      <span className={pendingTx.type === 0 ? "text-red-600 font-semibold text-base sm:text-sm" : "text-green-600 font-semibold text-base sm:text-sm"}>
                        {pendingTx.type === 0 ? "-" : "+"}{formatCurrency(pendingTx.amount, pendingTx.currency)}
                      </span>
                    </div>
                    
                    {/* Action buttons - larger touch targets on mobile */}
                    <div className="flex">
                      <Button 
                        variant="ghost" 
                        size="sm"
                        className="h-8 w-8 sm:h-7 sm:w-7 p-0 rounded-full hover:bg-blue-50 active:scale-95 transition-transform"
                        onClick={(e) => onEdit(index, e)}
                        disabled={isRecording || isProcessing}
                      >
                        <PencilIcon className={`h-4 w-4 sm:h-3.5 sm:w-3.5 ${isRecording || isProcessing ? 'text-gray-400' : 'text-blue-600'}`} />
                      </Button>
                      <Button 
                        variant="ghost" 
                        size="sm"
                        className="h-8 w-8 sm:h-7 sm:w-7 p-0 rounded-full hover:bg-red-50 active:scale-95 transition-transform"
                        onClick={(e) => {
                          e.stopPropagation();
                          onRemove(index);
                        }}
                      >
                        <XIcon className="h-4 w-4 sm:h-3.5 sm:w-3.5 text-red-600" />
                      </Button>
                      <div className="flex h-8 w-8 sm:h-7 sm:w-7 items-center justify-center">
                        {isExpanded ? (
                          <ChevronUpIcon className="h-5 w-5 sm:h-4 sm:w-4 text-gray-500" />
                        ) : (
                          <ChevronDownIcon className="h-5 w-5 sm:h-4 sm:w-4 text-gray-500" />
                        )}
                      </div>
                    </div>
                  </div>
                </div>
                
                {/* Expanded Details */}
                {isExpanded && (
                  <div className="px-4 sm:px-3 pb-4 sm:pb-3 pt-2 sm:pt-1 border-t bg-gray-50">
                    <div className="space-y-3 sm:space-y-2 text-sm sm:text-xs">
                      <div className="flex flex-col sm:flex-row sm:items-center">
                        <span className="text-gray-500 font-medium mb-1 sm:mb-0 sm:mr-2">Date:</span>
                        <span className="font-medium">
                          {getLocalDateString(parseDate(pendingTx.transactionDate))}
                        </span>
                      </div>
                      {pendingTx.notes && (
                        <div className="flex flex-col">
                          <span className="text-gray-500 font-medium mb-1">Notes:</span>
                          <span className="bg-white p-2 rounded border text-sm">{pendingTx.notes}</span>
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
            className="flex-1 h-12 sm:h-10 text-base sm:text-sm font-medium border-dashed border-2 hover:border-solid hover:bg-blue-50 active:scale-[0.98] transition-all"
            disabled={isRecording || isProcessing}
          >
            <PlusCircleIcon className="h-5 w-5 mr-2" />
            {isRecording ? "Recording..." : isProcessing ? "Processing..." : "Add New Transaction"}
          </Button>
        </div>
      )}
    </div>
  );
};

export default PendingTransactionsList; 