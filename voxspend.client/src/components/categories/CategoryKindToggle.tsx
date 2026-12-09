import { useTranslation } from "react-i18next";
import { CategoryKind } from "@/lib/categoryManagement";
import { cn } from "@/lib/utils";
import { TransactionType } from "@/types";

interface CategoryKindToggleProps {
  value: CategoryKind;
  onChange: (kind: CategoryKind) => void;
  disabled?: boolean;
  className?: string;
  ariaLabel?: string;
}

/** Segmented toggle between Expense and Income categories. */
export const CategoryKindToggle = ({
  value,
  onChange,
  disabled,
  className,
  ariaLabel,
}: Readonly<CategoryKindToggleProps>) => {
  const { t } = useTranslation();
  const kinds: { value: CategoryKind; label: string }[] = [
    { value: TransactionType.Expense, label: t("categoriesPage.expense") },
    { value: TransactionType.Income, label: t("categoriesPage.income") },
  ];

  const buttons = kinds.map((k) => (
    <button
      key={k.value}
      type="button"
      disabled={disabled}
      aria-pressed={value === k.value}
      onClick={() => onChange(k.value)}
      className={cn(
        "rounded px-4 py-1.5 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:cursor-not-allowed",
        value === k.value
          ? "bg-background text-foreground shadow-sm"
          : "text-muted-foreground hover:text-foreground disabled:hover:text-muted-foreground"
      )}
    >
      {k.label}
    </button>
  ));

  if (ariaLabel) {
    return (
      <fieldset
        aria-label={ariaLabel}
        className={cn("inline-flex rounded-md border-0 bg-muted p-1", className)}
      >
        {buttons}
      </fieldset>
    );
  }

  return (
    <div className={cn("inline-flex rounded-md bg-muted p-1", className)}>
      {buttons}
    </div>
  );
};
