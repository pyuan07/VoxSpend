import React, { useState, useEffect } from "react";
import { EmptyState } from "@/components/ui/empty-state";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { ChevronRight, Plus, Edit2, Trash2, Tag as TagIcon, Search } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { TagBadge } from "@/components/ui/tag-badge";
import { TagFormDialog, type TagFormValues } from "@/components/tags/TagFormDialog";
import { useTagStore } from "@/stores/tagStore";
import type { Tag } from "@/types";
import { useToast } from "@/hooks/use-toast";
import MainLayout from "@/components/layout/MainLayout";
import { PageHeader } from "@/components/ui/page-header";
import { getErrorMessage } from "@/lib/errors";
import { cn } from "@/lib/utils";
import { useTransactionStore } from "@/stores/transactionStore";

const TagsEmptyState = ({ searching, onCreate }: Readonly<{ searching: boolean; onCreate: () => void }>) => {
  const { t } = useTranslation();
  return (
    <EmptyState
      icon={TagIcon}
      className="border-0 bg-transparent"
      title={searching ? t("noMatchingTagsFound", "No matching tags found") : t("noTagsYet", "No tags yet")}
      description={
        searching
          ? t("tryAdjustingSearchTerm", "Try adjusting your search term")
          : t("createFirstTagToOrganize", "Create your first tag to start organizing transactions")
      }
      action={
        !searching && (
          <Button onClick={onCreate} className="gap-2">
            <Plus className="h-4 w-4" aria-hidden />
            {t("ux.addTag")}
          </Button>
        )
      }
    />
  );
};

interface TagRowProps {
  tag: Tag;
  onOpen: (tag: Tag) => void;
  onEdit: (tag: Tag) => void;
  onDelete: (tag: Tag) => void;
}

const TagRow = ({ tag, onOpen, onEdit, onDelete }: Readonly<TagRowProps>) => {
  const { t } = useTranslation();
  const used = tag.transactionCount !== 0;
  return (
    <li className={cn("relative flex items-center gap-3 px-4 py-3", used && "transition-colors hover:bg-muted/50")}>
      <div className="min-w-0 flex-1 sm:flex sm:items-center sm:gap-6">
        <div className="sm:w-48 sm:shrink-0">
          <TagBadge tag={tag} size="md" />
        </div>
        {tag.description && (
          <p className="mt-1 truncate text-sm text-muted-foreground sm:mt-0 sm:flex-1">{tag.description}</p>
        )}
        {used ? (
          // Stretched over the row, so a tap anywhere but the buttons opens the tag's transactions
          <button
            type="button"
            onClick={() => onOpen(tag)}
            aria-label={t("ux.viewTransactionsOf", { name: tag.name })}
            className="mt-1 flex min-h-0 items-center gap-0.5 text-sm tabular-nums text-primary after:absolute after:inset-0 focus:outline-none focus-visible:after:ring-2 focus-visible:after:ring-inset focus-visible:after:ring-ring sm:ml-auto sm:mt-0 sm:shrink-0"
          >
            {tag.transactionCount === undefined
              ? t("ux.viewTransactions")
              : t("ux.transactionCount", { count: tag.transactionCount })}
            <ChevronRight className="h-4 w-4" aria-hidden />
          </button>
        ) : (
          <p className="mt-1 text-sm text-muted-foreground sm:ml-auto sm:mt-0 sm:shrink-0">{t("categoriesPage.usage", { count: 0 })}</p>
        )}
      </div>
      <div className="relative z-[1] flex shrink-0 gap-1">
        <Button
          variant="ghost"
          size="sm"
          onClick={() => onEdit(tag)}
          className="h-10 w-10 p-0"
          aria-label={`${t("edit")} ${tag.name}`}
        >
          <Edit2 className="h-4 w-4" aria-hidden />
        </Button>
        <Button
          variant="ghost"
          size="sm"
          onClick={() => onDelete(tag)}
          className="h-10 w-10 p-0 text-destructive hover:text-destructive"
          aria-label={`${t("delete")} ${tag.name}`}
        >
          <Trash2 className="h-4 w-4" aria-hidden />
        </Button>
      </div>
    </li>
  );
};

