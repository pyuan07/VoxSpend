import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { TransactionFilter } from "../../types";
import { Button } from "@/components/ui/button";
import { DateRangePicker } from "@/components/ui/date-range-picker";
import { Filter, ArrowDown, ArrowUp } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";

interface TransactionFiltersProps {
  filter: TransactionFilter;
  onFilterChange: (_name: string, _value: string | number | boolean | undefined) => void;
  onDateRangeChange: (_range: DateRange | undefined) => void;
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  isOpen?: boolean;
  onOpenChange?: (_open: boolean) => void;
  /** Resets categories and dates (and the search box); shown as "Clear filters" when any are set. */
  onClearFilters?: () => void;
}

/**
 * "Filters" button and sheet for the transaction list: categories, date range and sort order.
 * Search lives on the page itself (TransactionSearch), so it's always one tap away.
 */
export const TransactionFilters = ({
  filter,
  onFilterChange,
  onDateRangeChange,
  dateRange,
  onOpenCategoryModal,
  isOpen,
  onOpenChange,
  onClearFilters,
}: TransactionFiltersProps) => {
  const { t } = useTranslation();
  const categoryCount = filter.categoryIds?.length ?? 0;
  const activeFilterCount = (categoryCount > 0 ? 1 : 0) + (dateRange?.from || dateRange?.to ? 1 : 0);
  const hasActiveFilters = activeFilterCount > 0;

  return (
    <Dialog open={isOpen} onOpenChange={onOpenChange}>
      <DialogTrigger asChild>
        <Button variant="outline" className="gap-2">
          <Filter className="h-4 w-4" aria-hidden />
          {t("ui.common.filters")}
          {hasActiveFilters && (
            <span className="ml-1 rounded-full bg-primary px-1.5 py-0.5 text-xs text-primary-foreground">
              {t("ux.activeFilterCount", { count: activeFilterCount })}
            </span>
          )}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("ui.common.filters")}</DialogTitle>
          <DialogDescription className="sr-only">{t("adjustFiltersToFindTransactions")}</DialogDescription>
        </DialogHeader>

        <div className="flex flex-col gap-4">
          {/* Buttons: named "<label> <current value>" via aria-labelledby, since <label for> would hide the value */}
          <div>
            <span id="transaction-category-label" className="mb-2 block text-sm font-medium text-foreground">
              {t("category")}
            </span>
            <Button
              id="transaction-category-filter"
              aria-labelledby="transaction-category-label transaction-category-filter"
              variant="outline"
              className="w-full justify-between"
              onClick={onOpenCategoryModal}
            >
              <span>{categoryCount > 0 ? `${categoryCount} ${t("selected")}` : t("selectCategories")}</span>
              <Filter className="ml-2 h-4 w-4" aria-hidden />
            </Button>
          </div>

          <div>
            <span id="transaction-date-label" className="mb-2 block text-sm font-medium text-foreground">
              {t("dateRange")}
            </span>
            <DateRangePicker
              triggerId="transaction-date-filter"
              labelId="transaction-date-label"
              dateRange={dateRange}
              onRangeChange={onDateRangeChange}
              className="w-full"
            />
          </div>

          <div>
            <span id="transaction-sort-label" className="mb-2 block text-sm font-medium text-foreground">
              {t("orderByDate")}
            </span>
            <Button
              id="transaction-sort"
              aria-labelledby="transaction-sort-label transaction-sort"
              variant="outline"
              onClick={() => onFilterChange("sortDescending", !filter.sortDescending)}
              className="w-full justify-center"
            >
              {filter.sortDescending ? t("descending") : t("ascending")}
              {filter.sortDescending ? (
                <ArrowDown className="ml-1.5 h-4 w-4" aria-hidden="true" />
              ) : (
                <ArrowUp className="ml-1.5 h-4 w-4" aria-hidden="true" />
              )}
            </Button>
          </div>
        </div>

        <DialogFooter>
          {onClearFilters && (
            <Button type="button" variant="outline" onClick={onClearFilters} disabled={!hasActiveFilters}>
              {t("ux.clearFilters")}
            </Button>
          )}
          <Button type="button" onClick={() => onOpenChange?.(false)}>
            {t("ux.done")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};
