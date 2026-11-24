import { memo } from "react";
import { useTranslation } from "react-i18next";
import { AlertTriangleIcon, MinusIcon, PlusIcon, Trash2Icon } from "lucide-react";
import { cn } from "@/lib/utils";
import { Account, Category, CurrencyCode, TransactionType } from "@/types";
import { TransactionDraft, datePart, fallbackCategoryId, isValidDraft, needsReview, withDate } from "./drafts";

interface DraftCardProps {
  draft: TransactionDraft;
  categories: Category[];
  accounts: Account[];
  showErrors: boolean;
  onChange: (_draft: TransactionDraft) => void;
  onRemove: (_key: string) => void;
}

const CURRENCIES = Object.values(CurrencyCode);

const fieldClass =
  "h-10 w-full min-w-0 rounded-md border border-input bg-background px-2.5 text-sm text-foreground " +
  "focus:outline-none focus:ring-2 focus:ring-ring focus:border-transparent";

const categoryKey = (name: string) => name.toLowerCase().replace(/&/g, "and").replace(/[^a-z0-9]/g, "");

/** One editable transaction. Every field can be changed in place, so there is no separate edit screen. */
const DraftCard = ({ draft, categories, accounts, showErrors, onChange, onRemove }: DraftCardProps) => {
  const { t } = useTranslation();
  const isIncome = draft.type === TransactionType.Income;
  const unsure = needsReview(draft);
  const invalid = showErrors && !isValidDraft(draft);
  const categoriesOfType = categories.filter((c) => c.type === draft.type);

  let stateClass = "border-border";
  if (invalid) stateClass = "border-destructive/60 bg-destructive/5";
  else if (unsure) stateClass = "border-warning/60 bg-warning/5";

  // Any edit means the user has looked at it, so the "please check" flag goes away.
  const update = (changes: Partial<TransactionDraft>) => onChange({ ...draft, ...changes, confidence: undefined });

  const toggleType = () => {
    const type = isIncome ? TransactionType.Expense : TransactionType.Income;
    const categoryStillFits = categories.some((c) => c.id === draft.categoryId && c.type === type);
    update({ type, categoryId: categoryStillFits ? draft.categoryId : fallbackCategoryId(categories, type) });
  };

  return (
    <div
      data-testid="draft-card"
      className={cn("space-y-2 rounded-xl border bg-card p-3 shadow-sm transition-colors", stateClass)}
    >
      <div className="flex items-center gap-2">
        <button
          type="button"
          onClick={toggleType}
          title={isIncome ? t("switchToExpense") : t("switchToIncome")}
          aria-label={isIncome ? t("switchToExpense") : t("switchToIncome")}
          className={cn(
            "flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-white transition-transform active:scale-95",
            isIncome ? "bg-income" : "bg-expense"
          )}
        >
          {isIncome ? <PlusIcon className="h-4 w-4" /> : <MinusIcon className="h-4 w-4" />}
        </button>
        <input
          className={fieldClass}
          value={draft.description}
          placeholder={t("description")}
          aria-label={t("description")}
          maxLength={200}
          onChange={(e) => update({ description: e.target.value })}
        />
        <button
          type="button"
          onClick={() => onRemove(draft.key)}
          aria-label={t("remove")}
          title={t("remove")}
          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-muted-foreground transition-colors hover:bg-destructive/10 hover:text-destructive"
        >
          <Trash2Icon className="h-4 w-4" />
        </button>
      </div>

      <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        <div className="flex min-w-0 gap-1">
          <input
            className={cn(
              fieldClass,
              "text-right font-semibold tabular-nums",
              isIncome ? "text-income" : "text-expense",
              invalid && draft.amount <= 0 && "border-destructive"
            )}
            type="number"
            inputMode="decimal"
            min="0"
            step="0.01"
            value={draft.amount || ""}
            placeholder="0.00"
            aria-label={t("amount")}
            onChange={(e) => update({ amount: Math.abs(Number.parseFloat(e.target.value)) || 0 })}
          />
          <select
            className={cn(fieldClass, "w-[4.25rem] shrink-0 px-1 text-xs")}
            value={draft.currency}
            aria-label={t("currency")}
            onChange={(e) => update({ currency: e.target.value as CurrencyCode })}
          >
            {CURRENCIES.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
        </div>
        <select
          className={fieldClass}
          value={draft.categoryId || ""}
          aria-label={t("category")}
          onChange={(e) => update({ categoryId: Number(e.target.value) })}
        >
          {categoriesOfType.map((c) => (
            <option key={c.id} value={c.id}>
              {t(`categoryNames.${categoryKey(c.name)}`, { defaultValue: c.name })}
            </option>
          ))}
        </select>
        <select
          className={fieldClass}
          value={draft.accountId || ""}
          aria-label={t("account")}
          onChange={(e) => update({ accountId: Number(e.target.value) })}
        >
          {accounts.map((a) => (
            <option key={a.id} value={a.id}>
              {a.name}
            </option>
          ))}
        </select>
        <input
          className={fieldClass}
          type="date"
          value={datePart(draft.transactionDate)}
          aria-label={t("date")}
          onChange={(e) => e.target.value && update({ transactionDate: withDate(draft.transactionDate, e.target.value) })}
        />
      </div>

      {(unsure || draft.processedText) && (
        <div className="flex items-start gap-1.5 text-xs text-muted-foreground">
          {unsure && <AlertTriangleIcon className="mt-0.5 h-3.5 w-3.5 shrink-0 text-warning" />}
          <span className="min-w-0">
            {unsure && <span className="font-medium text-warning">{t("pleaseCheck")} </span>}
            {draft.processedText && <span className="italic">“{draft.processedText}”</span>}
          </span>
        </div>
      )}
    </div>
  );
};

export default memo(DraftCard);
