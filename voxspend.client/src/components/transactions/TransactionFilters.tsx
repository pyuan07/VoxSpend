import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { Account, TransactionFilter, TransactionType } from "../../types";
import { NativeSelect } from "@/components/ui/native-select";
import { Button } from "@/components/ui/button";
import { DateRangePicker } from "@/components/ui/date-range-picker";
import { Filter, ArrowDown, ArrowUp } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";

interface TransactionFiltersProps {
  filter: TransactionFilter;
  accounts: Account[];
  onFilterChange: (_name: string, _value: string | number | boolean | undefined) => void;
  onDateRangeChange: (_range: DateRange | undefined) => void;
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  isOpen?: boolean;
  onOpenChange?: (_open: boolean) => void;
  /** Resets every filter (and the search box); shown as "Clear filters" when any are set. */
  onClearFilters?: () => void;
}

/**
 * "Filters" button and sheet for the transaction list: type, account, categories, date range and sort order.
 * Search lives on the page itself (TransactionSearch), so it's always one tap away.
 */
export const TransactionFilters = ({
  filter,
  accounts,
  onFilterChange,
  onDateRangeChange,
  dateRange,
  onOpenCategoryModal,
  isOpen,
  onOpenChange,
  onClearFilters,
}: TransactionFiltersProps) => {
  const { t } = useTranslation();
  const categoryCount = filter.categoryIds?.length ?? 0;
  const activeFilterCount = [
    categoryCount > 0,
    dateRange?.from || dateRange?.to,
    filter.type !== undefined,
    filter.accountId !== undefined,
    filter.tagId !== undefined,
  ].filter(Boolean).length;
  const hasActiveFilters = activeFilterCount > 0;

  const fieldProps = { filter, accounts, onFilterChange, onDateRangeChange, dateRange, onOpenCategoryModal, categoryCount };

  return (
    <>
    {/* Desktop: the filters sit in the page header, no dialog to open */}
    <fieldset className="m-0 hidden min-w-0 items-center gap-2 border-0 p-0 xl:flex" aria-label={t("ui.common.filters")}>
      <FilterFields idPrefix="bar" inline {...fieldProps} />
      {onClearFilters && hasActiveFilters && (
        <Button type="button" variant="ghost" size="sm" onClick={onClearFilters}>
          {t("ux.clearFilters")}
        </Button>
      )}
    </fieldset>
    <Dialog open={isOpen} onOpenChange={onOpenChange}>
      <DialogTrigger asChild>
        <Button variant="outline" className="gap-2 xl:hidden">
          <Filter className="h-4 w-4" aria-hidden />
          {t("ui.common.filters")}
          {hasActiveFilters && (
            <span className="ml-1 rounded-full bg-primary px-1.5 py-0.5 text-xs text-primary-foreground">
              {t("ux.activeFilterCount", { count: activeFilterCount })}
            </span>
          )}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("ui.common.filters")}</DialogTitle>
          <DialogDescription className="sr-only">{t("adjustFiltersToFindTransactions")}</DialogDescription>
        </DialogHeader>

        <FilterFields idPrefix="sheet" {...fieldProps} />

        <DialogFooter>
          {onClearFilters && (
            <Button type="button" variant="outline" onClick={onClearFilters} disabled={!hasActiveFilters}>
              {t("ux.clearFilters")}
            </Button>
          )}
          <Button type="button" onClick={() => onOpenChange?.(false)}>
            {t("ux.done")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
    </>
  );
};

interface FilterFieldsProps {
  idPrefix: string;
  /** One row of compact controls without visible labels (desktop header) instead of a labelled column. */
  inline?: boolean;
  filter: TransactionFilter;
  accounts: Account[];
  onFilterChange: TransactionFiltersProps["onFilterChange"];
  onDateRangeChange: TransactionFiltersProps["onDateRangeChange"];
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  categoryCount: number;
}

/** Type, account, category, date range and sort order: in the filter sheet (phones) or inline in the page header (desktop). */
const FilterFields = ({
  idPrefix,
  inline = false,
  filter,
  accounts,
  onFilterChange,
  onDateRangeChange,
  dateRange,
  onOpenCategoryModal,
  categoryCount,
}: FilterFieldsProps) => {
  const { t } = useTranslation();
  const id = (name: string) => `${idPrefix}-transaction-${name}`;
  const labelClass = inline ? "sr-only" : "mb-2 block text-sm font-medium text-foreground";

  return (
        <div className={inline ? "flex items-center gap-2" : "flex flex-col gap-4"}>
          <div>
            <label htmlFor={id("type")} className={labelClass}>
              {t("type")}
            </label>
            <NativeSelect
              id={id("type")}
              value={filter.type ?? ""}
              onChange={(e) => onFilterChange("type", e.target.value === "" ? undefined : Number(e.target.value))}
              className={inline ? "w-32" : undefined}
            >
              <option value="">{t("ux.allTypes")}</option>
              <option value={TransactionType.Expense}>{t("expense")}</option>
              <option value={TransactionType.Income}>{t("income")}</option>
            </NativeSelect>
          </div>

          {(accounts.length > 1 || filter.accountId !== undefined) && (
            <div>
              <label htmlFor={id("account")} className={labelClass}>
                {t("account")}
              </label>
              <NativeSelect
                id={id("account")}
                value={filter.accountId ?? ""}
                onChange={(e) => onFilterChange("accountId", e.target.value === "" ? undefined : Number(e.target.value))}
                className={inline ? "w-40" : undefined}
              >
                <option value="">{t("ux.allAccounts")}</option>
                {accounts.map((account) => (
                  <option key={account.id} value={account.id}>
                    {account.name}
                  </option>
                ))}
              </NativeSelect>
            </div>
          )}

      {/* Buttons: named "<label> <current value>" via aria-labelledby, since <label for> would hide the value */}
          <div>
            <span id={id("category-label")} className={labelClass}>
              {t("category")}
            </span>
            <Button
              id={id("category-filter")}
              aria-labelledby={`${id("category-label")} ${id("category-filter")}`}
              variant="outline"
              className={inline ? "gap-2" : "w-full justify-between"}
              onClick={onOpenCategoryModal}
            >
              <span>{categoryCount > 0 ? `${categoryCount} ${t("selected")}` : t("ux.allCategories")}</span>
              <Filter className="ml-2 h-4 w-4" aria-hidden />
            </Button>
          </div>

          <div>
            <span id={id("date-label")} className={labelClass}>
              {t("dateRange")}
            </span>
            <DateRangePicker
              triggerId={id("date-filter")}
              labelId={id("date-label")}
              dateRange={dateRange}
              onRangeChange={onDateRangeChange}
              className={inline ? "w-56" : "w-full"}
            />
          </div>

          <div>
            <span id={id("sort-label")} className={labelClass}>
              {t("orderByDate")}
            </span>
            <Button
              id={id("sort")}
              aria-labelledby={`${id("sort-label")} ${id("sort")}`}
              variant="outline"
              onClick={() => onFilterChange("sortDescending", !filter.sortDescending)}
              className={inline ? "" : "w-full justify-center"}
            >
              {filter.sortDescending ? t("ux.newestFirst") : t("ux.oldestFirst")}
              {filter.sortDescending ? (
                <ArrowDown className="ml-1.5 h-4 w-4" aria-hidden="true" />
              ) : (
                <ArrowUp className="ml-1.5 h-4 w-4" aria-hidden="true" />
              )}
            </Button>
          </div>
        </div>

  );
};
