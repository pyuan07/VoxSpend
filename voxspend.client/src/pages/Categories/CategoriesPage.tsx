import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { AlertCircle, ChevronRight, Edit2, Plus, Search, Trash2 } from "lucide-react";
import MainLayout from "@/components/layout/MainLayout";
import { PageHeader } from "@/components/ui/page-header";
import { EmptyState } from "@/components/ui/empty-state";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { CategoryIconTile } from "@/components/categories/CategoryIconTile";
import { CategoryKindToggle } from "@/components/categories/CategoryKindToggle";
import { CategoryFormDialog } from "@/components/categories/CategoryFormDialog";
import { DeleteCategoryDialog } from "@/components/categories/DeleteCategoryDialog";
import { categoryDisplayName } from "@/lib/categoryName";
import { CategoryKind, categorySections, mostUsedFirst, usageCount } from "@/lib/categoryManagement";
import { cn } from "@/lib/utils";
import { useOpenTransactions } from "@/hooks/useOpenTransactions";
import { useCategoryStore } from "@/stores/categoryStore";
import { Category, TransactionType } from "@/types";

const UsageLine = ({ category }: Readonly<{ category: Category }>) => {
  const { t } = useTranslation();
  if (usageCount(category) === 0) {
    return <span className="text-xs tabular-nums text-muted-foreground">{t("categoriesPage.usage", { count: 0 })}</span>;
  }
  const recurring = category.recurringTransactionCount ?? 0;
  const budgets = category.budgetCount ?? 0;
  const parts = [
    category.transactionCount > 0 && t("categoriesPage.usage", { count: category.transactionCount }),
    recurring > 0 && t("categoriesPage.recurringUsage", { count: recurring }),
    budgets > 0 && t("categoriesPage.budgetUsage", { count: budgets }),
  ].filter(Boolean);
  return (
    <span className="flex items-center gap-0.5 text-xs tabular-nums text-muted-foreground">
      {parts.join(" · ")}
      {category.transactionCount > 0 && <ChevronRight className="h-3.5 w-3.5 shrink-0" aria-hidden />}
    </span>
  );
};

/** One column on phones, up to three on desktops; the last row's borders are tucked under the card's edge. */
const LIST_CLASS = "-mb-px grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3";

interface CategoryRowProps {
  category: Category;
  onEdit?: (category: Category) => void;
  onDelete?: (category: Category) => void;
}

const CategoryRow = ({ category, onEdit, onDelete }: Readonly<CategoryRowProps>) => {
  const { t } = useTranslation();
  const openTransactions = useOpenTransactions();
  const name = categoryDisplayName(t, category.name);
  return (
    <li
      className={cn(
        "relative flex min-w-0 items-center gap-3 border-b border-border px-4 py-3",
        category.transactionCount > 0 && "transition-colors hover:bg-muted/50"
      )}
      data-testid="category-row">
      <CategoryIconTile icon={category.icon} color={category.color} type={category.type} />
      <div className="min-w-0 flex-1">
        {category.transactionCount > 0 ? (
          // Stretched over the row: a tap anywhere but the edit buttons opens the category's transactions
          <button
            type="button"
            onClick={() => openTransactions({ categoryIds: [category.id] })}
            aria-label={t("ux.viewTransactionsOf", { name })}
            className="block min-h-0 w-full truncate text-left font-medium after:absolute after:inset-0 focus:outline-none focus-visible:after:ring-2 focus-visible:after:ring-inset focus-visible:after:ring-ring"
          >
            {name}
          </button>
        ) : (
          <p className="truncate font-medium">{name}</p>
        )}
        {!category.isSystem && category.description && (
          <p className="truncate text-sm text-muted-foreground">{category.description}</p>
        )}
        <UsageLine category={category} />
      </div>
      {onEdit && onDelete && (
        <div className="relative z-[1] flex shrink-0 gap-1">
          <Button
            variant="ghost"
            size="sm"
            onClick={() => onEdit(category)}
            className="h-10 w-10 p-0"
            aria-label={t("categoriesPage.editLabel", { name })}
          >
            <Edit2 className="h-4 w-4" aria-hidden />
          </Button>
          <Button
            variant="ghost"
            size="sm"
            onClick={() => onDelete(category)}
            className="h-10 w-10 p-0 text-muted-foreground hover:text-destructive"
            aria-label={t("categoriesPage.removeLabel", { name })}
          >
            <Trash2 className="h-4 w-4" aria-hidden />
          </Button>
        </div>
      )}
    </li>
  );
};

