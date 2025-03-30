import { useState, useEffect } from "react";
import { ShoppingBag, CreditCard, Coffee, DollarSign } from "lucide-react";
import { 
  Dialog, 
  DialogContent, 
  DialogHeader, 
  DialogTitle, 
  DialogFooter
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Checkbox } from "@/components/ui/checkbox";
import { ScrollArea } from "@/components/ui/scroll-area";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Category, TransactionType } from "@/types";
import { useCategoryStore } from "@/stores/categoryStore";
import { ReloadIcon } from "@radix-ui/react-icons";

interface CategorySelectModalProps {
  isOpen: boolean;
  onClose: () => void;
  selectedCategoryIds: number[];
  onCategoriesSelected: (categoryIds: number[]) => void;
  title?: string;
  multiple?: boolean; // Whether to allow multiple selection
  restrictToType?: TransactionType; // If set, only show categories of this type and hide the tabs
}

const CategorySelectModal = ({
  isOpen,
  onClose,
  selectedCategoryIds,
  onCategoriesSelected,
  title = "Select Categories",
  multiple = true,
  restrictToType,
}: CategorySelectModalProps) => {
  // Get categories from store
  const { categories, fetchCategories, isLoading } = useCategoryStore();
  
  // Local state for selected categories
  const [selected, setSelected] = useState<number[]>([]);
  const [searchQuery, setSearchQuery] = useState("");
  const [filteredCategories, setFilteredCategories] = useState<Category[]>(categories);
  const [activeType, setActiveType] = useState<TransactionType | "all">("all");

  // Fetch categories when modal opens
  useEffect(() => {
    if (isOpen && categories.length === 0) {
      fetchCategories();
    }
  }, [isOpen, categories.length, fetchCategories]);

  // Initialize selected categories when the modal opens or selectedCategoryIds changes
  useEffect(() => {
    setSelected(selectedCategoryIds || []);
  }, [selectedCategoryIds, isOpen]);

  // Initialize active type based on restrictToType prop
  useEffect(() => {
    if (restrictToType !== undefined) {
      setActiveType(restrictToType);
    } else {
      setActiveType("all");
    }
  }, [restrictToType, isOpen]);

  // Filter categories based on search query and type
  useEffect(() => {
    let filtered = [...categories];
    
    // Filter by type if not "all"
    if (activeType !== "all") {
      filtered = filtered.filter(cat => cat.type === activeType);
    }
    
    // Filter by search query
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase();
      filtered = filtered.filter(
        (category) =>
          category.name.toLowerCase().includes(query) ||
          (category.description && category.description.toLowerCase().includes(query))
      );
    }
    
    setFilteredCategories(filtered);
  }, [searchQuery, categories, activeType]);

  // Handle checkbox change
  const handleCheckboxChange = (categoryId: number) => {
    if (multiple) {
      // For multiple selection
      setSelected((prev) =>
        prev.includes(categoryId)
          ? prev.filter((id) => id !== categoryId)
          : [...prev, categoryId]
      );
    } else {
      // For single selection, replace the selection
      setSelected([categoryId]);
    }
  };

  // Handle select all
  const handleSelectAll = () => {
    if (selected.length === filteredCategories.length && filteredCategories.length > 0) {
      // If all are selected, clear selection
      setSelected([]);
    } else {
      // Otherwise select all
      setSelected(filteredCategories.map((cat) => cat.id));
    }
  };

  // Handle clear all
  const handleClearAll = () => {
    setSelected([]);
  };

  // Handle save
  const handleSave = () => {
    onCategoriesSelected(selected);
    onClose();
  };

  // Get icon component based on category name or icon string
  const getCategoryIcon = (category: Category) => {
    // If there's no icon, default to ShoppingBag
    if (!category.icon) return <ShoppingBag className="h-4 w-4" />;
    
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
    }
    
    // Default case, use string icon or ShoppingBag
    return <ShoppingBag className="h-4 w-4" />;
  };

  // Loading state
  if (isLoading) {
    return (
      <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
        <DialogContent>
          <div className="flex justify-center items-center py-8">
            <ReloadIcon className="h-6 w-6 animate-spin mr-2 text-blue-500" />
            <span className="text-gray-600">Loading categories...</span>
          </div>
        </DialogContent>
      </Dialog>
    );
  }

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[500px]">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
        </DialogHeader>
        
        {/* Type Tabs - Only show if restrictToType is not provided */}
        {restrictToType === undefined && (
          <Tabs 
            defaultValue="all" 
            value={activeType.toString()}
            onValueChange={(value: string) => setActiveType(value === "all" ? "all" : parseInt(value) as TransactionType)}
            className="w-full mb-4"
          >
            <TabsList className="grid w-full grid-cols-3">
              <TabsTrigger value="all">All</TabsTrigger>
              <TabsTrigger value="0">Expense</TabsTrigger>
              <TabsTrigger value="1">Income</TabsTrigger>
            </TabsList>
          </Tabs>
        )}

        {/* Search input */}
        <div className="mb-4">
          <Input
            placeholder="Search categories..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full"
          />
        </div>

        {/* Select all option (for multiple selection) */}
        {multiple && filteredCategories.length > 0 && (
          <div className="flex items-center justify-between mb-4">
            <div className="flex items-center space-x-2">
              <Checkbox
                id="select-all"
                checked={selected.length === filteredCategories.length && filteredCategories.length > 0}
                onCheckedChange={handleSelectAll}
              />
              <label
                htmlFor="select-all"
                className="text-sm font-medium leading-none cursor-pointer select-none"
              >
                {selected.length === filteredCategories.length && filteredCategories.length > 0
                  ? "Deselect All"
                  : "Select All"}
              </label>
            </div>
            
            {selected.length > 0 && (
              <Button 
                variant="ghost" 
                size="sm" 
                onClick={handleClearAll}
                className="text-xs h-7"
              >
                Clear All
              </Button>
            )}
          </div>
        )}

        {/* Categories list */}
        <ScrollArea className="h-[300px]">
          <div className="space-y-2 pr-4">
            {filteredCategories.length === 0 ? (
              <div className="text-center text-gray-500 py-4">
                No categories found
              </div>
            ) : (
              filteredCategories.map((category) => (
                <div
                  key={category.id}
                  className={`flex items-center space-x-2 p-2 rounded-md hover:bg-gray-100 cursor-pointer ${
                    selected.includes(category.id) ? "bg-gray-50" : ""
                  }`}
                  onClick={() => handleCheckboxChange(category.id)}
                >
                  <Checkbox
                    id={`category-${category.id}`}
                    checked={selected.includes(category.id)}
                    onCheckedChange={() => handleCheckboxChange(category.id)}
                  />
                  <div className="flex-1 flex items-center">
                    <div 
                      className="w-6 h-6 rounded-full flex items-center justify-center mr-2 text-white"
                      style={{ backgroundColor: category.color || '#e5e7eb' }}
                    >
                      {getCategoryIcon(category)}
                    </div>
                    <label
                      htmlFor={`category-${category.id}`}
                      className="text-sm font-medium leading-none cursor-pointer select-none flex-1"
                    >
                      {category.name}
                    </label>
                    <span 
                      className={`text-xs ml-auto px-2 py-1 rounded-full ${
                        category.type === 0 
                          ? "bg-red-100 text-red-700" 
                          : "bg-green-100 text-green-700"
                      }`}
                    >
                      {category.type === 0 ? "Expense" : "Income"}
                    </span>
                  </div>
                </div>
              ))
            )}
          </div>
        </ScrollArea>

        {/* Selected count */}
        <div className="text-sm text-gray-500 my-2">
          {selected.length} {selected.length === 1 ? "category" : "categories"} selected
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={onClose}>
            Cancel
          </Button>
          <Button onClick={handleSave}>
            Apply
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};

export default CategorySelectModal; 