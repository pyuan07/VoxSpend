import { FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { renderIcon } from "@/lib/iconRenderer";
import type { Category } from "@/types";
import type { Budget, SaveBudgetRequest } from "@/services/api/budgetService";
import { useCategoryDisplayName } from "./budgetStyles";

interface BudgetFormDialogProps {
  open: boolean;
  onOpenChange: (_open: boolean) => void;
  /** The budget being edited, or null to create one. */
  budget: Budget | null;
  /** Expense categories that can be chosen (already-budgeted ones excluded by the caller). */
  categories: Category[];
  currency: string;
  onSubmit: (_request: SaveBudgetRequest) => Promise<void>;
}

export const BudgetFormDialog = ({
  open,
  onOpenChange,
  budget,
  categories,
  currency,
  onSubmit,
}: BudgetFormDialogProps) => {
  const { t } = useTranslation();
  const categoryName = useCategoryDisplayName();
  const [categoryId, setCategoryId] = useState("");
  const [amount, setAmount] = useState("");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (!open) return;
    setCategoryId(budget ? String(budget.categoryId) : "");
    setAmount(budget ? String(budget.amount) : "");
    setNotes(budget?.notes ?? "");
    setError(null);
  }, [open, budget]);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    const parsedAmount = Number(amount);
    if (!categoryId) {
      setError(t("budgetForm.categoryRequired"));
      return;
    }
    if (!Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      setError(t("budgetForm.amountInvalid"));
      return;
    }

    setSubmitting(true);
    setError(null);
    try {
      await onSubmit({
        categoryId: Number(categoryId),
        amount: Math.round(parsedAmount * 100) / 100,
        notes: notes.trim() || undefined,
      });
      onOpenChange(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : t("budgetForm.saveFailed"));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(next) => !submitting && onOpenChange(next)}>
      <DialogContent className="sm:max-w-md">
        <form onSubmit={handleSubmit} noValidate>
          <DialogHeader>
            <DialogTitle>{budget ? t("budgetForm.editTitle") : t("budgetForm.createTitle")}</DialogTitle>
            <DialogDescription>{t("budgetForm.description")}</DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-4">
            <div className="space-y-2">
              <Label htmlFor="budget-category">{t("category")}</Label>
              <Select value={categoryId} onValueChange={setCategoryId} disabled={submitting}>
                <SelectTrigger id="budget-category">
                  <SelectValue placeholder={t("budgetForm.selectCategory")} />
                </SelectTrigger>
                <SelectContent>
                  {categories.map((category) => (
                    <SelectItem key={category.id} value={String(category.id)}>
                      <span className="flex items-center gap-2">
                        <span
                          className="flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-white"
                          style={{ backgroundColor: category.color || "hsl(var(--muted-foreground))" }}
                          aria-hidden
                        >
                          {renderIcon(category.icon, category.type, "h-3 w-3")}
                        </span>
                        {categoryName(category.name)}
                      </span>
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {categories.length === 0 && (
                <p className="text-sm text-muted-foreground">{t("budgetForm.noCategoriesLeft")}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="budget-amount">
                {t("budgetForm.monthlyLimit")} ({currency})
              </Label>
              <Input
                id="budget-amount"
                type="number"
                inputMode="decimal"
                min="0.01"
                step="0.01"
                value={amount}
                onChange={(event) => setAmount(event.target.value)}
                disabled={submitting}
                required
              />
            </div>

            <div className="space-y-2">
              <Label htmlFor="budget-notes">{t("notes")} ({t("optional")})</Label>
              <Textarea
                id="budget-notes"
                value={notes}
                maxLength={500}
                rows={2}
                onChange={(event) => setNotes(event.target.value)}
                disabled={submitting}
              />
            </div>

            {error && (
              <p role="alert" className="text-sm text-destructive">
                {error}
              </p>
            )}
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)} disabled={submitting}>
              {t("cancel")}
            </Button>
            <Button type="submit" disabled={submitting}>
              {submitting && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden="true" />}
              {t("save")}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};
