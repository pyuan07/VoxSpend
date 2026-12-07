import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { NativeSelect } from "@/components/ui/native-select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { useToast } from "@/hooks/use-toast";
import { getErrorMessage } from "@/lib/errors";
import { categoryDisplayName } from "@/lib/categoryName";
import { moveTargets, suggestedMoveTarget, usageCount } from "@/lib/categoryManagement";
import { useCategoryStore } from "@/stores/categoryStore";
import { Category } from "@/types";

interface DeleteCategoryDialogProps {
  /** The category to delete; null when closed. */
  category: Category | null;
  onClose: () => void;
  /** Called after a successful delete. */
  onDeleted: () => void;
}

/**
 * Deletes one of the user's categories. An unused one just needs a confirmation; one in use asks where its
 * transactions, recurring rules and budgets should go (another category of the same type) and moves them first.
 */
export const DeleteCategoryDialog = ({ category, onClose, onDeleted }: Readonly<DeleteCategoryDialogProps>) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const { categories, deleteCategory } = useCategoryStore();
  const [targetId, setTargetId] = useState<number | undefined>();
  const [submitting, setSubmitting] = useState(false);

  const displayName = (c: Category) => categoryDisplayName(t, c.name);
  const targets = useMemo(
    () => (category ? moveTargets(categories, category, (c) => categoryDisplayName(t, c.name)) : []),
    [categories, category, t]
  );
  const inUse = category ? usageCount(category) > 0 : false;

  useEffect(() => {
    if (category) setTargetId(suggestedMoveTarget(targets)?.id);
    // Only when a new category is chosen for deletion, not on every list refresh
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [category]);

  if (!category) return null;

  const usageParts = [
    category.transactionCount > 0 && t("categoriesPage.usage", { count: category.transactionCount }),
    (category.recurringTransactionCount ?? 0) > 0 &&
      t("categoriesPage.recurringUsage", { count: category.recurringTransactionCount }),
    (category.budgetCount ?? 0) > 0 && t("categoriesPage.budgetUsage", { count: category.budgetCount }),
  ].filter(Boolean);

  const handleDelete = async () => {
    const target = inUse ? targets.find((c) => c.id === targetId) : undefined;
    if (inUse && !target) return;
    setSubmitting(true);
    try {
      await deleteCategory(category.id, target?.id);
      toast({
        variant: "success",
        title: target
          ? t("categoriesPage.toast.movedAndDeleted", { name: category.name, target: displayName(target) })
          : t("categoriesPage.toast.deleted", { name: category.name }),
      });
      onClose();
      onDeleted();
    } catch (error: unknown) {
      toast({
        variant: "destructive",
        title: t("categoriesPage.toast.deleteFailed"),
        description: getErrorMessage(error, ""),
      });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog open onOpenChange={(open) => !open && !submitting && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("categoriesPage.deleteDialog.title")}</DialogTitle>
          <DialogDescription>
            {inUse
              ? t("categoriesPage.deleteDialog.inUse", { name: category.name, usage: usageParts.join(" · ") })
              : t("categoriesPage.deleteDialog.unused", { name: category.name })}
          </DialogDescription>
        </DialogHeader>

        {inUse && (
          <div className="space-y-2">
            <Label htmlFor="category-move-to">{t("categoriesPage.deleteDialog.moveTo")}</Label>
            <NativeSelect
              id="category-move-to"
              value={targetId ?? ""}
              onChange={(e) => setTargetId(Number(e.target.value))}
            >
              {targets.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.isSystem ? `${displayName(c)} (${t("categoriesPage.builtIn")})` : displayName(c)}
                </option>
              ))}
            </NativeSelect>
          </div>
        )}

        <DialogFooter>
          <Button variant="outline" onClick={onClose} disabled={submitting}>
            {t("cancel")}
          </Button>
          <Button
            variant="destructive"
            onClick={handleDelete}
            disabled={submitting || (inUse && targetId === undefined)}
          >
            {submitting && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden />}
            {inUse ? t("categoriesPage.deleteDialog.confirm") : t("delete")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};
