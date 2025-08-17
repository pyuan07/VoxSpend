import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "../ui/button";
import { Input } from "../ui/input";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from "../ui/dialog";
import { DateRangePicker } from "../ui/date-range-picker";
import { analyticsService, ExportParams } from "../../services/api/analyticsService";
import { useCategoryStore } from "../../stores/categoryStore";
import { DownloadIcon, FileTextIcon, TableIcon } from "lucide-react";
import { useToast } from "../../hooks/use-toast";
import { DateRange } from "react-day-picker";

export const ExportTransactions = () => {
  const { t } = useTranslation();
  const [isOpen, setIsOpen] = useState(false);
  const [isExporting, setIsExporting] = useState(false);
  const [dateRange, setDateRange] = useState<DateRange | undefined>();
  const [selectedCategories, setSelectedCategories] = useState<number[]>([]);
  const [searchTerm, setSearchTerm] = useState("");

  const { categories } = useCategoryStore();
  const { toast } = useToast();
  
  // Helper function to translate category names
  const getCategoryDisplayName = (categoryName: string) => {
    if (!categoryName) return '';
    
    // Convert to lowercase, replace & with 'and', then remove spaces/special characters for translation key
    const key = categoryName.toLowerCase()
      .replace(/&/g, 'and')
      .replace(/[^a-z0-9]/g, '');
    
    // Try to get translation, with fallback to original name
    const translatedName = t(`categoryNames.${key}`, { defaultValue: categoryName });
    
    return translatedName;
  };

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
          title: t('success'),
          description: "Your transactions have been exported to CSV format.",
        });
      } else {
        await analyticsService.exportToExcel(params);
        toast({
          title: t('success'), 
          description: "Your transactions have been exported to Excel format.",
        });
      }

      setIsOpen(false);
    } catch (error) {
      toast({
        title: t('error'),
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
          {t('export')}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t('export')} {t('transactions')}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          <div>
            <label className="text-sm font-medium text-foreground">{t('dateRange')} (Optional)</label>
            <DateRangePicker
              dateRange={dateRange}
              onRangeChange={setDateRange}
              className="w-full mt-1"
            />
          </div>

          <div>
            <label className="text-sm font-medium text-foreground">{t('search')} (Optional)</label>
            <Input
              type="text"
              placeholder="Filter by description, notes, etc."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="w-full mt-1"
            />
          </div>

          <div>
            <label className="text-sm font-medium text-foreground">{t('category')} (Optional)</label>
            <div className="mt-2 max-h-32 overflow-y-auto space-y-1">
              {categories.map(category => (
                <label key={category.id} className="flex items-center space-x-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={selectedCategories.includes(category.id)}
                    onChange={() => toggleCategory(category.id)}
                    className="rounded border-border text-primary focus:ring-primary"
                  />
                  <div 
                    className="w-3 h-3 rounded-full"
                    style={{ backgroundColor: category.color }}
                  />
                  <span className="text-sm text-foreground">{getCategoryDisplayName(category.name)}</span>
                </label>
              ))}
            </div>
          </div>
          <div className="flex gap-3 pt-4">
            <Button
              onClick={() => handleExport('csv')}
              disabled={isExporting}
              className="flex-1 gap-2"
              variant="outline"
            >
              <FileTextIcon className="h-4 w-4" />
              {isExporting ? t('processing') : `${t('export')} CSV`}
            </Button>
            <Button
              onClick={() => handleExport('excel')}
              disabled={isExporting}
              className="flex-1 gap-2"
            >
              <TableIcon className="h-4 w-4" />
              {isExporting ? t('processing') : `${t('export')} Excel`}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};