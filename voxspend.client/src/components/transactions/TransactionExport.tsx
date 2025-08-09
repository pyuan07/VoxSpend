import { useState } from "react";
import { Button } from "../ui/button";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from "../ui/dialog";
import { DateRangePicker } from "../ui/date-range-picker";
import { analyticsService, ExportParams } from "../../services/api/analyticsService";
import { useCategoryStore } from "../../stores/categoryStore";
import { DownloadIcon, FileTextIcon, TableIcon, FilterIcon } from "lucide-react";
import { useToast } from "../../hooks/use-toast";
import { DateRange } from "react-day-picker";
import { TransactionFilter } from "../../types";
import { dateRangeToFilterParams, parseDate } from "../../lib/dateUtils";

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
          title: "Export Successful",
          description: `Your transactions have been exported to CSV format.${useCurrentFilters ? ' Using current page filters.' : ''}`,
        });
      } else {
        await analyticsService.exportToExcel(params);
        toast({
          title: "Export Successful", 
          description: `Your transactions have been exported to Excel format.${useCurrentFilters ? ' Using current page filters.' : ''}`,
        });
      }

      setIsOpen(false);
    } catch (error) {
      console.error('Export error:', error);
      toast({
        title: "Export Failed",
        description: "There was an error exporting your transactions. Please try again.",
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
          Export
          {hasActiveFilters && useCurrentFilters && (
            <FilterIcon className="h-3 w-3 text-blue-500" />
          )}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Export Transactions</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          {/* Option to use current filters or custom */}
          {showFilterOptions && currentFilter && hasActiveFilters && (
            <div className="space-y-3 p-3 bg-blue-50 rounded-lg border border-blue-200">
              <div className="flex items-center space-x-2">
                <input
                  type="radio"
                  id="use-current-filters"
                  name="filter-option"
                  checked={useCurrentFilters}
                  onChange={() => setUseCurrentFilters(true)}
                  className="rounded border-gray-300 text-blue-600 focus:ring-blue-500"
                />
                <label htmlFor="use-current-filters" className="text-sm font-medium text-blue-800">
                  Use Current Page Filters
                </label>
              </div>
              {useCurrentFilters && (
                <div className="text-xs text-blue-600 pl-6">
                  <div>Export will include the same filters you're currently viewing:</div>
                  <ul className="list-disc list-inside mt-1 space-y-1">
                    {currentFilter.searchTerm && <li>Search: "{currentFilter.searchTerm}"</li>}
                    {currentFilter.categoryIds && currentFilter.categoryIds.length > 0 && (
                      <li>Categories: {currentFilter.categoryIds.length} selected</li>
                    )}
                    {currentFilter.startDate && currentFilter.endDate && (
                      <li>Date range: {currentFilter.startDate} to {currentFilter.endDate}</li>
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
                  className="rounded border-gray-300 text-blue-600 focus:ring-blue-500"
                />
                <label htmlFor="use-custom-filters" className="text-sm font-medium text-blue-800">
                  Use Custom Export Filters
                </label>
              </div>
            </div>
          )}

          {/* Custom filter options (shown when useCurrentFilters is false or no current filters) */}
          {(!useCurrentFilters || !hasActiveFilters) && (
            <>
              {/* Date Range */}
              <div>
                <label className="text-sm font-medium">Date Range (Optional)</label>
                <DateRangePicker
                  dateRange={dateRange}
                  onRangeChange={setDateRange}
                  className="w-full mt-1"
                />
              </div>

              {/* Search Term */}
              <div>
                <label className="text-sm font-medium">Search Term (Optional)</label>
                <input
                  type="text"
                  placeholder="Filter by description, notes, etc."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="w-full mt-1 px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>

              {/* Categories */}
              <div>
                <label className="text-sm font-medium">Categories (Optional)</label>
                <div className="mt-2 max-h-32 overflow-y-auto space-y-1">
                  {categories.map(category => (
                    <label key={category.id} className="flex items-center space-x-2">
                      <input
                        type="checkbox"
                        checked={selectedCategories.includes(category.id)}
                        onChange={() => toggleCategory(category.id)}
                        className="rounded border-gray-300 text-blue-600 focus:ring-blue-500"
                      />
                      <div 
                        className="w-3 h-3 rounded-full"
                        style={{ backgroundColor: category.color }}
                      />
                      <span className="text-sm">{category.name}</span>
                    </label>
                  ))}
                </div>
              </div>
            </>
          )}

          {/* Export Buttons */}
          <div className="flex gap-3 pt-4">
            <Button
              onClick={() => handleExport('csv')}
              disabled={isExporting}
              className="flex-1 gap-2"
              variant="outline"
            >
              <FileTextIcon className="h-4 w-4" />
              {isExporting ? 'Exporting...' : 'Export CSV'}
            </Button>
            <Button
              onClick={() => handleExport('excel')}
              disabled={isExporting}
              className="flex-1 gap-2"
            >
              <TableIcon className="h-4 w-4" />
              {isExporting ? 'Exporting...' : 'Export Excel'}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};