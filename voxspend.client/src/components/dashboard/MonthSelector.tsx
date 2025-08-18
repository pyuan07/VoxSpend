import { useTranslation } from "react-i18next";
import { ChevronDownIcon } from "@heroicons/react/24/outline";

interface MonthSelectorProps {
  selectedYear: number;
  selectedMonth: number;
  onMonthChange: (year: number, month: number) => void;
}

const MonthSelector = ({ selectedYear, selectedMonth, onMonthChange }: MonthSelectorProps) => {
  const { t } = useTranslation();

  const months = [
    { value: 1, label: t('months.january', 'January') },
    { value: 2, label: t('months.february', 'February') },
    { value: 3, label: t('months.march', 'March') },
    { value: 4, label: t('months.april', 'April') },
    { value: 5, label: t('months.may', 'May') },
    { value: 6, label: t('months.june', 'June') },
    { value: 7, label: t('months.july', 'July') },
    { value: 8, label: t('months.august', 'August') },
    { value: 9, label: t('months.september', 'September') },
    { value: 10, label: t('months.october', 'October') },
    { value: 11, label: t('months.november', 'November') },
    { value: 12, label: t('months.december', 'December') },
  ];

  const currentYear = new Date().getFullYear();
  const years = Array.from({ length: 5 }, (_, i) => currentYear - 2 + i);

  const handleYearChange = (year: number) => {
    onMonthChange(year, selectedMonth);
  };

  const handleMonthChange = (month: number) => {
    onMonthChange(selectedYear, month);
  };

  return (
    <div className="flex gap-4 items-center">
      <div className="flex gap-2">
        {/* Year Selector */}
        <div className="relative">
          <select
            value={selectedYear}
            onChange={(e) => handleYearChange(parseInt(e.target.value))}
            className="appearance-none bg-background border border-border rounded-md px-3 py-2 pr-8 text-sm focus:outline-none focus:ring-2 focus:ring-primary"
            style={{ backgroundImage: 'none' }}
          >
            {years.map(year => (
              <option key={year} value={year}>{year}</option>
            ))}
          </select>
          <ChevronDownIcon className="absolute right-2 top-1/2 transform -translate-y-1/2 h-4 w-4 text-muted-foreground pointer-events-none" />
        </div>

        {/* Month Selector */}
        <div className="relative">
          <select
            value={selectedMonth}
            onChange={(e) => handleMonthChange(parseInt(e.target.value))}
            className="appearance-none bg-background border border-border rounded-md px-3 py-2 pr-8 text-sm focus:outline-none focus:ring-2 focus:ring-primary"
            style={{ backgroundImage: 'none' }}
          >
            {months.map(month => (
              <option key={month.value} value={month.value}>{month.label}</option>
            ))}
          </select>
          <ChevronDownIcon className="absolute right-2 top-1/2 transform -translate-y-1/2 h-4 w-4 text-muted-foreground pointer-events-none" />
        </div>
      </div>
    </div>
  );
};

export default MonthSelector;