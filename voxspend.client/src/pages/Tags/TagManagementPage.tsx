import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Plus, Edit2, Trash2, Save, Tag as TagIcon, Search, Check } from 'lucide-react';
import { readableTextColor } from '../../lib/utils';
import { Button } from '../../components/ui/button';
import { Input } from '../../components/ui/input';
import { Label } from '../../components/ui/label';
import { Textarea } from '../../components/ui/textarea';
import { LoadingState } from '../../components/ui/loading-state';
import { ErrorState } from '../../components/ui/error-state';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../components/ui/dialog';
import { ConfirmDialog } from '../../components/ui/confirm-dialog';
import { TagBadge } from '../../components/ui/tag-badge';
import { useTagStore } from '../../stores/tagStore';
import { Tag, CreateTagRequest, UpdateTagRequest } from '../../types';
import { useToast } from '../../hooks/use-toast';
import MainLayout from '../../components/layout/MainLayout';
import { PageHeader } from "@/components/ui/page-header";
import { getErrorMessage } from "@/lib/errors";
import { formatDate } from '@/lib/dateLocale';

const TagManagementPage: React.FC = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  
  const {
    tags,
    isLoading,
    error,
    getTags,
    createTag,
    updateTag,
    deleteTag,
    clearError
  } = useTagStore();

  // Local state
  const [searchTerm, setSearchTerm] = useState('');
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [selectedTag, setSelectedTag] = useState<Tag | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [deletingTag, setDeletingTag] = useState<Tag | null>(null);

  // Form state
  const [formData, setFormData] = useState({
    name: '',
    description: '',
    color: '#6B7280'
  });

  // Color options for tag selection
  const colorOptions = [
    '#3B82F6', // blue
    '#10B981', // green
    '#F59E0B', // yellow
    '#8B5CF6', // purple
    '#EF4444', // red
    '#6366F1', // indigo
    '#EC4899', // pink
    '#14B8A6', // teal
    '#F97316', // orange
    '#84CC16', // lime
    '#6B7280', // gray
    '#0EA5E9', // sky
  ];

  // Load tags on component mount
  useEffect(() => {
    getTags();
  }, [getTags]);

  // Clear error when component unmounts
  useEffect(() => {
    return () => clearError();
  }, [clearError]);

  // Filter tags based on search term
  const filteredTags = searchTerm.trim() 
    ? tags.filter(tag => 
        tag.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
        tag.description?.toLowerCase().includes(searchTerm.toLowerCase())
      )
    : tags;

  const resetForm = () => {
    setFormData({
      name: '',
      description: '',
      color: '#6B7280'
    });
  };

  const handleCreateTag = async () => {
    if (!formData.name.trim()) {
      toast({
        title: t('validationError', 'Validation Error'),
        description: t('tagNameRequired', 'Tag name is required'),
        variant: "destructive"
      });
      return;
    }

    setIsSubmitting(true);
    try {
      const createData: CreateTagRequest = {
        name: formData.name.trim(),
        description: formData.description.trim() || undefined,
        color: formData.color
      };

      await createTag(createData);
      
      toast({
        title: t('success', 'Success'),
        description: t('tagCreatedSuccessfully', 'Tag created successfully!'),
      });
      
      setIsCreateModalOpen(false);
      resetForm();
    } catch (error: unknown) {
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('failedToCreateTag', 'Failed to create tag')),
        variant: "destructive"
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleEditTag = async () => {
    if (!selectedTag || !formData.name.trim()) return;

    setIsSubmitting(true);
    try {
      const updateData: UpdateTagRequest = {
        name: formData.name.trim(),
        description: formData.description.trim() || undefined,
        color: formData.color
      };

      await updateTag(selectedTag.id, updateData);
      
      toast({
        title: t('success', 'Success'),
        description: t('tagUpdatedSuccessfully', 'Tag updated successfully!'),
      });
      
      setIsEditModalOpen(false);
      setSelectedTag(null);
      resetForm();
    } catch (error: unknown) {
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('failedToUpdateTag', 'Failed to update tag')),
        variant: "destructive"
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleDeleteTag = async (tag: Tag) => {
    try {
      await deleteTag(tag.id);
      toast({
        title: t('success', 'Success'),
        description: t('tagDeletedSuccessfully', 'Tag deleted successfully!'),
      });
    } catch (error: unknown) {
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('failedToDeleteTag', 'Failed to delete tag')),
        variant: "destructive"
      });
    }
  };

  const openEditModal = (tag: Tag) => {
    setSelectedTag(tag);
    setFormData({
      name: tag.name,
      description: tag.description || '',
      color: tag.color
    });
    setIsEditModalOpen(true);
  };

  const openCreateModal = () => {
    resetForm();
    setIsCreateModalOpen(true);
  };

  const closeModals = () => {
    setIsCreateModalOpen(false);
    setIsEditModalOpen(false);
    setSelectedTag(null);
    resetForm();
  };

  // A render function, not a nested component: a component declared here would be a new type on
  // every render, so React would remount the form and the input would lose focus on each keystroke.
  const renderTagForm = (isEdit: boolean) => (
    <div className="space-y-4">
      <div className="space-y-2">
        <Label htmlFor="tagName">{t('tagName', 'Tag Name')} *</Label>
        <Input
          id="tagName"
          value={formData.name}
          onChange={(e) => setFormData({ ...formData, name: e.target.value })}
          placeholder={t('enterTagName', 'Enter tag name...')}
          maxLength={50}
        />
        <div className="text-xs text-muted-foreground">
          {t('charactersCount', '{count}/{max} characters', { count: formData.name.length, max: 50 })}
        </div>
      </div>

      <div className="space-y-2">
        <Label htmlFor="tagDescription">{t('tagDescription', 'Description (Optional)')}</Label>
        <Textarea
          id="tagDescription"
          value={formData.description}
          onChange={(e) => setFormData({ ...formData, description: e.target.value })}
          placeholder={t('enterTagDescription', 'Enter tag description...')}
          rows={3}
          maxLength={200}
        />
        <div className="text-xs text-muted-foreground">
          {t('charactersCount', '{count}/{max} characters', { count: formData.description.length, max: 200 })}
        </div>
      </div>

      <div className="space-y-2">
        <Label>{t('tagColor', 'Tag Color')}</Label>
        <div className="grid grid-cols-6 justify-items-center gap-2">
          {colorOptions.map((color) => (
            <button
              key={color}
              type="button"
              onClick={() => setFormData({ ...formData, color })}
              // min-h-0: the touch-device 44px button minimum would stretch the circle into an oval
              className={`flex h-11 w-11 min-h-0 items-center justify-center rounded-full border-2 transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 ${
                formData.color === color
                  ? 'border-foreground scale-110'
                  : 'border-transparent hover:scale-105'
              }`}
              style={{ backgroundColor: color, color: readableTextColor(color) }}
              title={t(`ux.colors.${color}`, color)}
              aria-label={t(`ux.colors.${color}`, color)}
              aria-pressed={formData.color === color}
            >
              {/* Selected is shown by a tick too, not only by the ring */}
              {formData.color === color && <Check className="h-5 w-5" aria-hidden />}
            </button>
          ))}
        </div>
        
        {/* Preview */}
        <div className="mt-3">
          <Label className="text-sm">{t('preview', 'Preview')}:</Label>
          <div className="mt-1">
            <TagBadge 
              tag={{ 
                id: 0, 
                name: formData.name || 'Tag Name', 
                color: formData.color,
                createdAt: '',
                updatedAt: ''
              }} 
              size="md"
            />
          </div>
        </div>
      </div>

      <DialogFooter>
        <Button variant="outline" onClick={closeModals} disabled={isSubmitting}>
          {t('cancel', 'Cancel')}
        </Button>
        <Button 
          onClick={isEdit ? handleEditTag : handleCreateTag} 
          disabled={!formData.name.trim() || isSubmitting}
        >
          <Save className="h-4 w-4 mr-2" />
          {isSubmitting ? t('saving', 'Saving...') : (isEdit ? t('updateTag', 'Update Tag') : t('createTag', 'Create Tag'))}
        </Button>
      </DialogFooter>
    </div>
  );

  return (
    <MainLayout>
      <div>
        <PageHeader
          title={t('tagManagement', 'Tag Management')}
          description={t('createAndManageTags', 'Create and manage tags to organize your transactions')}
        />

        {/* Actions Bar */}
        <div className="flex flex-col sm:flex-row gap-4 mb-6">
          <div className="relative flex-1">
            <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 h-4 w-4 text-muted-foreground" aria-hidden />
            <Input
              type="search"
              aria-label={t('searchTags', 'Search tags...')}
              placeholder={t('searchTags', 'Search tags...')}
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="pl-10"
            />
          </div>
          
          <Button onClick={openCreateModal} className="shrink-0">
            <Plus className="h-4 w-4 mr-2" />
            {t('createTag', 'Create Tag')}
          </Button>
        </div>

        {/* Load errors replace the list (with a retry); other errors are toasted where they happen */}

        {/* Tags */}
        <div className="overflow-hidden rounded-lg border border-border bg-card">
          {isLoading && tags.length === 0 ? (
            <LoadingState message={t('loadingTags', 'Loading tags...')} />
          ) : error && tags.length === 0 ? (
            <ErrorState message={error} onRetry={() => getTags()} />
          ) : filteredTags.length === 0 ? (
            <div className="p-8 text-center">
              <TagIcon className="h-12 w-12 mx-auto text-muted-foreground mb-4" />
              <h3 className="text-lg font-medium text-foreground mb-2">
                {searchTerm ? t('noMatchingTagsFound', 'No matching tags found') : t('noTagsYet', 'No tags yet')}
              </h3>
              <p className="text-muted-foreground mb-4">
                {searchTerm 
                  ? t('tryAdjustingSearchTerm', 'Try adjusting your search term')
                  : t('createFirstTagToOrganize', 'Create your first tag to start organizing transactions')
                }
              </p>
              {!searchTerm && (
                <Button onClick={openCreateModal}>
                  <Plus className="h-4 w-4 mr-2" />
                  {t('createYourFirstTag', 'Create Your First Tag')}
                </Button>
              )}
            </div>
          ) : (
            // One row layout for every width: no table to scroll sideways on phones.
            <ul className="divide-y divide-border">
              {filteredTags.map((tag) => (
                <li key={tag.id} className="flex items-center gap-3 px-4 py-3">
                  <div className="min-w-0 flex-1 sm:flex sm:items-center sm:gap-6">
                    <div className="sm:w-48 sm:shrink-0">
                      <TagBadge tag={tag} size="md" />
                    </div>
                    {tag.description ? (
                      <p className="mt-1 truncate text-sm text-muted-foreground sm:mt-0 sm:flex-1">{tag.description}</p>
                    ) : (
                      <p className="hidden text-sm text-muted-foreground/70 sm:block sm:flex-1">
                        {t('noDescription', 'No description')}
                      </p>
                    )}
                    <p className="hidden shrink-0 text-sm tabular-nums text-muted-foreground sm:block">
                      {formatDate(tag.createdAt, { dateStyle: "medium" })}
                    </p>
                  </div>
                  <div className="flex shrink-0 gap-1">
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => openEditModal(tag)}
                      className="h-10 w-10 p-0"
                      aria-label={`${t('edit')} ${tag.name}`}
                    >
                      <Edit2 className="h-4 w-4" />
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => setDeletingTag(tag)}
                      className="h-10 w-10 p-0 text-destructive hover:text-destructive"
                      aria-label={`${t('delete')} ${tag.name}`}
                    >
                      <Trash2 className="h-4 w-4" />
                    </Button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>

        {/* Create Tag Modal */}
        <Dialog open={isCreateModalOpen} onOpenChange={setIsCreateModalOpen}>
          <DialogContent className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>{t('createNewTag', 'Create New Tag')}</DialogTitle>
            </DialogHeader>
            {renderTagForm(false)}
          </DialogContent>
        </Dialog>

        <ConfirmDialog
          open={deletingTag !== null}
          onOpenChange={(open) => !open && setDeletingTag(null)}
          title={t('deleteTag', 'Delete Tag')}
          description={t('deleteTagConfirm', 'Are you sure you want to delete the tag "{{tagName}}"? This action cannot be undone.', { tagName: deletingTag?.name ?? '' })}
          onConfirm={() => deletingTag ? handleDeleteTag(deletingTag) : undefined}
        />

        {/* Edit Tag Modal */}
        <Dialog open={isEditModalOpen} onOpenChange={setIsEditModalOpen}>
          <DialogContent className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>{t('editTag', 'Edit Tag')}</DialogTitle>
            </DialogHeader>
            {renderTagForm(true)}
          </DialogContent>
        </Dialog>
      </div>
    </MainLayout>
  );
};

export default TagManagementPage;