import { useCallback, useEffect, useMemo, useState } from "react";
import { EmptyState } from "@/components/ui/empty-state";
import { useTranslation } from "react-i18next";
import { ChevronRight, Pencil, PiggyBank, Plus, Trash2 } from "lucide-react";
import MainLayout from "@/components/layout/MainLayout";
import MonthSelector from "@/components/dashboard/MonthSelector";
import { PageHeader } from "@/components/ui/page-header";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { BudgetAlertBanner } from "@/components/budgets/BudgetAlert";
import { BudgetFormDialog } from "@/components/budgets/BudgetFormDialog";
import { BudgetProgressBar, BudgetStateBadge } from "@/components/budgets/BudgetProgress";
import { budgetStateStyles, useCategoryDisplayName } from "@/components/budgets/budgetStyles";
import {
  budgetService,
  type Budget,
  type BudgetStatus,
  type BudgetStatusItem,
  type SaveBudgetRequest,
} from "@/services/api/budgetService";
import { useCategoryStore } from "@/stores/categoryStore";
import { useToast } from "@/hooks/use-toast";
import { useOpenTransactions } from "@/hooks/useOpenTransactions";
import { monthRange } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { budgetBadgeKind, monthPacePercent, paceVerdict } from "@/lib/budgetPace";
import { CurrencyCodeType, TransactionType } from "@/types";

