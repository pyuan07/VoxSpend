import { useTranslation } from "react-i18next";
import { useState } from "react";
import { Button } from "../ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "../ui/dialog";
import { DateRangePicker } from "../ui/date-range-picker";
import { analyticsService, ExportParams } from "../../services/api/analyticsService";
import { useCategoryStore } from "../../stores/categoryStore";
import { DownloadIcon, FileTextIcon, TableIcon, FilterIcon } from "lucide-react";
import { useToast } from "../../hooks/use-toast";
import { DateRange } from "react-day-picker";
import { TransactionFilter } from "../../types";
import { dateRangeToFilterParams, parseDate } from "../../lib/dateUtils";
import { categoryDisplayName } from "../../lib/categoryName";

interface TransactionExportProps {
  currentFilter?: TransactionFilter;
  showFilterOptions?: boolean;
  variant?: "outline" | "default";
  size?: "sm" | "md" | "lg";
}

export const TransactionExport = ({ 
  currentFilter, 
  showFilterOptions = true,
  variant = "outline",
  size = "md" 
}: TransactionExportProps) => {
  const [isOpen, setIsOpen] = useState(false);
  const [isExporting, setIsExporting] = useState(false);
  const [useCurrentFilters, setUseCurrentFilters] = useState(true);
  const [dateRange, setDateRange] = useState<DateRange | undefined>(() => {
    if (currentFilter?.startDate && currentFilter?.endDate) {
      return {
        from: parseDate(currentFilter.startDate),
        to: parseDate(currentFilter.endDate)
      };
    }
    return undefined;
  });
  const [selectedCategories, setSelectedCategories] = useState<number[]>(() => 
    currentFilter?.categoryIds || []
  );
  const [searchTerm, setSearchTerm] = useState(currentFilter?.searchTerm || "");

  const { categories } = useCategoryStore();
  const { toast } = useToast();
  const { t } = useTranslation();

  const buildExportParams = (): ExportParams => {
    if (useCurrentFilters && currentFilter) {
      // Use current page filters
      return {
        startDate: currentFilter.startDate,
        endDate: currentFilter.endDate,
        categoryIds: currentFilter.categoryIds?.length ? currentFilter.categoryIds : undefined,
        searchTerm: currentFilter.searchTerm?.trim() || undefined,
      };
    } else {
      // Use custom export dialog filters
      const { startDate, endDate } = dateRangeToFilterParams(dateRange);
      return {
        startDate,
        endDate,
        categoryIds: selectedCategories.length > 0 ? selectedCategories : undefined,
        searchTerm: searchTerm.trim() || undefined,
      };
    }
  };

  const handleExport = async (format: 'csv' | 'excel') => {
    setIsExporting(true);
    try {
      const params = buildExportParams();

      if (format === 'csv') {
        await analyticsService.exportToCsv(params);
        toast({
          title: t("success"),
          description: t("ui.exportData.csvDone"),
        });
      } else {
        await analyticsService.exportToExcel(params);
        toast({
          title: t("success"),
          description: t("ui.exportData.excelDone"),
        });
      }

      setIsOpen(false);
    } catch (error) {
      console.error('Export error:', error);
      toast({
        title: t("error"),
        description: t("ui.exportData.failed"),
        variant: "destructive",
      });
    } finally {
      setIsExporting(false);
    }
  };

  const toggleCategory = (categoryId: number) => {
    setSelectedCategories(prev => 
      prev.includes(categoryId) 
        ? prev.filter(id => id !== categoryId)
        : [...prev, categoryId]
    );
  };

  const hasActiveFilters = currentFilter && (
    currentFilter.searchTerm || 
    (currentFilter.categoryIds && currentFilter.categoryIds.length > 0) ||
    currentFilter.startDate || 
    currentFilter.endDate
  );

  const getButtonSize = () => {
    switch (size) {
      case "sm": return "sm";
      case "lg": return "lg"; 
      default: return "default";
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={setIsOpen}>
      <DialogTrigger asChild>
        <Button variant={variant} size={getButtonSize()} className="gap-2">
          <DownloadIcon className="h-4 w-4" />
          {t("export")}
          {hasActiveFilters && useCurrentFilters && (
            <FilterIcon className="h-3 w-3 text-primary" />
          )}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("ui.exportData.title")}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          {/* Option to use current filters or custom */}
          {showFilterOptions && currentFilter && hasActiveFilters && (
            <div className="space-y-3 p-3 bg-primary/10 rounded-lg border border-primary/30">
              <div className="flex items-center space-x-2">
                <input
                  type="radio"
                  id="use-current-filters"
                  name="filter-option"
                  checked={useCurrentFilters}
                  onChange={() => setUseCurrentFilters(true)}
                  className="rounded border-input text-primary focus:ring-ring"
                />
                <label htmlFor="use-current-filters" className="text-sm font-medium text-primary">
                  {t("ui.exportData.useCurrent")}
                </label>
              </div>
              {useCurrentFilters && (
                <div className="text-xs text-primary pl-6">
                  <div>{t("ui.exportData.currentIntro")}</div>
                  <ul className="list-disc list-inside mt-1 space-y-1">
                    {currentFilter.searchTerm && <li>{t("ui.exportData.currentSearch", { term: currentFilter.searchTerm })}</li>}
                    {currentFilter.categoryIds && currentFilter.categoryIds.length > 0 && (
                      <li>{t("ui.exportData.currentCategories", { count: currentFilter.categoryIds.length })}</li>
                    )}
                    {currentFilter.startDate && currentFilter.endDate && (
                      <li>{t("ui.exportData.currentDates", { from: currentFilter.startDate, to: currentFilter.endDate })}</li>
                    )}
                  </ul>
                </div>
              )}
              <div className="flex items-center space-x-2">
                <input
                  type="radio"
                  id="use-custom-filters"
                  name="filter-option"
                  checked={!useCurrentFilters}
                  onChange={() => setUseCurrentFilters(false)}
                  className="rounded border-input text-primary focus:ring-ring"
                />
                <label htmlFor="use-custom-filters" className="text-sm font-medium text-primary">
                  {t("ui.exportData.useCustom")}
                </label>
              </div>
            </div>
          )}

          {/* Custom filter options (shown when useCurrentFilters is false or no current filters) */}
          {(!useCurrentFilters || !hasActiveFilters) && (
            <>
              {/* Date Range */}
              <div>
                <label className="text-sm font-medium">{t("ui.exportData.dateRange")}</label>
                <DateRangePicker
                  dateRange={dateRange}
                  onRangeChange={setDateRange}
                  className="w-full mt-1"
                />
              </div>

              {/* Search Term */}
              <div>
                <label className="text-sm font-medium">{t("ui.exportData.search")}</label>
                <input
                  type="text"
                  placeholder={t("ui.exportData.searchPlaceholder")}
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="w-full mt-1 px-3 py-2 border border-input rounded-md focus:outline-none focus:ring-2 focus:ring-ring"
                />
              </div>

              {/* Categories */}
              <div>
                <label className="text-sm font-medium">{t("ui.exportData.categories")}</label>
                <div className="mt-2 max-h-32 overflow-y-auto space-y-1">
                  {categories.map(category => (
                    <label key={category.id} className="flex items-center space-x-2">
                      <input
                        type="checkbox"
                        checked={selectedCategories.includes(category.id)}
                        onChange={() => toggleCategory(category.id)}
                        className="rounded border-input text-primary focus:ring-ring"
                      />
                      <div 
                        className="w-3 h-3 rounded-full"
                        style={{ backgroundColor: category.color }}
                      />
                      <span className="text-sm">{categoryDisplayName(t, category.name)}</span>
                    </label>
                  ))}
                </div>
              </div>
            </>
          )}

          {/* Export Buttons */}
          <DialogFooter>
            <Button
              onClick={() => handleExport('csv')}
              disabled={isExporting}
              className="gap-2"
              variant="outline"
            >
              <FileTextIcon className="h-4 w-4" />
              {isExporting ? t("ui.exportData.exporting") : `${t("export")} CSV`}
            </Button>
            <Button
              onClick={() => handleExport('excel')}
              disabled={isExporting}
              className="gap-2"
            >
              <TableIcon className="h-4 w-4" />
              {isExporting ? t("ui.exportData.exporting") : `${t("export")} Excel`}
            </Button>
          </DialogFooter>
        </div>
      </DialogContent>
    </Dialog>
  );
};