/** The user's own categories (add, edit, delete) next to the read-only built-in ones, per type. */
const CategoriesPage = () => {
  const { t } = useTranslation();
  const { categories, isLoading, error, isInitialized, fetchCategories } = useCategoryStore();
  const [kind, setKind] = useState<CategoryKind>(TransactionType.Expense);
  const [search, setSearch] = useState("");
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<Category | null>(null);
  const [deleting, setDeleting] = useState<Category | null>(null);

  // Always reload here: usage counts change whenever transactions are added elsewhere
  const refresh = () => {
    void fetchCategories(true);
  };
  useEffect(() => {
    void fetchCategories(true);
  }, [fetchCategories]);

  const { own, builtIn } = useMemo(() => {
    const sections = categorySections(categories, kind, search, (c) => categoryDisplayName(t, c.name));
    return { own: mostUsedFirst(sections.own), builtIn: mostUsedFirst(sections.builtIn) };
  }, [categories, kind, search, t]);
  const searching = search.trim().length > 0;

  const openCreate = () => {
    setEditing(null);
    setFormOpen(true);
  };
  const openEdit = (category: Category) => {
    setEditing(category);
    setFormOpen(true);
  };

  const addButton = (
    <Button onClick={openCreate} className="gap-2">
      <Plus className="h-4 w-4" aria-hidden />
      {t("categoriesPage.add")}
    </Button>
  );

  const renderBody = () => {
    if (!isInitialized && isLoading) return <LoadingState message={t("categoriesPage.loading")} />;
    if (error && categories.length === 0) return <ErrorState message={error} onRetry={refresh} />;
    if (searching && own.length === 0 && builtIn.length === 0) {
      return (
        <EmptyState
          icon={Search}
          title={t("categoriesPage.noMatchTitle")}
          description={t("categoriesPage.noMatchHint")}
        />
      );
    }
    return (
      <div className="space-y-6">
        <section aria-labelledby="own-categories">
          <h2 id="own-categories" className="mb-2 text-sm font-semibold text-muted-foreground">
            {t("categoriesPage.yours")}
          </h2>
          {own.length === 0 ? (
            !searching && (
              // One line, not a full empty state: the built-in categories below are what most people use
              <p className="rounded-xl border border-dashed border-border px-4 py-3 text-sm text-muted-foreground">
                <span className="font-medium text-foreground">{t("categoriesPage.emptyTitle")}</span>{" "}
                {t("categoriesPage.emptyHint")}
              </p>
            )
          ) : (
            <Card className="overflow-hidden">
              <ul className={LIST_CLASS}>
                {own.map((c) => (
                  <CategoryRow key={c.id} category={c} onEdit={openEdit} onDelete={setDeleting} />
                ))}
              </ul>
            </Card>
          )}
        </section>

        {builtIn.length > 0 && (
          <section aria-labelledby="builtin-categories">
            <div className="mb-2 flex items-center gap-2">
              <h2 id="builtin-categories" className="text-sm font-semibold text-muted-foreground">
                {t("categoriesPage.builtIn")}
              </h2>
              <Badge variant="secondary">{builtIn.length}</Badge>
            </div>
            <p className="mb-2 text-xs text-muted-foreground">{t("categoriesPage.builtInHint")}</p>
            <Card className="overflow-hidden">
              <ul className={LIST_CLASS}>
                {builtIn.map((c) => (
                  <CategoryRow key={c.id} category={c} />
                ))}
              </ul>
            </Card>
          </section>
        )}
      </div>
    );
  };

  return (
    <MainLayout>
      <div>
        <PageHeader title={t("categoriesPage.title")} description={t("categoriesPage.description")} actions={addButton} />

        <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-center">
          <CategoryKindToggle
            value={kind}
            onChange={setKind}
            ariaLabel={t("categoriesPage.form.type")}
            className="self-start"
          />
          <div className="relative flex-1">
            <Search
              className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
              aria-hidden
            />
            <Input
              type="search"
              aria-label={t("categoriesPage.search")}
              placeholder={t("categoriesPage.search")}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="pl-10"
            />
          </div>
        </div>

        {error && categories.length > 0 && (
          <div
            role="alert"
            className="mb-6 flex flex-col gap-3 rounded-xl border border-destructive/40 bg-destructive/10 p-4 sm:flex-row sm:items-center"
          >
            <AlertCircle className="h-5 w-5 shrink-0 text-destructive" aria-hidden />
            <div className="min-w-0 flex-1">
              <p className="text-sm font-medium text-foreground">{t("categoriesPage.refreshFailed")}</p>
              <p className="text-xs text-muted-foreground">{error}</p>
            </div>
            <Button variant="outline" size="sm" onClick={refresh} className="shrink-0 self-start sm:self-auto">
              {t("ui.common.tryAgain")}
            </Button>
          </div>
        )}

        {renderBody()}

        <CategoryFormDialog
          open={formOpen}
          onOpenChange={setFormOpen}
          category={editing}
          defaultKind={kind}
          onSaved={refresh}
        />
        <DeleteCategoryDialog category={deleting} onClose={() => setDeleting(null)} onDeleted={refresh} />
      </div>
    </MainLayout>
  );
};

export default CategoriesPage;
