import { ChevronLeft, ChevronRight, Loader2, Mic } from "lucide-react";
import React, { useCallback, useEffect, useMemo, useState } from "react";
import {
  addMonths,
  eachDayOfInterval,
  endOfMonth,
  endOfWeek,
  format,
  isSameDay,
  isSameMonth,
  startOfMonth,
  startOfWeek,
  subMonths,
} from "date-fns";
import { useTranslation } from "react-i18next";
import MainLayout from "@/components/layout/MainLayout";
import transactionService from "@/services/api/transactionService";
import { Transaction } from "@/types";
import TransactionDetail from "@/components/transactions/TransactionDetail";
import { CurrencyCode } from "@/types/currency";
import { useTransactionModals } from "@/hooks/useTransactionModals";
import { renderIcon } from "@/lib/iconRenderer";
import { TagList } from "@/components/ui/tag-badge";
import { PageHeader } from "@/components/ui/page-header";
import { Button } from "@/components/ui/button";
import { formatCurrency } from "@/lib/formatters";
import { useDateFormat } from "@/lib/dateLocale";
import { useCategoryName } from "@/components/reports/hooks";
import { useUserStore } from "@/stores/userStore";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { cn } from "@/lib/utils";
import { amountSign, amountTextClass } from "@/lib/transactionTone";
import { groupCalendarDays } from "@/lib/calendarDays";
import { analyticsService, type DayRate } from "@/services/api/analyticsService";

const dayKey = (date: Date) => format(date, "yyyy-MM-dd");

/**
 * A month grid with each day's spending, and the selected day's transactions beside it (desktop)
 * or below it (phone). Totals are in the report currency: other currencies are converted at the day's
 * rate, and what has no rate is listed and marked with a dot, but not added up.
 */
