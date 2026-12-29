import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Lock } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { ColorSwatches } from "@/components/ui/color-swatches";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { useToast } from "@/hooks/use-toast";
import { getErrorMessage } from "@/lib/errors";
import { cn } from "@/lib/utils";
import { CATEGORY_ICON_CHOICES, categoryIconFor, defaultCategoryIcon, iconLabel } from "@/lib/categoryIcons";
import {
  CategoryKind,
  DESCRIPTION_MAX_LENGTH,
  NAME_MAX_LENGTH,
  SWATCH_COLORS,
  iconTileStyle,
  isDuplicateName,
} from "@/lib/categoryManagement";
import { useCategoryStore } from "@/stores/categoryStore";
import { Category, TransactionType } from "@/types";
import { CategoryIconTile } from "./CategoryIconTile";
import { CategoryKindToggle } from "./CategoryKindToggle";

interface CategoryFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** The category to edit; null to create one. */
  category: Category | null;
  /** Type a new category starts with (the tab the user is on). */
  defaultKind: CategoryKind;
  /** Called after a successful save. */
  onSaved: () => void;
}

interface FormState {
  name: string;
  description: string;
  icon: string;
  color: string;
  type: CategoryKind;
}

const initialState = (category: Category | null, kind: CategoryKind): FormState =>
  category
    ? {
        name: category.name,
        description: category.description ?? "",
        icon: categoryIconFor(category.icon) ? category.icon : defaultCategoryIcon(category.type === TransactionType.Income),
        color: category.color || SWATCH_COLORS[0],
        type: category.type as CategoryKind,
      }
    : {
        name: "",
        description: "",
        icon: defaultCategoryIcon(kind === TransactionType.Income),
        color: SWATCH_COLORS[0],
        type: kind,
      };

