import { ChevronLeft, ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { NativeSelect } from "@/components/ui/native-select";
import { useTranslation } from "react-i18next";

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

  // Step one month at a time; the selects are for jumping further.
  const step = (delta: number) => {
    const date = new Date(selectedYear, selectedMonth - 1 + delta, 1);
    onMonthChange(date.getFullYear(), date.getMonth() + 1);
  };

  // Keep the selected year listed even when it's outside the default five-year window.
  const yearOptions = years.includes(selectedYear) ? years : [...years, selectedYear].sort((a, b) => a - b);

  return (
    <div className="flex items-center gap-1.5">
      <Button
        type="button"
        variant="outline"
        size="icon"
        onClick={() => step(-1)}
        aria-label={t('calendarPage.previousMonth')}
      >
        <ChevronLeft className="h-4 w-4" aria-hidden />
      </Button>
      <NativeSelect
        value={selectedMonth}
        onChange={(e) => handleMonthChange(Number.parseInt(e.target.value, 10))}
        aria-label={t('ux.month')}
        className="w-36"
      >
        {months.map(month => (
          <option key={month.value} value={month.value}>{month.label}</option>
        ))}
      </NativeSelect>
      <NativeSelect
        value={selectedYear}
        onChange={(e) => handleYearChange(Number.parseInt(e.target.value, 10))}
        aria-label={t('ux.year')}
        className="w-24"
      >
        {yearOptions.map(year => (
          <option key={year} value={year}>{year}</option>
        ))}
      </NativeSelect>
      <Button
        type="button"
        variant="outline"
        size="icon"
        onClick={() => step(1)}
        aria-label={t('calendarPage.nextMonth')}
      >
        <ChevronRight className="h-4 w-4" aria-hidden />
      </Button>
    </div>
  );
};

export default MonthSelector;