const CalendarPage: React.FC = () => {
  const { t } = useTranslation();
  const { locale, formatDate } = useDateFormat();
  const categoryName = useCategoryName();
  const currency = (useUserStore((state) => state.profile?.defaultCurrency) || "USD") as CurrencyCode;
  const openQuickAddForDate = useQuickAddStore((state) => state.openForDate);
  const savedAt = useQuickAddStore((state) => state.savedAt);

  const [month, setMonth] = useState(() => startOfMonth(new Date()));
  const [selectedDate, setSelectedDate] = useState(() => new Date());
  const [transactions, setTransactions] = useState<Transaction[]>([]);
  const [dayRates, setDayRates] = useState<DayRate[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);

  const loadMonth = useCallback(async () => {
    setLoading(true);
    setLoadError(false);
    try {
      const startDate = dayKey(startOfMonth(month));
      const endDate = dayKey(endOfMonth(month));
      // Without rates the month still loads; the page then says what isn't added up
      const ratesRequest = analyticsService.getDayRates(startDate, endDate).catch((): DayRate[] => []);
      // The API caps a page at 200 rows, so read the whole month page by page.
      const pageSize = 200;
      const allItems: Transaction[] = [];
      let page = 1;
      let totalPages = 1;

      while (page <= totalPages) {
        const response = await transactionService.getTransactions({
          startDate,
          endDate,
          pageNumber: page,
          pageSize,
        });
        allItems.push(...response.items);
        totalPages = response.pagination.totalPages;
        page += 1;
      }

      setDayRates(await ratesRequest);
      setTransactions(allItems);
    } catch (error) {
      console.error("Failed to load month data:", error);
      setLoadError(true);
    } finally {
      setLoading(false);
    }
  }, [month]);

  useEffect(() => {
    void loadMonth();
  }, [loadMonth, savedAt]);

  const {
    selectedTransaction,
    isViewModalOpen,
    isEditModalOpen,
    isSubmitting,
    handleCloseModals,
    handleTransactionClick,
    handleEditTransaction,
    handleDeleteTransaction,
    handleUpdateTransaction,
    handleCancelEdit,
    editFromDetails,
  } = useTransactionModals({
    onTransactionChange: loadMonth,
    onRemoved: (id) => setTransactions((current) => current.filter((tx) => tx.id !== id)),
  });

  const {
    days: byDay,
    converted,
    missingRates,
  } = useMemo(() => groupCalendarDays(transactions, currency, dayRates), [transactions, currency, dayRates]);

  const monthTotals = useMemo(() => {
    let income = 0;
    let expense = 0;
    byDay.forEach((day) => {
      income += day.income;
      expense += day.expense;
    });
    return { income, expense, net: income - expense };
  }, [byDay]);

  // Whole weeks, starting on the locale's first weekday (Sunday in English, Monday in Chinese).
  const weekStartsOn = locale.options?.weekStartsOn ?? 0;
  const gridDays = useMemo(
    () =>
      eachDayOfInterval({
        start: startOfWeek(startOfMonth(month), { weekStartsOn }),
        end: endOfWeek(endOfMonth(month), { weekStartsOn }),
      }),
    [month, weekStartsOn]
  );
  const weekdays = gridDays.slice(0, 7).map((day) => formatDate(day, { weekday: "short" }));

  const compact = useMemo(
    // en-US on purpose: "6.3K" fits a phone's day cell; Chinese compact notation only shortens from 万.
    () => {
      const oneDecimal = new Intl.NumberFormat("en-US", { notation: "compact", maximumFractionDigits: 1 });
      // "473.2" is cut off in a 360 px wide phone's cell; "473" fits
      return (amount: number) => oneDecimal.format(amount >= 100 && amount < 1000 ? Math.round(amount) : amount);
    },
    []
  );

  const changeMonth = (next: Date) => {
    const start = startOfMonth(next);
    setMonth(start);
    // Keep today selected when returning to the current month; otherwise the 1st.
    setSelectedDate(isSameMonth(new Date(), start) ? new Date() : start);
  };

  const selected = byDay.get(dayKey(selectedDate));
  const selectedTransactions = selected?.transactions ?? [];

  return (
    <MainLayout>
      <PageHeader title={t("calendar")} description={t("ux.calendarDescription")} />

      <div className="grid grid-cols-[minmax(0,1fr)] gap-4 lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] lg:items-start lg:gap-6">
        {/* Month */}
        <section className="rounded-xl border border-border bg-card shadow-sm" aria-label={t("calendar")}>
          <div className="flex items-center gap-2 border-b border-border p-3 sm:p-4">
            <h2 className="min-w-0 flex-1 truncate text-lg font-semibold text-foreground sm:text-xl">
              <span className="sm:hidden">{formatDate(month, { year: "numeric", month: "short" })}</span>
              <span className="hidden sm:inline">{formatDate(month, { year: "numeric", month: "long" })}</span>
            </h2>
            {loading && <Loader2 className="h-4 w-4 animate-spin text-muted-foreground" aria-hidden />}
            <Button
              variant="ghost"
              size="sm"
              className="h-9 w-9 p-0"
              onClick={() => changeMonth(subMonths(month, 1))}
              aria-label={t("calendarPage.previousMonth")}
            >
              <ChevronLeft className="h-5 w-5" />
            </Button>
            <Button variant="outline" size="sm" onClick={() => changeMonth(new Date())}>
              {t("today")}
            </Button>
            <Button
              variant="ghost"
              size="sm"
              className="h-9 w-9 p-0"
              onClick={() => changeMonth(addMonths(month, 1))}
              aria-label={t("calendarPage.nextMonth")}
            >
              <ChevronRight className="h-5 w-5" />
            </Button>
          </div>

          {/* Month totals */}
          <dl className="grid grid-cols-3 divide-x divide-border border-b border-border text-center">
            {[
              { label: t("reports.income"), value: monthTotals.income, tone: "text-income" },
              { label: t("reports.expenses"), value: monthTotals.expense, tone: "text-expense" },
              { label: t("reports.net"), value: monthTotals.net, tone: monthTotals.net < 0 ? "text-expense" : "text-foreground" },
            ].map((item) => (
              <div key={item.label} className="px-2 py-2.5">
                <dt className="text-xs text-muted-foreground">{item.label}</dt>
                <dd className={cn("truncate text-sm font-semibold tabular-nums sm:text-base", item.tone)}>
                  {formatCurrency(item.value, currency)}
                </dd>
              </div>
            ))}
          </dl>

          <div className="p-2 sm:p-4">
            <div className="grid grid-cols-7 pb-1" aria-hidden>
              {weekdays.map((day) => (
                <div key={day} className="py-1 text-center text-xs font-medium text-muted-foreground">
                  {day}
                </div>
              ))}
            </div>

            <div className="grid grid-cols-7 gap-1">
              {gridDays.map((date) => {
                const key = dayKey(date);
                const day = byDay.get(key);
                const inMonth = isSameMonth(date, month);
                const isSelected = isSameDay(date, selectedDate);
                const isToday = isSameDay(date, new Date());
                const count = day?.transactions.length ?? 0;

                return (
                  <button
                    key={key}
                    type="button"
                    aria-pressed={isSelected}
                    aria-label={`${formatDate(date, { dateStyle: "full" })}${count ? `, ${t("calendarPage.transactionCount", { count })}` : ""}`}
                    disabled={!inMonth}
                    onClick={() => setSelectedDate(date)}
                    className={cn(
                      // min-h-0: the touch-device 44px button minimum is applied through the row height instead
                      "relative flex h-14 min-h-0 min-w-0 flex-col items-center rounded-lg border p-1 text-left transition-colors sm:h-20 sm:items-stretch md:h-24",
                      inMonth ? "border-transparent hover:bg-muted/60 sm:border-border/70" : "invisible",
                      isSelected && "border-primary bg-primary/10 hover:bg-primary/10"
                    )}
                  >
                    <span
                      className={cn(
                        "flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-sm tabular-nums",
                        isToday ? "bg-primary font-semibold text-primary-foreground" : "text-foreground"
                      )}
                    >
                      {format(date, "d")}
                    </span>
                    {/* Phone: one compact figure, the day's net spending */}
                    {day && (day.expense > 0 || day.income > 0) && (
                      <span
                        className={cn(
                          "mt-auto max-w-full truncate text-[10px] font-medium leading-tight tabular-nums sm:hidden",
                          day.income > day.expense ? "text-income" : "text-expense"
                        )}
                      >
                        {day.income > day.expense ? "+" : "−"}
                        {compact(Math.abs(day.income - day.expense))}
                      </span>
                    )}
                    {/* Something happened that has no figure to show: a transfer, or an amount without a rate */}
                    {day && day.expense === 0 && day.income === 0 && (
                      <span className="mx-auto mb-1 mt-auto h-1.5 w-1.5 rounded-full bg-muted-foreground/60 sm:mx-1" aria-hidden />
                    )}
                    {/* The figures leave out an amount without a rate */}
                    {day?.missingRate && (day.expense > 0 || day.income > 0) && (
                      <span className="absolute right-1 top-1 h-1.5 w-1.5 rounded-full bg-muted-foreground/60" aria-hidden />
                    )}
                    {/* Wider screens: income and expense separately */}
                    {day && (day.expense > 0 || day.income > 0) && (
                      <span className="mt-auto hidden space-y-0.5 text-xs leading-tight tabular-nums sm:block">
                        {day.income > 0 && (
                          <span className="block truncate text-income">+{formatCurrency(day.income, currency)}</span>
                        )}
                        {day.expense > 0 && (
                          <span className="block truncate text-expense">−{formatCurrency(day.expense, currency)}</span>
                        )}
                      </span>
                    )}
                  </button>
                );
              })}
            </div>

            {loadError && (
              <div className="mt-3 flex items-center justify-between gap-3 rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive">
                <span>{t("calendarPage.loadFailed")}</span>
                <Button size="sm" variant="outline" onClick={() => void loadMonth()}>
                  {t("ui.common.tryAgain")}
                </Button>
              </div>
            )}
            {(converted || missingRates) && !loading && (
              <p className="mt-3 px-1 text-xs text-muted-foreground">
                {[converted && t("calendarPage.currencyNote", { currency }), missingRates && t("calendarPage.missingRates")]
                  .filter(Boolean)
                  .join(" ")}
              </p>
            )}
          </div>
        </section>

        {/* Selected day */}
        <section className="rounded-xl border border-border bg-card shadow-sm lg:sticky lg:top-20" aria-live="polite">
          <div className="flex items-start justify-between gap-3 border-b border-border p-4">
            <div className="min-w-0">
              <h3 className="font-semibold text-foreground">
                {formatDate(selectedDate, { weekday: "long", month: "long", day: "numeric" })}
              </h3>
              {selected && (selected.income > 0 || selected.expense > 0) && (
                <p className="mt-0.5 text-sm tabular-nums text-muted-foreground">
                  {selected.income > 0 && <span className="mr-3 text-income">+{formatCurrency(selected.income, currency)}</span>}
                  {selected.expense > 0 && <span className="text-expense">−{formatCurrency(selected.expense, currency)}</span>}
                </p>
              )}
            </div>
            {selectedTransactions.length > 0 && (
              <Button
                size="sm"
                variant="outline"
                className="shrink-0 gap-1.5"
                onClick={() => openQuickAddForDate(dayKey(selectedDate))}
                aria-label={t("ux.recordForDay", { date: formatDate(selectedDate, { dateStyle: "medium" }) })}
              >
                <Mic className="h-4 w-4" aria-hidden />
                {t("nav.record")}
              </Button>
            )}
          </div>

          {selectedTransactions.length === 0 ? (
            <div className="flex flex-col items-center gap-3 px-4 py-8 text-center">
              <p className="text-sm text-muted-foreground">{t("calendarPage.noTransactions")}</p>
              <Button size="sm" variant="outline" className="gap-2" onClick={() => openQuickAddForDate(dayKey(selectedDate))}>
                <Mic className="h-4 w-4" aria-hidden />
                {t("nav.record")}
              </Button>
            </div>
          ) : (
            <ul className="divide-y divide-border">
              {selectedTransactions.map((tx) => {
                return (
                  <li key={tx.id}>
                    <button
                      type="button"
                      onClick={() => handleTransactionClick(tx)}
                      className="flex w-full items-center gap-3 px-4 py-3 text-left transition-colors hover:bg-muted/50"
                    >
                      <span
                        className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-white"
                        style={{ backgroundColor: tx.categoryColor || "#9ca3af" }}
                      >
                        {renderIcon(tx.categoryIcon, tx.type, "h-4 w-4 text-white")}
                      </span>
                      <span className="min-w-0 flex-1">
                        <span className="block truncate text-sm font-medium text-foreground">{tx.description}</span>
                        <span className="block truncate text-xs text-muted-foreground">
                          {categoryName(tx.categoryName)} · {formatDate(tx.transactionDate, { timeStyle: "short" })}
                        </span>
                        {tx.tags && tx.tags.length > 0 && (
                          <span className="mt-1 block">
                            <TagList tags={tx.tags} maxVisible={2} size="sm" showIcon={false} />
                          </span>
                        )}
                      </span>
                      <span className={cn("shrink-0 text-sm font-semibold tabular-nums", amountTextClass(tx.type))}>
                        {amountSign(tx.type)}
                        {formatCurrency(tx.amount, tx.currency as CurrencyCode)}
                      </span>
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
        </section>
      </div>

      <TransactionDetail
        transaction={selectedTransaction || undefined}
        isOpen={isViewModalOpen}
        onClose={handleCloseModals}
        onEdit={handleEditTransaction}
        onDelete={handleDeleteTransaction}
        editing={isEditModalOpen}
        editFromDetails={editFromDetails}
        onSubmitEdit={handleUpdateTransaction}
        onCancelEdit={handleCancelEdit}
        isSubmitting={isSubmitting}
      />
    </MainLayout>
  );
};

export default CalendarPage;
