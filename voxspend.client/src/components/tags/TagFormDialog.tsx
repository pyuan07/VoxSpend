import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Check, Save } from "lucide-react";
import { readableTextColor } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { TagBadge } from "@/components/ui/tag-badge";
import { useToast } from "@/hooks/use-toast";
import type { Tag } from "@/types";

const DEFAULT_COLOR = "#6B7280";

const TAG_COLOR_OPTIONS = [
  "#3B82F6", // blue
  "#10B981", // green
  "#F59E0B", // amber
  "#8B5CF6", // purple
  "#EF4444", // red
  "#6366F1", // indigo
  "#EC4899", // pink
  "#14B8A6", // teal
  "#F97316", // orange
  "#84CC16", // lime
  "#6B7280", // gray
  "#0EA5E9", // sky
];

export interface TagFormValues {
  name: string;
  description?: string;
  color: string;
}

interface TagFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  editingTag: Tag | null;
  /** Saves the tag and reports the outcome (errors are shown by the caller); the dialog closes on success. */
  onSubmit: (values: TagFormValues) => Promise<boolean>;
}

export function TagFormDialog({ open, onOpenChange, editingTag, onSubmit }: Readonly<TagFormDialogProps>) {
  const { t } = useTranslation();
  const { toast } = useToast();
  const isEdit = editingTag !== null;

  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [color, setColor] = useState(DEFAULT_COLOR);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!open) return;
    setName(editingTag?.name ?? "");
    setDescription(editingTag?.description ?? "");
    setColor(editingTag?.color ?? DEFAULT_COLOR);
  }, [open, editingTag]);

  const handleSubmit = async () => {
    if (!name.trim()) {
      toast({
        title: t("validationError", "Validation Error"),
        description: t("tagNameRequired", "Tag name is required"),
        variant: "destructive",
      });
      return;
    }

    setIsSubmitting(true);
    try {
      const saved = await onSubmit({
        name: name.trim(),
        description: description.trim() || undefined,
        color,
      });
      if (saved) onOpenChange(false);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{isEdit ? t("editTag", "Edit Tag") : t("createNewTag", "Create New Tag")}</DialogTitle>
        </DialogHeader>

        <div className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="tagName">{t("tagName", "Tag Name")} *</Label>
            <Input
              id="tagName"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder={t("enterTagName", "Enter tag name...")}
              maxLength={50}
            />
            <div className="text-xs text-muted-foreground">
              {t("charactersCount", "{{count}}/{{max}} characters", { count: name.length, max: 50 })}
            </div>
          </div>

          <div className="space-y-2">
            <Label htmlFor="tagDescription">{t("tagDescription", "Description (Optional)")}</Label>
            <Textarea
              id="tagDescription"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t("enterTagDescription", "Enter tag description...")}
              rows={3}
              maxLength={200}
            />
            <div className="text-xs text-muted-foreground">
              {t("charactersCount", "{{count}}/{{max}} characters", { count: description.length, max: 200 })}
            </div>
          </div>

          <div className="space-y-2">
            <Label id="tag-color-label">{t("tagColor", "Tag Color")}</Label>
            <div className="grid grid-cols-6 justify-items-center gap-2" role="group" aria-labelledby="tag-color-label">
              {TAG_COLOR_OPTIONS.map((optionColor) => (
                <button
                  key={optionColor}
                  type="button"
                  onClick={() => setColor(optionColor)}
                  // min-h-0: the touch-device 44px button minimum would stretch the circle into an oval
                  className={`flex h-11 w-11 min-h-0 items-center justify-center rounded-full border-2 transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 ${
                    color === optionColor ? "scale-110 border-foreground" : "border-transparent hover:scale-105"
                  }`}
                  style={{ backgroundColor: optionColor, color: readableTextColor(optionColor) }}
                  title={t(`ux.colors.${optionColor}`, optionColor)}
                  aria-label={t(`ux.colors.${optionColor}`, optionColor)}
                  aria-pressed={color === optionColor}
                >
                  {color === optionColor && <Check className="h-5 w-5" aria-hidden />}
                </button>
              ))}
            </div>

            <div className="mt-3">
              <Label className="text-sm">{t("preview", "Preview")}:</Label>
              <div className="mt-1">
                <TagBadge
                  tag={{
                    id: 0,
                    name: name || t("tagName"),
                    color,
                    createdAt: "",
                    updatedAt: "",
                  }}
                  size="md"
                />
              </div>
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => onOpenChange(false)} disabled={isSubmitting}>
              {t("cancel", "Cancel")}
            </Button>
            <Button onClick={handleSubmit} disabled={!name.trim() || isSubmitting}>
              <Save className="mr-2 h-4 w-4" />
              {isSubmitting ? t("saving", "Saving...") : isEdit ? t("updateTag", "Update Tag") : t("createTag", "Create Tag")}
            </Button>
          </DialogFooter>
        </div>
      </DialogContent>
    </Dialog>
  );
}
