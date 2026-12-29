import { memo, useState } from "react";
import { useTranslation } from "react-i18next";
import { AlertTriangleIcon, ArrowRightLeftIcon, PencilIcon, Trash2Icon } from "lucide-react";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { categoryDisplayName } from "@/lib/categoryName";
import { Account, Category, CurrencyCode, CurrencyCodeType, TransactionType } from "@/types";
import {
  TransactionDraft,
  accountCurrencyOf,
  datePart,
  draftIssues,
  fallbackCategoryId,
  hasCharged,
  needsConversion,
  needsReview,
  withAmount,
  withCharged,
  withDate,
  withoutCharged,
} from "./drafts";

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

/** The forms plugin draws a select's chevron in the right padding, so keep room for it after `px-2.5`. */
const selectClass = `${fieldClass} pr-8`;

/** Border/background of a card: red when it can't be saved, amber when the AI wasn't sure. */
function cardStateClass(invalid: boolean, unsure: boolean): string {
  if (invalid) return "border-destructive/60 bg-destructive/5";
  if (unsure) return "border-warning-surface/70 bg-warning-surface/10";
  return "border-border";
}

/** "Expense | Income": says which one the draft is, and switches it. */
const TypeToggle = ({ isIncome, onToggle }: Readonly<{ isIncome: boolean; onToggle: () => void }>) => {
  const { t } = useTranslation();
  return (
    <fieldset className="m-0 inline-flex h-10 shrink-0 [@media(pointer:coarse)]:h-auto rounded-md border-0 bg-muted p-1" aria-label={t("type")}>
      {[false, true].map((income) => {
        const selected = income === isIncome;
        return (
          <button
            key={String(income)}
            type="button"
            aria-pressed={selected}
            onClick={() => !selected && onToggle()}
            className={cn(
              "rounded px-3 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
              selected ? "bg-background shadow-sm" : "text-muted-foreground hover:text-foreground",
              selected && (income ? "text-income" : "text-expense")
            )}
          >
            {t(income ? "income" : "expense")}
          </button>
        );
      })}
    </fieldset>
  );
};