const BudgetsPage = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const categoryName = useCategoryDisplayName();
  const openTransactions = useOpenTransactions();
  const { categories, fetchCategories } = useCategoryStore();

  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const pace = monthPacePercent(year, month);

  const [budgets, setBudgets] = useState<Budget[]>([]);
  const [status, setStatus] = useState<BudgetStatus | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<Budget | null>(null);
  const [deleting, setDeleting] = useState<BudgetStatusItem | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [budgetList, monthStatus] = await Promise.all([
        budgetService.getBudgets(),
        budgetService.getStatus(year, month),
      ]);
      setBudgets(budgetList);
      setStatus(monthStatus);
    } catch (err) {
      setError(err instanceof Error ? err.message : t("budgets.loadFailed"));
    } finally {
      setLoading(false);
    }
  }, [year, month, t]);

  useEffect(() => {
    load();
  }, [load]);

  useEffect(() => {
    fetchCategories();
  }, [fetchCategories]);

  const currency = (status?.currency ?? "USD") as CurrencyCodeType;
  const money = (value: number) => formatCurrency(value, currency);

  const budgetsById = useMemo(() => new Map(budgets.map((b) => [b.id, b])), [budgets]);

  /** Expense categories without a budget, plus the one being edited. */
  const selectableCategories = useMemo(() => {
    const taken = new Set(budgets.map((b) => b.categoryId));
    return categories.filter(
      (c) => c.type === TransactionType.Expense && (!taken.has(c.id) || c.id === editing?.categoryId)
    );
  }, [categories, budgets, editing]);

  const totals = useMemo(() => {
    const items = status?.items ?? [];
    return {
      limit: items.reduce((sum, i) => sum + i.limit, 0),
      spent: items.reduce((sum, i) => sum + i.spent, 0),
    };
  }, [status]);

  const openCreate = () => {
    setEditing(null);
    setDialogOpen(true);
  };

  const openEdit = (budget: Budget) => {
    setEditing(budget);
    setDialogOpen(true);
  };

  const handleSave = async (request: SaveBudgetRequest) => {
    if (editing) {
      await budgetService.updateBudget(editing.id, request);
      toast({ title: t("budgets.updated") });
    } else {
      await budgetService.createBudget(request);
      toast({ title: t("budgets.created") });
    }
    await load();
  };

  const handleDelete = async () => {
    if (!deleting) return;
    try {
      await budgetService.deleteBudget(deleting.budgetId);
      toast({ title: t("budgets.deleted") });
      await load();
    } catch (err) {
      toast({
        title: t("error"),
        description: err instanceof Error ? err.message : t("budgets.deleteFailed"),
        variant: "destructive",
      });
    }
  };

  const renderBody = () => {
    if (loading) return <LoadingState message={t("budgets.loading")} />;
    if (error) return <ErrorState title={t("budgets.loadFailed")} message={error} onRetry={load} />;
    if (!status || status.items.length === 0) {
      return (
        <EmptyState
          icon={PiggyBank}
          title={t("budgets.emptyTitle")}
          description={t("budgets.emptyDescription")}
          action={
            <Button onClick={openCreate} className="gap-2">
              <Plus className="h-4 w-4" aria-hidden="true" />
              {t("budgets.add")}
            </Button>
          }
        />
      );
    }

    return (
      <div className="space-y-4">
        <BudgetAlertBanner status={status} />

        <Card>
          <CardContent className="grid grid-cols-2 gap-4 p-4 sm:p-6">
            <div>
              <p className="text-sm text-muted-foreground">{t("budgets.totalSpent")}</p>
              <p className="text-xl font-semibold tabular-nums sm:text-2xl">{money(totals.spent)}</p>
            </div>
            <div className="text-right">
              <p className="text-sm text-muted-foreground">{t("budgets.totalLimit")}</p>
              <p className="text-xl font-semibold tabular-nums sm:text-2xl">{money(totals.limit)}</p>
            </div>
          </CardContent>
        </Card>

        {pace != null && (
          <p className="flex items-start gap-2 px-1 text-xs text-muted-foreground">
            {/* The same tick as on the bars */}
            <span className="mt-0.5 h-3 w-0.5 shrink-0 rounded-full bg-foreground/70" aria-hidden />
            {t("ux.budgetPaceLegend", { percent: pace })}
          </p>
        )}

        <ul className="grid grid-cols-1 gap-4 lg:grid-cols-2">
          {status.items.map((item) => {
            const budget = budgetsById.get(item.budgetId);
            const name = categoryName(item.categoryName);
            return (
              <li key={item.budgetId}>
                <Card className="relative h-full transition-shadow hover:shadow-md">
                  <CardContent className="space-y-3 p-4 sm:p-5">
                    <div className="flex items-start justify-between gap-2">
                      <div className="flex min-w-0 items-center gap-2">
                        <span
                          className="h-3 w-3 shrink-0 rounded-full"
                          style={{ backgroundColor: item.categoryColor ?? undefined }}
                          aria-hidden="true"
                        />
                        <h3 className="min-w-0 font-medium">
                          {/* Stretched over the card: a tap anywhere but the two buttons opens the month's spending */}
                          <button
                            type="button"
                            onClick={() => openTransactions({ categoryIds: [item.categoryId], ...monthRange(year, month) })}
                            aria-label={t("ux.viewTransactionsOf", { name })}
                            className="block min-h-0 w-full truncate text-left after:absolute after:inset-0 after:rounded-xl focus:outline-none focus-visible:after:ring-2 focus-visible:after:ring-ring"
                          >
                            {name}
                          </button>
                        </h3>
                        <BudgetStateBadge kind={budgetBadgeKind(item.state, item.percent, pace)} />
                      </div>
                      <div className="relative z-[1] flex shrink-0 gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          className="h-8 w-8"
                          onClick={() => budget && openEdit(budget)}
                          disabled={!budget}
                          aria-label={t("budgets.editAria", { category: name })}
                        >
                          <Pencil className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          className="h-8 w-8 text-muted-foreground hover:text-destructive"
                          onClick={() => setDeleting(item)}
                          aria-label={t("budgets.deleteAria", { category: name })}
                        >
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      </div>
                    </div>

                    <BudgetProgressBar
                      percent={item.percent}
                      state={item.state}
                      label={t("budgets.progressAria", { category: name, percent: item.percent })}
                      pacePercent={pace}
                      paceLabel={pace == null ? undefined : t("ux.budgetPaceTick", { percent: pace })}
                    />

                    <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 text-sm">
                      <span className="flex items-center gap-1 tabular-nums">
                        <span className="font-medium">{money(item.spent)}</span>
                        <span className="text-muted-foreground">/ {money(item.limit)}</span>
                        <ChevronRight className="h-4 w-4 shrink-0 text-muted-foreground" aria-hidden />
                      </span>
                      <span className={cn("tabular-nums font-medium", budgetStateStyles[item.state].text)}>
                        {item.remaining >= 0
                          ? t("budgets.left", { amount: money(item.remaining) })
                          : t("budgets.over", { amount: money(-item.remaining) })}
                        {" · "}
                        {item.percent}%
                      </span>
                    </div>

                    {/* Compared with spending evenly: only this month, and only while not already over */}
                    {pace != null && item.state !== "exceeded" && (
                      <p className="text-xs text-muted-foreground">
                        {t(`ux.budgetPace.${paceVerdict(item.percent, pace)}`, { percent: pace })}
                      </p>
                    )}

                    {budget?.notes && (
                      <p className="break-words text-xs text-muted-foreground">{budget.notes}</p>
                    )}
                  </CardContent>
                </Card>
              </li>
            );
          })}
        </ul>
      </div>
    );
  };

  return (
    <MainLayout>
      <PageHeader
        title={t("budgets.title")}
        description={t("budgets.description")}
        actions={
          <Button onClick={openCreate} className="gap-2">
            <Plus className="h-4 w-4" aria-hidden="true" />
            {t("budgets.add")}
          </Button>
        }
      />

      <div className="mb-6">
        <MonthSelector
          selectedYear={year}
          selectedMonth={month}
          onMonthChange={(y, m) => {
            setYear(y);
            setMonth(m);
          }}
        />
      </div>

      {renderBody()}

      <BudgetFormDialog
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        budget={editing}
        categories={selectableCategories}
        currency={currency}
        onSubmit={handleSave}
      />

      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={t("budgets.deleteTitle")}
        description={t("budgets.deleteConfirm", {
          category: categoryName(deleting?.categoryName),
        })}
        onConfirm={handleDelete}
      />
    </MainLayout>
  );
};

export default BudgetsPage;
