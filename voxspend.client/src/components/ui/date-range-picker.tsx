"use client"

import * as React from "react"
import { useTranslation } from "react-i18next"
import { 
  addDays, 
  addMonths,
  startOfDay,
  endOfDay,
  startOfWeek, 
  endOfWeek,
  startOfMonth,
  endOfMonth,
} from "date-fns"
import { CalendarIcon } from "lucide-react"
import { DateRange } from "react-day-picker"

import { cn } from "@/lib/utils"
import { useDateFormat } from "@/lib/dateLocale"
import { Button } from "@/components/ui/button"
import { Calendar } from "@/components/ui/calendar"
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"

interface DateRangePickerProps extends React.HTMLAttributes<HTMLDivElement> {
  dateRange?: DateRange;
  onRangeChange?: (range: DateRange | undefined) => void;
  /** Id of the trigger button. */
  triggerId?: string;
  /** Id of a visible label; the trigger is then named "<label> <current range>". */
  labelId?: string;
}

type PresetRange = {
  name: string;
  range: DateRange;
}

/** Whether the viewport is at least `px` wide, kept up to date on resize. */
function useMinWidth(px: number) {
  const query = `(min-width: ${px}px)`
  return React.useSyncExternalStore(
    (onChange) => {
      const media = window.matchMedia(query)
      media.addEventListener("change", onChange)
      return () => media.removeEventListener("change", onChange)
    },
    () => window.matchMedia(query).matches,
    () => true
  )
}

export function DateRangePicker({
  className,
  dateRange,
  onRangeChange,
  triggerId = "date",
  labelId,
}: Readonly<DateRangePickerProps>) {
  const { formatDate } = useDateFormat()
  // Two months side by side only where they fit; phones get one.
  const twoMonths = useMinWidth(640)
  const { t } = useTranslation();
  const [date, setDate] = React.useState<DateRange | undefined>(dateRange);
  
  const [open, setOpen] = React.useState(false);

  // Get preset date ranges
  const presets: PresetRange[] = React.useMemo(() => [
    {
      name: t("ui.common.today"),
      range: {
        from: startOfDay(new Date()),
        to: endOfDay(new Date()),
      },
    },
    {
      name: t("ui.common.yesterday"),
      range: {
        from: startOfDay(addDays(new Date(), -1)),
        to: endOfDay(addDays(new Date(), -1)),
      },
    },
    {
      name: t("ui.common.thisWeek"),
      range: {
        from: startOfWeek(new Date(), { weekStartsOn: 1 }),
        to: endOfWeek(new Date(), { weekStartsOn: 1 }),
      },
    },
    {
      name: t("ui.common.thisMonth"),
      range: {
        from: startOfMonth(new Date()),
        to: endOfMonth(new Date()),
      },
    },
    {
      name: t("ui.common.lastMonth"),
      range: {
        from: startOfMonth(addMonths(new Date(), -1)),
        to: endOfMonth(addMonths(new Date(), -1)),
      },
    },
  ], [t]);

  // Update internal state when prop changes
  React.useEffect(() => {
    if (dateRange !== undefined) {
      setDate(dateRange);
    }
  }, [dateRange]);

  // Handle date changes
  const handleDateChange = (newDate: DateRange | undefined) => {
    setDate(newDate);
    if (onRangeChange) {
      onRangeChange(newDate);
    }
  };

  // Apply the preset and close the popover
  const handlePresetClick = (preset: PresetRange) => {
    handleDateChange(preset.range);
    setOpen(false);
  };

  // Check if a preset is selected
  const isPresetSelected = (preset: PresetRange) => {
    if (!date?.from || !date?.to || !preset.range.from || !preset.range.to) return false;
    
    return (
      preset.range.from.toDateString() === date.from.toDateString() && 
      preset.range.to.toDateString() === date.to.toDateString()
    );
  };

  return (
    <div className={cn("grid gap-2", className)}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            id={triggerId}
            aria-labelledby={labelId ? `${labelId} ${triggerId}` : undefined}
            variant={"outline"}
            className={cn(
              "w-full justify-start text-left font-normal",
              !date && "text-muted-foreground"
            )}
          >
            <CalendarIcon className="mr-2 h-4 w-4" />
            {date?.from ? (
              date.to ? (
                <>
                  {formatDate(date.from, { dateStyle: "medium" })} -{" "}
                  {formatDate(date.to, { dateStyle: "medium" })}
                </>
              ) : (
                formatDate(date.from, { dateStyle: "medium" })
              )
            ) : (
              <span>{t("ui.common.allDates")}</span>
            )}
          </Button>
        </PopoverTrigger>
        <PopoverContent className="w-auto max-w-[calc(100vw-1rem)] p-0" align="start" collisionPadding={8}>
          <div className="border-b border-border p-3">
            <div className="flex flex-wrap gap-2">
              <Button
                size="sm"
                variant={!date ? "default" : "outline"}
                onClick={() => {
                  handleDateChange(undefined);
                  setOpen(false);
                }}
                className="text-xs"
              >
                {t("ui.common.allDates")}
              </Button>
              {presets.map((preset) => (
                <Button
                  key={preset.name}
                  size="sm"
                  variant={isPresetSelected(preset) ? "default" : "outline"}
                  onClick={() => handlePresetClick(preset)}
                  className="text-xs"
                >
                  {preset.name}
                </Button>
              ))}
            </div>
          </div>
          <Calendar
            mode="range"
            defaultMonth={date?.from}
            selected={date}
            onSelect={handleDateChange}
            numberOfMonths={twoMonths ? 2 : 1}
          />
        </PopoverContent>
      </Popover>
    </div>
  )
}