/** One editable transaction. Every field can be changed in place, so there is no separate edit screen. */
const DraftCard = ({ draft, categories, accounts, showErrors, onChange, onRemove }: DraftCardProps) => {
  const { t } = useTranslation();
  const isIncome = draft.type === TransactionType.Income;
  const unsure = needsReview(draft);
  // Only flag missing fields after the user tried to save
  const issues = showErrors ? draftIssues(draft, accounts) : [];
  const invalid = issues.length > 0;
  const bad = (field: "amount" | "category" | "account" | "charged") =>
    issues.includes(field) ? "border-destructive ring-1 ring-destructive focus:ring-destructive" : "";
  const categoriesOfType = categories.filter((c) => c.type === draft.type);

  const stateClass = cardStateClass(invalid, unsure);

  // Any edit means the user has looked at it, so the "please check" flag goes away.
  const update = (changes: Partial<TransactionDraft>) => onChange({ ...draft, ...changes, confidence: undefined });
  const commit = (next: TransactionDraft) => onChange({ ...next, confidence: undefined });

  // Paid in another currency than the account: show (and let the user correct) what the account is charged
  const account = accounts.find((a) => a.id === draft.accountId);
  const accountCurrency = accountCurrencyOf(draft, accounts);
  const converting = needsConversion(draft, accounts);
  const charged = converting && hasCharged(draft, accounts);
  const [editingCharged, setEditingCharged] = useState(false);
  const showChargedInput = converting && (!charged || editingCharged);

  const toggleType = () => {
    const type = isIncome ? TransactionType.Expense : TransactionType.Income;
    const categoryStillFits = categories.some((c) => c.id === draft.categoryId && c.type === type);
    update({ type, categoryId: categoryStillFits ? draft.categoryId : fallbackCategoryId(categories, type) });
  };

  return (
    <div
      data-testid="draft-card"
      data-key={draft.key}
      data-invalid={invalid || undefined}
      className={cn("space-y-2 rounded-xl border bg-card p-3 shadow-sm transition-colors", stateClass)}
    >
      {/* The AI wasn't sure: say so first, with what it heard, so the user knows what to check */}
      {unsure && (
        <div className="flex items-start gap-1.5 rounded-md bg-warning-surface/15 px-2 py-1.5 text-xs">
          <AlertTriangleIcon className="mt-0.5 h-3.5 w-3.5 shrink-0 text-warning" aria-hidden />
          <span className="min-w-0">
            <span className="font-medium text-warning">{t("pleaseCheck")} </span>
            {draft.processedText && <span className="italic text-muted-foreground">“{draft.processedText}”</span>}
          </span>
        </div>
      )}

      {/* Phones: the description gets a row of its own under the type and the delete button */}
      <div className="flex flex-wrap items-center gap-2">
        <TypeToggle isIncome={isIncome} onToggle={toggleType} />
        <input
          className={cn(fieldClass, "order-last basis-full sm:order-none sm:flex-1 sm:basis-0")}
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
          className="ml-auto flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-muted-foreground transition-colors hover:bg-destructive/10 hover:text-destructive"
        >
          <Trash2Icon className="h-4 w-4" />
        </button>
      </div>

      {/* Two columns, and on phones a full row each for the amount and the account, so neither the number nor the name is cut off */}
      <div className="grid grid-cols-2 gap-2">
        <div className="col-span-2 flex min-w-0 gap-1 sm:col-span-1">
          <input
            className={cn(
              fieldClass,
              "text-right font-semibold tabular-nums",
              isIncome ? "text-income" : "text-expense",
              bad("amount")
            )}
            aria-invalid={issues.includes("amount") || undefined}
            type="number"
            inputMode="decimal"
            min="0"
            step="0.01"
            value={draft.amount || ""}
            placeholder="0.00"
            aria-label={t("amount")}
            onChange={(e) => commit(withAmount(draft, Math.abs(Number.parseFloat(e.target.value)) || 0))}
          />
          <select
            className={cn(fieldClass, "w-[4.25rem] shrink-0 bg-[position:right_0.25rem_center] pl-1.5 pr-6 text-xs")}
            value={draft.currency}
            aria-label={t("currency")}
            onChange={(e) => commit(withoutCharged({ ...draft, currency: e.target.value as CurrencyCode }))}
          >
            {CURRENCIES.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
        </div>
        <select
          className={cn(selectClass, bad("category"))}
          aria-invalid={issues.includes("category") || undefined}
          value={draft.categoryId || ""}
          aria-label={t("category")}
          onChange={(e) => update({ categoryId: Number(e.target.value) })}
        >
          {categoriesOfType.map((c) => (
            <option key={c.id} value={c.id}>
              {categoryDisplayName(t, c.name)}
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
        <select
          className={cn(selectClass, "col-span-2 sm:col-span-1", bad("account"))}
          aria-invalid={issues.includes("account") || undefined}
          value={draft.accountId || ""}
          aria-label={t("account")}
          onChange={(e) => commit(withoutCharged({ ...draft, accountId: Number(e.target.value) }))}
        >
          {accounts.map((a) => (
            <option key={a.id} value={a.id}>
              {a.currency ? `${a.name} (${a.currency})` : a.name}
            </option>
          ))}
        </select>
      </div>

      {/* Another currency than the account: what the account is charged, from the day's rate or typed */}
      {converting && account && accountCurrency && (
        <div className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
          <ArrowRightLeftIcon className="h-3.5 w-3.5 shrink-0 text-muted-foreground" aria-hidden />
          {showChargedInput ? (
            <label className="flex min-w-0 flex-1 flex-wrap items-center gap-x-2 gap-y-1">
              <span className={cn("min-w-0", charged ? "text-muted-foreground" : "font-medium text-warning")}>
                {charged
                  ? t("ux.chargedAmountLabel", { account: account.name, currency: accountCurrency })
                  : t("ux.chargedAmountMissing", { account: account.name })}
              </span>
              <input
                className={cn(fieldClass, "h-8 w-28 flex-none text-right tabular-nums", bad("charged"))}
                type="number"
                inputMode="decimal"
                min="0"
                step="0.01"
                value={draft.originalAmount ?? ""}
                placeholder={accountCurrency}
                aria-label={t("ux.chargedAmountLabel", { account: account.name, currency: accountCurrency })}
                aria-invalid={issues.includes("charged") || undefined}
                onChange={(e) =>
                  commit(withCharged(draft, Math.abs(Number.parseFloat(e.target.value)) || 0, accountCurrency as CurrencyCodeType))
                }
                onBlur={() => charged && setEditingCharged(false)}
              />
            </label>
          ) : (
            <button
              type="button"
              onClick={() => setEditingCharged(true)}
              title={t("ux.editCharged")}
              className="group inline-flex min-w-0 items-center gap-1.5 rounded px-1 text-left text-muted-foreground hover:bg-muted hover:text-foreground"
            >
              <span className="truncate">
                {t("ux.chargedTo", {
                  amount: formatCurrency(draft.originalAmount ?? 0, accountCurrency as CurrencyCodeType),
                  account: account.name,
                })}
                {draft.exchangeRate ? (
                  <>
                    {" · "}
                    {t("ux.rateLine", {
                      from: draft.currency,
                      rate: (1 / draft.exchangeRate).toFixed(4),
                      to: accountCurrency,
                    })}
                  </>
                ) : null}
              </span>
              <PencilIcon className="h-3 w-3 shrink-0 opacity-60 group-hover:opacity-100" aria-hidden />
            </button>
          )}
        </div>
      )}

      {draft.processedText && !unsure && (
        <p className="truncate text-xs italic text-muted-foreground">“{draft.processedText}”</p>
      )}
      {invalid && (
        <p className="text-xs font-medium text-destructive" role="alert">
          {issues.map((field) => t(`ux.draftMissing.${field}`)).join(" · ")}
        </p>
      )}
    </div>
  );
};

export default memo(DraftCard);
