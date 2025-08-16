import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { TransactionFilter } from "../../types";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { DateRangePicker } from "@/components/ui/date-range-picker";
import { Filter } from "lucide-react";

interface TransactionFiltersProps {
  filter: TransactionFilter;
  onFilterChange: (_name: string, _value: string | number | boolean | undefined) => void;
  onDateRangeChange: (_range: DateRange | undefined) => void;
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  removeCategoryFilter?: (_categoryId: number) => void;
  clearCategoryFilter?: () => void;
}

export const TransactionFilters = ({ 
  filter, 
  onFilterChange, 
  onDateRangeChange, 
  dateRange,
  onOpenCategoryModal,
}: TransactionFiltersProps) => {
  const { t } = useTranslation();
  const hasCategoryFilters = filter.categoryIds && filter.categoryIds.length > 0;
  
  return (
    <Card className="mb-6">
      <CardContent className="pt-6">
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
              {filter.sortDescending ? `${t('descending')} ↓` : `${t('ascending')} ↑`}
            </Button>
          </div>
        </div>
      </CardContent>
    </Card>
  );
};