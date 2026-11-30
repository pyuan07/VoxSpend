import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { TransactionFilter } from "../../types";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { DateRangePicker } from "@/components/ui/date-range-picker";
import { Filter, ChevronDown, ChevronUp, ArrowDown, ArrowUp } from "lucide-react";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/components/ui/dialog";

interface TransactionFiltersProps {
  filter: TransactionFilter;
  onFilterChange: (_name: string, _value: string | number | boolean | undefined) => void;
  onDateRangeChange: (_range: DateRange | undefined) => void;
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  removeCategoryFilter?: (_categoryId: number) => void;
  clearCategoryFilter?: () => void;
  isOpen?: boolean;
  onOpenChange?: (_open: boolean) => void;
  asButton?: boolean;
  /** Resets search, categories, dates and type; shown as "Clear filters" when any are set. */
  onClearFilters?: () => void;
}

export const TransactionFilters = ({ 
  filter, 
  onFilterChange, 
  onDateRangeChange, 
  dateRange,
  onOpenCategoryModal,
  isOpen,
  onOpenChange,
  asButton = false,
  onClearFilters,
}: TransactionFiltersProps) => {
  const { t } = useTranslation();
  const [isExpanded, setIsExpanded] = useState(false);

  // Every filter change refetches, so wait until typing pauses instead of searching on each keystroke.
  const [searchText, setSearchText] = useState(filter.searchTerm || "");
  const latestOnFilterChange = useRef(onFilterChange);
  latestOnFilterChange.current = onFilterChange;
  useEffect(() => {
    setSearchText(filter.searchTerm || "");
  }, [filter.searchTerm]);
  useEffect(() => {
    if (searchText === (filter.searchTerm || "")) return;
    const timer = setTimeout(() => latestOnFilterChange.current("searchTerm", searchText), 350);
    return () => clearTimeout(timer);
  }, [searchText, filter.searchTerm]);
  const hasCategoryFilters = filter.categoryIds && filter.categoryIds.length > 0;
  
  // Check if any filters are active
  const activeFilterCount =
    (filter.searchTerm ? 1 : 0) + (hasCategoryFilters ? 1 : 0) + (dateRange?.from || dateRange?.to ? 1 : 0);
  const hasActiveFilters = activeFilterCount > 0;

  // Filter form content
  const filterContent = (
    <div className="flex flex-col gap-4">
      {/* Search */}
      <div className="w-full">
        <label htmlFor="transaction-search" className="block text-sm font-medium text-foreground mb-2">
          {t('search')}
        </label>
        <Input
          id="transaction-search"
          type="search"
          placeholder={t('searchTransactions', 'Search transactions...')}
          value={searchText}
          onChange={(e) => setSearchText(e.target.value)}
          className="w-full"
        />
      </div>

      {/* Category Button */}
      <div className="w-full">
        {/* Buttons: named "<label> <current value>" via aria-labelledby, since <label for> would hide the value */}
        <span id="transaction-category-label" className="block text-sm font-medium text-foreground mb-2">
          {t('category')}
        </span>
        <Button
          id="transaction-category-filter"
          aria-labelledby="transaction-category-label transaction-category-filter"
          variant="outline" 
          className="w-full justify-between"
          onClick={onOpenCategoryModal}
        >
          <span>
            {hasCategoryFilters 
              ? `${filter.categoryIds!.length} ${t('selected')}` 
              : t('selectCategories')
            }
          </span>
          <Filter className="h-4 w-4 ml-2" />
        </Button>
      </div>

      {/* Date Range */}
      <div className="w-full">
        <span id="transaction-date-label" className="block text-sm font-medium text-foreground mb-2">
          {t('dateRange')}
        </span>
        <DateRangePicker
          triggerId="transaction-date-filter"
          labelId="transaction-date-label"
          dateRange={dateRange}
          onRangeChange={onDateRangeChange}
          className="w-full"
        />
      </div>

      {/* Sort Direction and Page Size in a row */}
      <div className="flex gap-4">
        <div className="flex-1">
          <span id="transaction-sort-label" className="block text-sm font-medium text-foreground mb-2">
            {t('orderByDate')}
          </span>
          <Button
            id="transaction-sort"
            aria-labelledby="transaction-sort-label transaction-sort"
            variant="outline"
            onClick={() =>
              onFilterChange("sortDescending", !filter.sortDescending)
            }
            className="w-full justify-center"
          >
            {filter.sortDescending ? t('descending') : t('ascending')}
            {filter.sortDescending ? <ArrowDown className="ml-1.5 h-4 w-4" aria-hidden="true" /> : <ArrowUp className="ml-1.5 h-4 w-4" aria-hidden="true" />}
          </Button>
        </div>

        <div className="flex-1">
          <label htmlFor="transaction-page-size" className="block text-sm font-medium text-foreground mb-2">
            {t('perPage', 'Per Page')}
          </label>
          <Select
            value={filter.pageSize?.toString() || "20"}
            onValueChange={(value) => onFilterChange("pageSize", parseInt(value))}
          >
            <SelectTrigger id="transaction-page-size" className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="10">10</SelectItem>
              <SelectItem value="20">20</SelectItem>
              <SelectItem value="50">50</SelectItem>
              <SelectItem value="100">100</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </div>
    </div>
  );

  // If using as button, render as a dialog
  if (asButton) {
    return (
      <Dialog open={isOpen} onOpenChange={onOpenChange}>
        <DialogTrigger asChild>
          <Button variant="outline" className="gap-2">
            <Filter className="h-4 w-4" />
            {t('ui.common.filters')}
            {hasActiveFilters && (
              <span className="text-xs bg-primary text-primary-foreground px-1.5 py-0.5 rounded-full ml-1">
                {t('ux.activeFilterCount', { count: activeFilterCount })}
              </span>
            )}
          </Button>
        </DialogTrigger>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Filter className="h-5 w-5" />
              {t('ui.common.filters')}
            </DialogTitle>
          </DialogHeader>
          <div className="mt-4">
            {filterContent}
          </div>
          <DialogFooter>
            {onClearFilters && (
              <Button
                type="button"
                variant="outline"
                onClick={() => {
                  setSearchText("");
                  onClearFilters();
                }}
                disabled={!hasActiveFilters}
              >
                {t('ux.clearFilters')}
              </Button>
            )}
            <Button type="button" onClick={() => onOpenChange?.(false)}>
              {t('ux.done')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    );
  }

  // Original inline card mode
  return (
    <Card className="mb-6">
      <CardHeader className="pb-3">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <Filter className="h-4 w-4" />
            <span className="font-medium">{t('ui.common.filters')}</span>
            {hasActiveFilters && (
              <span className="text-xs bg-primary text-primary-foreground px-2 py-1 rounded-full">
                {t('active')}
              </span>
            )}
          </div>
          <Button
            variant="ghost"
            size="sm"
            onClick={() => setIsExpanded(!isExpanded)}
            className="p-1 h-auto"
          >
            {isExpanded ? (
              <ChevronUp className="h-4 w-4" />
            ) : (
              <ChevronDown className="h-4 w-4" />
            )}
          </Button>
        </div>
      </CardHeader>
      {isExpanded && (
        <CardContent className="pt-0">
          <div className="flex flex-col md:flex-row gap-6 items-end">
            {/* Search */}
            <div className="w-full md:w-1/4">
              <label className="block text-sm font-medium text-foreground mb-1">
                {t('search')}
              </label>
              <Input
                placeholder={t('searchTransactions', 'Search transactions...')}
                value={filter.searchTerm || ""}
                onChange={(e) => onFilterChange("searchTerm", e.target.value)}
                className="w-full"
              />
            </div>

            {/* Category Button */}
            <div className="w-full md:w-1/5">
              <label className="block text-sm font-medium text-foreground mb-1">
                {t('category')}
              </label>
              <Button 
                variant="outline" 
                className="w-full justify-between"
                onClick={onOpenCategoryModal}
              >
                <span>
                  {hasCategoryFilters 
                    ? `${filter.categoryIds!.length} ${t('selected')}` 
                    : t('selectCategories')
                  }
                </span>
                <Filter className="h-4 w-4 ml-2" />
              </Button>
            </div>

            {/* Date Range */}
            <div className="w-full md:w-1/3">
              <label className="block text-sm font-medium text-foreground mb-1">
                {t('dateRange')}
              </label>
              <DateRangePicker
                dateRange={dateRange}
                onRangeChange={onDateRangeChange}
                className="w-full"
              />
            </div>

            {/* Sort Direction */}
            <div className="w-full md:w-1/6">
              <label className="block text-sm font-medium text-foreground mb-1">
                {t('orderByDate')}
              </label>
              <Button
                variant="outline"
                onClick={() =>
                  onFilterChange("sortDescending", !filter.sortDescending)
                }
                className="w-full justify-center"
              >
                {filter.sortDescending ? t('descending') : t('ascending')}
            {filter.sortDescending ? <ArrowDown className="ml-1.5 h-4 w-4" aria-hidden="true" /> : <ArrowUp className="ml-1.5 h-4 w-4" aria-hidden="true" />}
              </Button>
            </div>

            {/* Page Size */}
            <div className="w-full md:w-1/6">
              <label className="block text-sm font-medium text-foreground mb-1">
                {t('perPage', 'Per Page')}
              </label>
              <Select
                value={filter.pageSize?.toString() || "20"}
                onValueChange={(value) => onFilterChange("pageSize", parseInt(value))}
              >
                <SelectTrigger className="w-full">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="10">10</SelectItem>
                  <SelectItem value="20">20</SelectItem>
                  <SelectItem value="50">50</SelectItem>
                  <SelectItem value="100">100</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>
        </CardContent>
      )}
    </Card>
  );
};