const TagManagementPage: React.FC = () => {
  const { t } = useTranslation();
  const { toast } = useToast();

  const { tags, isLoading, error, getTags, createTag, updateTag, deleteTag, clearError } = useTagStore();

  const [searchTerm, setSearchTerm] = useState("");
  const [formOpen, setFormOpen] = useState(false);
  const [editingTag, setEditingTag] = useState<Tag | null>(null);
  const [deletingTag, setDeletingTag] = useState<Tag | null>(null);

  useEffect(() => {
    void getTags();
  }, [getTags]);

  useEffect(() => {
    return () => clearError();
  }, [clearError]);

  const filteredTags = searchTerm.trim()
    ? tags.filter(
        (tag) =>
          tag.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
          tag.description?.toLowerCase().includes(searchTerm.toLowerCase())
      )
    : tags;

  const navigate = useNavigate();
  const showOnly = useTransactionStore((state) => state.showOnly);
  const openTransactions = (tag: Tag) => {
    showOnly({ tagId: tag.id });
    void navigate("/transactions");
  };

  const openCreateModal = () => {
    setEditingTag(null);
    setFormOpen(true);
  };

  const openEditModal = (tag: Tag) => {
    setEditingTag(tag);
    setFormOpen(true);
  };

  const handleSaveTag = async (values: TagFormValues): Promise<boolean> => {
    try {
      if (editingTag) {
        await updateTag(editingTag.id, values);
        toast({ variant: "success", title: t("tagUpdatedSuccessfully", "Tag updated successfully!") });
      } else {
        await createTag(values);
        toast({ variant: "success", title: t("tagCreatedSuccessfully", "Tag created successfully!") });
      }
      return true;
    } catch (err: unknown) {
      const fallback = editingTag ? t("failedToUpdateTag", "Failed to update tag") : t("failedToCreateTag", "Failed to create tag");
      toast({ title: t("error", "Error"), description: getErrorMessage(err, fallback), variant: "destructive" });
      return false;
    }
  };

  const handleDeleteTag = async (tag: Tag) => {
    try {
      await deleteTag(tag.id);
      toast({ variant: "success", title: t("tagDeletedSuccessfully", "Tag deleted successfully!") });
    } catch (err: unknown) {
      toast({
        title: t("error", "Error"),
        description: getErrorMessage(err, t("failedToDeleteTag", "Failed to delete tag")),
        variant: "destructive",
      });
    }
  };

  const renderTags = () => {
    if (isLoading && tags.length === 0) return <LoadingState message={t("loadingTags", "Loading tags...")} />;
    if (error && tags.length === 0) return <ErrorState message={error} onRetry={() => getTags()} />;
    if (filteredTags.length === 0) return <TagsEmptyState searching={!!searchTerm} onCreate={openCreateModal} />;
    return (
      <ul className="divide-y divide-border">
        {filteredTags.map((tag) => (
          <TagRow key={tag.id} tag={tag} onOpen={openTransactions} onEdit={openEditModal} onDelete={setDeletingTag} />
        ))}
      </ul>
    );
  };

  return (
    <MainLayout>
      <div>
        <PageHeader
          title={t("tags", "Tags")}
          description={t("createAndManageTags", "Create and manage tags to organize your transactions")}
          actions={
            <Button onClick={openCreateModal} className="gap-2">
              <Plus className="h-4 w-4" aria-hidden />
              {t("ux.addTag")}
            </Button>
          }
        />

        <div className="mb-6">
          <div className="relative">
            <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 transform text-muted-foreground" aria-hidden />
            <Input
              type="search"
              aria-label={t("searchTags", "Search tags...")}
              placeholder={t("searchTags", "Search tags...")}
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="pl-10"
            />
          </div>
        </div>

        <div className="overflow-hidden rounded-xl border border-border bg-card shadow-sm">{renderTags()}</div>

        <TagFormDialog
          open={formOpen}
          // editingTag is set again when the dialog opens; keeping it while closing avoids the title
          // switching to "Create" during the close animation.
          onOpenChange={setFormOpen}
          editingTag={editingTag}
          onSubmit={handleSaveTag}
        />

        <ConfirmDialog
          open={deletingTag !== null}
          onOpenChange={(open) => !open && setDeletingTag(null)}
          title={t("deleteTag", "Delete Tag")}
          description={t("deleteTagConfirm", 'Are you sure you want to delete the tag "{{tagName}}"? This action cannot be undone.', {
            tagName: deletingTag?.name ?? "",
          })}
          onConfirm={() => (deletingTag ? handleDeleteTag(deletingTag) : undefined)}
        />
      </div>
    </MainLayout>
  );
};

export default TagManagementPage;
