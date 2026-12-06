import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { Edit2, Plus, Search, Shapes, Trash2 } from "lucide-react";
import MainLayout from "@/components/layout/MainLayout";
import { PageHeader } from "@/components/ui/page-header";
import { EmptyState } from "@/components/ui/empty-state";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { CategoryIconTile } from "@/components/categories/CategoryIconTile";
import { CategoryFormDialog } from "@/components/categories/CategoryFormDialog";
import { DeleteCategoryDialog } from "@/components/categories/DeleteCategoryDialog";
import { categoryDisplayName } from "@/lib/categoryName";
import { CategoryKind, categorySections } from "@/lib/categoryManagement";
import { cn } from "@/lib/utils";
import { useCategoryStore } from "@/stores/categoryStore";
import { Category, TransactionType } from "@/types";

const UsageLine = ({ category }: Readonly<{ category: Category }>) => {
  const { t } = useTranslation();
  const recurring = category.recurringTransactionCount ?? 0;
  return (
    <span className="text-xs tabular-nums text-muted-foreground">
      {t("categoriesPage.usage", { count: category.transactionCount })}
      {recurring > 0 && ` · ${t("categoriesPage.recurringUsage", { count: recurring })}`}
    </span>
  );
};

interface CategoryRowProps {
  category: Category;
  onEdit?: (category: Category) => void;
  onDelete?: (category: Category) => void;
}

const CategoryRow = ({ category, onEdit, onDelete }: Readonly<CategoryRowProps>) => {
  const { t } = useTranslation();
  const name = categoryDisplayName(t, category.name);
  return (
    <li className="flex items-center gap-3 px-4 py-3" data-testid="category-row">
      <CategoryIconTile icon={category.icon} color={category.color} type={category.type} />
      <div className="min-w-0 flex-1">
        <p className="truncate font-medium">{name}</p>
        {!category.isSystem && category.description && (
          <p className="truncate text-sm text-muted-foreground">{category.description}</p>
        )}
        <UsageLine category={category} />
      </div>
      {onEdit && onDelete && (
        <div className="flex shrink-0 gap-1">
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
            className="h-10 w-10 p-0 text-destructive hover:text-destructive"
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
  const refresh = () => fetchCategories(true);
  useEffect(() => {
    fetchCategories(true);
  }, [fetchCategories]);

  const { own, builtIn } = useMemo(
    () => categorySections(categories, kind, search, (c) => categoryDisplayName(t, c.name)),
    [categories, kind, search, t]
  );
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

  const kinds: { value: CategoryKind; label: string }[] = [
    { value: TransactionType.Expense, label: t("categoriesPage.expense") },
    { value: TransactionType.Income, label: t("categoriesPage.income") },
  ];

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
              <EmptyState
                icon={Shapes}
                title={t("categoriesPage.emptyTitle")}
                description={t("categoriesPage.emptyHint")}
                action={addButton}
              />
            )
          ) : (
            <ul className="divide-y divide-border overflow-hidden rounded-xl border border-border bg-card shadow-sm">
              {own.map((c) => (
                <CategoryRow key={c.id} category={c} onEdit={openEdit} onDelete={setDeleting} />
              ))}
            </ul>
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
            <ul className="divide-y divide-border overflow-hidden rounded-xl border border-border bg-card shadow-sm">
              {builtIn.map((c) => (
                <CategoryRow key={c.id} category={c} />
              ))}
            </ul>
          </section>
        )}
      </div>
    );
  };

  return (
    <MainLayout>
      <div>
        <PageHeader title={t("categoriesPage.title")} description={t("categoriesPage.description")} />

        <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-center">
          <div className="inline-flex self-start rounded-md bg-muted p-1" role="group" aria-label={t("categoriesPage.form.type")}>
            {kinds.map((k) => (
              <button
                key={k.value}
                type="button"
                aria-pressed={kind === k.value}
                onClick={() => setKind(k.value)}
                className={cn(
                  "rounded px-4 py-1.5 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                  kind === k.value ? "bg-background text-foreground shadow-sm" : "text-muted-foreground hover:text-foreground"
                )}
              >
                {k.label}
              </button>
            ))}
          </div>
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
          <div className="shrink-0">{addButton}</div>
        </div>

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
