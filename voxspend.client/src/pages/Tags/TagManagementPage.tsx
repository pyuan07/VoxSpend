import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Plus, Edit2, Trash2, Save, X, Tag as TagIcon, Search } from 'lucide-react';
import { Button } from '../../components/ui/button';
import { Input } from '../../components/ui/input';
import { Label } from '../../components/ui/label';
import { Textarea } from '../../components/ui/textarea';
import { Card, CardContent, CardHeader, CardTitle } from '../../components/ui/card';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from '../../components/ui/dialog';
import { Badge } from '../../components/ui/badge';
import { TagBadge } from '../../components/ui/tag-badge';
import { useTagStore } from '../../stores/tagStore';
import { Tag, CreateTagRequest, UpdateTagRequest } from '../../types';
import { useToast } from '../../hooks/use-toast';
import MainLayout from '../../components/layout/MainLayout';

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
    searchTags,
    clearError
  } = useTagStore();

  // Local state
  const [searchTerm, setSearchTerm] = useState('');
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [selectedTag, setSelectedTag] = useState<Tag | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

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
    ? searchTags(tags, searchTerm)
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
        title: "Validation Error",
        description: "Tag name is required",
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
        title: "Success",
        description: "Tag created successfully!",
      });
      
      setIsCreateModalOpen(false);
      resetForm();
    } catch (error: any) {
      toast({
        title: "Error",
        description: error.message || "Failed to create tag",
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
        title: "Success",
        description: "Tag updated successfully!",
      });
      
      setIsEditModalOpen(false);
      setSelectedTag(null);
      resetForm();
    } catch (error: any) {
      toast({
        title: "Error",
        description: error.message || "Failed to update tag",
        variant: "destructive"
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleDeleteTag = async (tag: Tag) => {
    if (!confirm(`Are you sure you want to delete the tag "${tag.name}"? This action cannot be undone.`)) {
      return;
    }

    try {
      await deleteTag(tag.id);
      toast({
        title: "Success",
        description: "Tag deleted successfully!",
      });
    } catch (error: any) {
      toast({
        title: "Error",
        description: error.message || "Failed to delete tag",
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

  const TagForm = ({ isEdit = false }: { isEdit?: boolean }) => (
    <div className="space-y-4">
      <div className="space-y-2">
        <Label htmlFor="tagName">Tag Name *</Label>
        <Input
          id="tagName"
          value={formData.name}
          onChange={(e) => setFormData({ ...formData, name: e.target.value })}
          placeholder="Enter tag name..."
          maxLength={50}
        />
        <div className="text-xs text-muted-foreground">
          {formData.name.length}/50 characters
        </div>
      </div>

      <div className="space-y-2">
        <Label htmlFor="tagDescription">Description (Optional)</Label>
        <Textarea
          id="tagDescription"
          value={formData.description}
          onChange={(e) => setFormData({ ...formData, description: e.target.value })}
          placeholder="Enter tag description..."
          rows={3}
          maxLength={200}
        />
        <div className="text-xs text-muted-foreground">
          {formData.description.length}/200 characters
        </div>
      </div>

      <div className="space-y-2">
        <Label>Tag Color</Label>
        <div className="grid grid-cols-6 gap-2">
          {colorOptions.map((color) => (
            <button
              key={color}
              type="button"
              onClick={() => setFormData({ ...formData, color })}
              className={`w-8 h-8 rounded-full border-2 transition-all ${
                formData.color === color 
                  ? 'border-primary scale-110' 
                  : 'border-border hover:scale-105'
              }`}
              style={{ backgroundColor: color }}
              title={color}
            />
          ))}
        </div>
        
        {/* Preview */}
        <div className="mt-3">
          <Label className="text-sm">Preview:</Label>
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

      <div className="flex justify-end gap-2 pt-4 border-t">
        <Button variant="outline" onClick={closeModals} disabled={isSubmitting}>
          <X className="h-4 w-4 mr-2" />
          Cancel
        </Button>
        <Button 
          onClick={isEdit ? handleEditTag : handleCreateTag} 
          disabled={!formData.name.trim() || isSubmitting}
        >
          <Save className="h-4 w-4 mr-2" />
          {isSubmitting ? 'Saving...' : (isEdit ? 'Update Tag' : 'Create Tag')}
        </Button>
      </div>
    </div>
  );

  return (
    <MainLayout>
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="mb-6">
          <h1 className="text-3xl font-bold text-foreground mb-2">Tag Management</h1>
          <p className="text-muted-foreground">
            Create and manage tags to organize your transactions
          </p>
        </div>

        {/* Actions Bar */}
        <div className="flex flex-col sm:flex-row gap-4 mb-6">
          <div className="relative flex-1">
            <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 h-4 w-4 text-muted-foreground" />
            <Input
              placeholder="Search tags..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="pl-10"
            />
          </div>
          
          <Button onClick={openCreateModal} className="shrink-0">
            <Plus className="h-4 w-4 mr-2" />
            Create Tag
          </Button>
        </div>

        {/* Error Display */}
        {error && (
          <Card className="mb-6 border-destructive">
            <CardContent className="p-4">
              <div className="text-destructive text-sm">{error}</div>
            </CardContent>
          </Card>
        )}

        {/* Tags Table */}
        <div className="rounded-md border">
          {isLoading ? (
            <div className="p-8 text-center">
              <div className="text-muted-foreground">Loading tags...</div>
            </div>
          ) : filteredTags.length === 0 ? (
            <div className="p-8 text-center">
              <TagIcon className="h-12 w-12 mx-auto text-muted-foreground mb-4" />
              <h3 className="text-lg font-medium text-foreground mb-2">
                {searchTerm ? 'No matching tags found' : 'No tags yet'}
              </h3>
              <p className="text-muted-foreground mb-4">
                {searchTerm 
                  ? 'Try adjusting your search term'
                  : 'Create your first tag to start organizing transactions'
                }
              </p>
              {!searchTerm && (
                <Button onClick={openCreateModal}>
                  <Plus className="h-4 w-4 mr-2" />
                  Create Your First Tag
                </Button>
              )}
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full">
                <thead className="border-b bg-muted/50">
                  <tr>
                    <th className="text-left p-4 font-medium">Tag</th>
                    <th className="text-left p-4 font-medium">Description</th>
                    <th className="text-left p-4 font-medium">Created</th>
                    <th className="text-right p-4 font-medium">Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredTags.map((tag, index) => (
                    <tr key={tag.id} className={`border-b hover:bg-muted/25 ${index % 2 === 0 ? 'bg-background' : 'bg-muted/10'}`}>
                      <td className="p-4">
                        <TagBadge tag={tag} size="md" />
                      </td>
                      <td className="p-4">
                        <span className="text-sm text-muted-foreground">
                          {tag.description || 'No description'}
                        </span>
                      </td>
                      <td className="p-4">
                        <span className="text-sm text-muted-foreground">
                          {new Date(tag.createdAt).toLocaleDateString()}
                        </span>
                      </td>
                      <td className="p-4">
                        <div className="flex justify-end gap-1">
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => openEditModal(tag)}
                            className="h-8 w-8 p-0"
                          >
                            <Edit2 className="h-3 w-3" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => handleDeleteTag(tag)}
                            className="h-8 w-8 p-0 text-destructive hover:text-destructive"
                          >
                            <Trash2 className="h-3 w-3" />
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {/* Create Tag Modal */}
        <Dialog open={isCreateModalOpen} onOpenChange={setIsCreateModalOpen}>
          <DialogContent className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>Create New Tag</DialogTitle>
            </DialogHeader>
            <TagForm />
          </DialogContent>
        </Dialog>

        {/* Edit Tag Modal */}
        <Dialog open={isEditModalOpen} onOpenChange={setIsEditModalOpen}>
          <DialogContent className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>Edit Tag</DialogTitle>
            </DialogHeader>
            <TagForm isEdit />
          </DialogContent>
        </Dialog>
      </div>
    </MainLayout>
  );
};

export default TagManagementPage;