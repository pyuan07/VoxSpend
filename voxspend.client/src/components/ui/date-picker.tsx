"use client"

import * as React from "react"
import { useTranslation } from "react-i18next"
import { useDateFormat } from "@/lib/dateLocale"
import { CalendarIcon } from "lucide-react"

import { cn } from "@/lib/utils"
import { Button } from "@/components/ui/button"
import { Calendar } from "@/components/ui/calendar"
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"

// Define a custom interface instead of extending HTMLAttributes
interface DatePickerProps {
  id?: string;
  /** Ids naming the button; include the button's own id to keep the chosen date in its name. */
  "aria-labelledby"?: string;
  className?: string;
  date?: Date;
  onSelect: (date: Date) => void;
}

export function DatePicker({
  id,
  "aria-labelledby": ariaLabelledBy,
  className,
  date,
  onSelect,
}: DatePickerProps) {
  const [selectedDate, setSelectedDate] = React.useState<Date | undefined>(date)
  const [open, setOpen] = React.useState(false)
  const { formatDate } = useDateFormat()
  const { t } = useTranslation();

  // Update internal state when prop changes
  React.useEffect(() => {
    if (date !== undefined) {
      setSelectedDate(date);
    }
  }, [date]);

  // Handle date selection
  const handleSelect = (date: Date | undefined) => {
    setSelectedDate(date);
    if (date && onSelect) {
      onSelect(date);
      setOpen(false);
    }
  };

  return (
    <div className={cn("grid gap-2", className)}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            id={id}
            aria-labelledby={ariaLabelledBy}
            variant={"outline"}
            className={cn(
              "w-full justify-start text-left font-normal",
              !selectedDate && "text-muted-foreground"
            )}
          >
            <CalendarIcon className="mr-2 h-4 w-4" aria-hidden />
            {selectedDate ? formatDate(selectedDate, { dateStyle: "long" }) : <span>{t("ui.common.pickDate")}</span>}
          </Button>
        </PopoverTrigger>
        <PopoverContent className="w-auto p-0" align="start">
          <Calendar
            mode="single"
            selected={selectedDate}
            onSelect={handleSelect}
            initialFocus
          />
        </PopoverContent>
      </Popover>
    </div>
  )
}
