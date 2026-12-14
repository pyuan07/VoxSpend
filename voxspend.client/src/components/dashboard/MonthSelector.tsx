import { useState } from "react";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import { useTranslation } from "react-i18next";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import {
  currentYearMonth,
  formatYearMonth,
  isSameMonth,
  shortMonthNames,
  stepMonth,
  type YearMonth,
} from "@/lib/monthNav";
import { cn } from "@/lib/utils";

interface MonthSelectorProps {
  selectedYear: number;
  selectedMonth: number;
  onMonthChange: (year: number, month: number) => void;
}

const stepButton =
  "flex h-9 w-9 shrink-0 items-center justify-center text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring";

/**
 * One compact pill: ‹ Dec 2026 ›. The arrows step a month; the label opens a month grid
 * (with a year stepper and "This month") for jumping further.
 */
const MonthSelector = ({ selectedYear, selectedMonth, onMonthChange }: MonthSelectorProps) => {
  const { t, i18n } = useTranslation();
  const [open, setOpen] = useState(false);
  const selected: YearMonth = { year: selectedYear, month: selectedMonth };
  // The year shown in the grid; it can differ from the selection while browsing
  const [gridYear, setGridYear] = useState(selectedYear);
  const today = currentYearMonth();
  const label = formatYearMonth(selected, i18n.language);

  const go = (target: YearMonth) => onMonthChange(target.year, target.month);

  const handleOpenChange = (next: boolean) => {
    if (next) setGridYear(selectedYear);
    setOpen(next);
  };

  const pick = (target: YearMonth) => {
    go(target);
    setOpen(false);
  };

  return (
    <div className="inline-flex h-9 items-stretch overflow-hidden rounded-lg border border-input bg-card shadow-sm">
      <button
        type="button"
        className={stepButton}
        onClick={() => go(stepMonth(selected, -1))}
        aria-label={t("calendarPage.previousMonth")}
      >
        <ChevronLeft className="h-4 w-4" aria-hidden />
      </button>

      <Popover open={open} onOpenChange={handleOpenChange}>
        <PopoverTrigger asChild>
          <button
            type="button"
            className="flex min-w-[7.5rem] items-center justify-center gap-1.5 border-x border-border px-3 text-sm font-medium tabular-nums text-foreground transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring"
            aria-label={t("ux.monthPicker.open", { month: formatYearMonth(selected, i18n.language, "long") })}
          >
            <CalendarDays className="h-4 w-4 text-muted-foreground" aria-hidden />
            {label}
          </button>
        </PopoverTrigger>
        <PopoverContent align="end" collisionPadding={8} className="w-64 p-3">
          <div className="mb-2 flex items-center justify-between">
            <button
              type="button"
              className={cn(stepButton, "h-8 w-8 rounded-md")}
              onClick={() => setGridYear(gridYear - 1)}
              aria-label={t("ux.monthPicker.previousYear")}
            >
              <ChevronLeft className="h-4 w-4" aria-hidden />
            </button>
            <span className="text-sm font-semibold tabular-nums" aria-live="polite">
              {gridYear}
            </span>
            <button
              type="button"
              className={cn(stepButton, "h-8 w-8 rounded-md")}
              onClick={() => setGridYear(gridYear + 1)}
              aria-label={t("ux.monthPicker.nextYear")}
            >
              <ChevronRight className="h-4 w-4" aria-hidden />
            </button>
          </div>

          <div className="grid grid-cols-3 gap-1">
            {shortMonthNames(i18n.language).map((name, index) => {
              const target = { year: gridYear, month: index + 1 };
              const isSelected = isSameMonth(target, selected);
              const isToday = isSameMonth(target, today);
              return (
                <button
                  key={name}
                  type="button"
                  onClick={() => pick(target)}
                  aria-pressed={isSelected}
                  aria-label={formatYearMonth(target, i18n.language, "long")}
                  className={cn(
                    "h-9 rounded-md text-sm transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                    isSelected
                      ? "bg-primary font-medium text-primary-foreground"
                      : "text-foreground hover:bg-muted",
                    !isSelected && isToday && "font-semibold text-primary"
                  )}
                >
                  {name}
                </button>
              );
            })}
          </div>

          {!isSameMonth(selected, today) && (
            <button
              type="button"
              onClick={() => pick(today)}
              className="mt-2 w-full rounded-md py-1.5 text-sm font-medium text-primary transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              {t("ux.monthPicker.thisMonth")}
            </button>
          )}
        </PopoverContent>
      </Popover>

      <button
        type="button"
        className={stepButton}
        onClick={() => go(stepMonth(selected, 1))}
        aria-label={t("calendarPage.nextMonth")}
      >
        <ChevronRight className="h-4 w-4" aria-hidden />
      </button>
    </div>
  );
};

export default MonthSelector;