/** Create or edit one of the user's own categories: name, description for the AI, type, icon and colour. */
export const CategoryFormDialog = ({
  open,
  onOpenChange,
  category,
  defaultKind,
  onSaved,
}: Readonly<CategoryFormDialogProps>) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const { categories, createCategory, updateCategory } = useCategoryStore();
  const [form, setForm] = useState<FormState>(() => initialState(category, defaultKind));
  const [submitting, setSubmitting] = useState(false);
  const [touched, setTouched] = useState(false);

  // Start from the chosen category (or a blank one) every time the dialog opens
  useEffect(() => {
    if (open) {
      setForm(initialState(category, defaultKind));
      setTouched(false);
    }
  }, [open, category, defaultKind]);

  const isEdit = category !== null;
  const typeLocked = isEdit && Boolean(category.typeLocked);
  const trimmedName = form.name.trim();
  const duplicate = isDuplicateName(categories, trimmedName, category?.id);
  let nameError: string | undefined;
  if (touched && !trimmedName) nameError = t("categoriesPage.form.nameRequired");
  else if (duplicate) nameError = t("categoriesPage.form.nameTaken");

  const update = (patch: Partial<FormState>) => setForm((current) => ({ ...current, ...patch }));

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setTouched(true);
    if (!trimmedName || duplicate) return;

    const request = {
      name: trimmedName,
      description: form.description.trim(),
      icon: form.icon,
      color: form.color,
      symbol: category?.symbol ?? "",
      type: form.type,
    };
    setSubmitting(true);
    try {
      if (isEdit) {
        await updateCategory(category.id, request);
        toast({ variant: "success", title: t("categoriesPage.toast.updated", { name: trimmedName }) });
      } else {
        await createCategory(request);
        toast({ variant: "success", title: t("categoriesPage.toast.created", { name: trimmedName }) });
      }
      onOpenChange(false);
      onSaved();
    } catch (error: unknown) {
      toast({
        variant: "destructive",
        title: t(isEdit ? "categoriesPage.toast.updateFailed" : "categoriesPage.toast.createFailed"),
        description: getErrorMessage(error, ""),
      });
    } finally {
      setSubmitting(false);
    }
  };

  let submitLabel = t("categoriesPage.form.create");
  if (submitting) {
    submitLabel = t("categoriesPage.form.saving");
  } else if (isEdit) {
    submitLabel = t("categoriesPage.form.save");
  }

  return (
    <Dialog open={open} onOpenChange={(next) => !submitting && onOpenChange(next)}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{t(isEdit ? "categoriesPage.form.editTitle" : "categoriesPage.form.createTitle")}</DialogTitle>
        </DialogHeader>
        <form onSubmit={handleSubmit} className="space-y-5" noValidate>
          {/* Preview */}
          <div className="flex items-center gap-3 rounded-lg border border-border bg-muted/30 p-3" aria-hidden>
            <CategoryIconTile icon={form.icon} color={form.color} type={form.type} />
            <span className="truncate font-medium">{trimmedName || t("categoriesPage.form.namePlaceholder")}</span>
          </div>

          <div className="space-y-2">
            <Label htmlFor="category-name">{t("categoriesPage.form.name")}</Label>
            <Input
              id="category-name"
              value={form.name}
              onChange={(e) => update({ name: e.target.value })}
              onBlur={() => setTouched(true)}
              placeholder={t("categoriesPage.form.namePlaceholder")}
              maxLength={NAME_MAX_LENGTH}
              aria-invalid={nameError ? true : undefined}
              aria-describedby={nameError ? "category-name-error" : undefined}
              autoComplete="off"
            />
            {nameError && (
              <p id="category-name-error" className="text-sm text-destructive">
                {nameError}
              </p>
            )}
          </div>

          <div className="space-y-2">
            <Label htmlFor="category-description">{t("categoriesPage.form.descriptionLabel")}</Label>
            <Textarea
              id="category-description"
              value={form.description}
              onChange={(e) => update({ description: e.target.value })}
              placeholder={t("categoriesPage.form.descriptionPlaceholder")}
              maxLength={DESCRIPTION_MAX_LENGTH}
              rows={2}
              aria-describedby="category-description-hint"
            />
            <p id="category-description-hint" className="text-xs text-muted-foreground">
              {t("categoriesPage.form.descriptionHint")}
            </p>
          </div>

          <fieldset className="space-y-2">
            <legend className="text-sm font-medium">{t("categoriesPage.form.type")}</legend>
            <CategoryKindToggle value={form.type} onChange={(type) => update({ type })} disabled={typeLocked} />
            {typeLocked && (
              <p className="flex items-center gap-1.5 text-xs text-muted-foreground">
                <Lock className="h-3.5 w-3.5" aria-hidden />
                {t("categoriesPage.form.typeLocked")}
              </p>
            )}
          </fieldset>

          <fieldset className="space-y-2">
            <legend className="text-sm font-medium">{t("categoriesPage.form.icon")}</legend>
            <div
              className="grid max-h-48 grid-cols-6 gap-1.5 overflow-y-auto rounded-lg border border-border p-2 sm:grid-cols-8"
              data-testid="category-icon-grid"
            >
              {CATEGORY_ICON_CHOICES.map((name) => {
                const Icon = categoryIconFor(name)!;
                const selected = form.icon === name;
                return (
                  <button
                    key={name}
                    type="button"
                    onClick={() => update({ icon: name })}
                    aria-pressed={selected}
                    aria-label={iconLabel(name)}
                    title={iconLabel(name)}
                    // min-h-0: the touch-device 44px button minimum would stretch the square
                    className={cn(
                      "flex h-10 min-h-0 w-full items-center justify-center rounded-md border transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                      selected ? "border-foreground" : "border-transparent text-muted-foreground hover:bg-muted"
                    )}
                    style={selected ? iconTileStyle(form.color) : undefined}
                  >
                    <Icon className="h-5 w-5" aria-hidden />
                  </button>
                );
              })}
            </div>
          </fieldset>

          <div className="space-y-2">
            <p id="category-color-label" className="text-sm font-medium">{t("categoriesPage.form.color")}</p>
            <ColorSwatches value={form.color} onChange={(color) => update({ color })} labelledBy="category-color-label" />
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)} disabled={submitting}>
              {t("cancel")}
            </Button>
            <Button type="submit" disabled={submitting || duplicate}>
              {submitLabel}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};
