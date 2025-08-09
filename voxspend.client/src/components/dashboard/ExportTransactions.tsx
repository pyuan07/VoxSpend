import { useState } from "react";
import { Button } from "../ui/button";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from "../ui/dialog";
import { DateRangePicker } from "../ui/date-range-picker";
import { analyticsService, ExportParams } from "../../services/api/analyticsService";
import { useCategoryStore } from "../../stores/categoryStore";
import { DownloadIcon, FileTextIcon, TableIcon } from "lucide-react";
import { useToast } from "../../hooks/use-toast";
import { DateRange } from "react-day-picker";

export const ExportTransactions = () => {
  const [isOpen, setIsOpen] = useState(false);
  const [isExporting, setIsExporting] = useState(false);
  const [dateRange, setDateRange] = useState<DateRange | undefined>();
  const [selectedCategories, setSelectedCategories] = useState<number[]>([]);
  const [searchTerm, setSearchTerm] = useState("");

  const { categories } = useCategoryStore();
  const { toast } = useToast();

  const handleExport = async (format: 'csv' | 'excel') => {
    setIsExporting(true);
    try {
      const params: ExportParams = {
        startDate: dateRange?.from?.toISOString().split('T')[0],
        endDate: dateRange?.to?.toISOString().split('T')[0],
        categoryIds: selectedCategories.length > 0 ? selectedCategories : undefined,
        searchTerm: searchTerm.trim() || undefined,
      };

      if (format === 'csv') {
        await analyticsService.exportToCsv(params);
        toast({
          title: "Export Successful",
          description: "Your transactions have been exported to CSV format.",
        });
      } else {
        await analyticsService.exportToExcel(params);
        toast({
          title: "Export Successful", 
          description: "Your transactions have been exported to Excel format.",
        });
      }

      setIsOpen(false);
    } catch (error) {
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

  return (
    <Dialog open={isOpen} onOpenChange={setIsOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" className="gap-2">
          <DownloadIcon className="h-4 w-4" />
          Export
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Export Transactions</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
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