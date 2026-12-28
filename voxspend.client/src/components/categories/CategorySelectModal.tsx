import { Check, RefreshCw } from "lucide-react";
import { useState, useEffect } from "react";
import { renderIcon } from "../../lib/iconRenderer";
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
import { useTranslation } from "react-i18next";
import { categoryDisplayName } from "@/lib/categoryName";

interface CategorySelectModalProps {
  isOpen: boolean;
  onClose: () => void;
  selectedCategoryIds: number[];
  onCategoriesSelected: (categoryIds: number[]) => void;
  title?: string;
  multiple?: boolean; // Whether to allow multiple selection; when false, one tap picks a category and closes
  restrictToType?: TransactionType; // If set, only show categories of this type and hide the tabs
}

const CategorySelectModal = ({
  isOpen,
  onClose,
  selectedCategoryIds,
  onCategoriesSelected,
  title,
  multiple = true,
  restrictToType,
}: CategorySelectModalProps) => {
  const { t } = useTranslation();
  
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
      void fetchCategories();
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
          categoryDisplayName(t, category.name).toLowerCase().includes(query) ||
          (category.description && category.description.toLowerCase().includes(query))
      );
    }
    
    setFilteredCategories(filtered);
  }, [searchQuery, categories, activeType, t]);

  // Handle checkbox change
  const handleCheckboxChange = (categoryId: number) => {
    setSelected((prev) =>
      prev.includes(categoryId)
        ? prev.filter((id) => id !== categoryId)
        : [...prev, categoryId]
    );
  };

  // Single selection: nothing to confirm, so picking applies at once
  const handlePick = (categoryId: number) => {
    onCategoriesSelected([categoryId]);
    onClose();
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

  // Get icon component using Lucide React icons
  const getCategoryIcon = (category: Category) => {
    return renderIcon(category.icon, category.type, "h-4 w-4");
  };

  const categoryDetails = (category: Category) => (
    <span className="flex min-w-0 flex-1 items-center">
      <span
        className="mr-2 flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-white"
        style={{ backgroundColor: category.color || '#e5e7eb' }}
        aria-hidden
      >
        {getCategoryIcon(category)}
      </span>
      <span className="min-w-0 flex-1 truncate text-sm font-medium">{categoryDisplayName(t, category.name)}</span>
      <span
        className={`ml-auto shrink-0 rounded-full px-2 py-1 text-xs ${
          category.type === 0 ? "bg-destructive/15 text-destructive" : "bg-success/15 text-success"
        }`}
      >
        {category.type === 0 ? t('expense') : t('income')}
      </span>
    </span>
  );

  const rowClass = (category: Category) =>
    `flex w-full items-center gap-2 rounded-md p-2 text-left cursor-pointer transition-colors hover:bg-muted/50 ${
      selected.includes(category.id) ? "bg-accent text-accent-foreground" : ""
    }`;

  // Loading state
  if (isLoading) {
    return (
      <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
        <DialogContent className="bg-card border border-border">
          <div className="flex justify-center items-center py-8">
            <RefreshCw className="h-6 w-6 animate-spin mr-2 text-primary" />
            <span className="text-muted-foreground">{t('loadingCategories')}</span>
          </div>
        </DialogContent>
      </Dialog>
    );
  }

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[500px] bg-card border border-border">
        <DialogHeader>
          <DialogTitle className="text-foreground">{title ?? t('selectCategories')}</DialogTitle>
        </DialogHeader>
        
        {/* Type Tabs - Only show if restrictToType is not provided */}
        {restrictToType === undefined && (
          <Tabs 
            defaultValue="all" 
            value={activeType.toString()}
            onValueChange={(value: string) => setActiveType(value === "all" ? "all" : Number.parseInt(value) as TransactionType)}
            className="w-full mb-4"
          >
            <TabsList className="grid w-full grid-cols-3">
              <TabsTrigger value="all">{t('all')}</TabsTrigger>
              <TabsTrigger value="0">{t('expense')}</TabsTrigger>
              <TabsTrigger value="1">{t('income')}</TabsTrigger>
            </TabsList>
          </Tabs>
        )}

        {/* Search input */}
        <div className="mb-4">
          <Input
            placeholder={t('searchCategories')}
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
                className="text-sm font-medium leading-none cursor-pointer select-none text-foreground"
              >
                {selected.length === filteredCategories.length && filteredCategories.length > 0
                  ? t('deselectAll')
                  : t('selectAll')}
              </label>
            </div>
            
            {selected.length > 0 && (
              <Button 
                variant="ghost" 
                size="sm" 
                onClick={handleClearAll}
                className="text-xs h-7"
              >
                {t('clearAll')}
              </Button>
            )}
          </div>
        )}

        {/* Categories list */}
        <ScrollArea className="h-[300px]">
          <div className="space-y-2 pr-4">
            {filteredCategories.length === 0 ? (
              <div className="text-center text-muted-foreground py-4">
                {t('noCategoriesFound')}
              </div>
            ) : (
              filteredCategories.map((category) =>
                multiple ? (
                  // The whole row is the checkbox's label: a click anywhere toggles it once, natively.
                  <label key={category.id} htmlFor={`category-${category.id}`} className={rowClass(category)}>
                    <Checkbox
                      id={`category-${category.id}`}
                      checked={selected.includes(category.id)}
                      onCheckedChange={() => handleCheckboxChange(category.id)}
                    />
                    {categoryDetails(category)}
                  </label>
                ) : (
                  <button
                    key={category.id}
                    type="button"
                    aria-pressed={selected.includes(category.id)}
                    onClick={() => handlePick(category.id)}
                    className={rowClass(category)}
                  >
                    {categoryDetails(category)}
                    <Check
                      className={`h-4 w-4 shrink-0 text-primary ${selected.includes(category.id) ? "" : "invisible"}`}
                      aria-hidden
                    />
                  </button>
                )
              )
            )}
          </div>
        </ScrollArea>

        {multiple && (
          <>
            {/* Selected count */}
            <div className="text-sm text-muted-foreground my-2">
              {selected.length} {selected.length === 1 ? t('category') : t('categoriesPlural')} {t('selected')}
            </div>

            <DialogFooter>
              <Button variant="outline" onClick={onClose}>
                {t('cancel')}
              </Button>
              <Button onClick={handleSave}>
                {t('apply')}
              </Button>
            </DialogFooter>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
};

export default CategorySelectModal; 