import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { Tag, TagSuggestion, CreateTagRequest, UpdateTagRequest } from '../types';
import tagService from '../services/api/tagService';
import { asApiError } from "@/lib/utils";

interface TagState {
  // State
  tags: Tag[];
  suggestions: TagSuggestion[];
  isLoading: boolean;
  error: string | null;

  // Actions
  getTags: () => Promise<void>;
  getTagSuggestions: (searchTerm?: string, limit?: number) => Promise<TagSuggestion[]>;
  createTag: (tagData: CreateTagRequest) => Promise<{ id: number; name: string }>;
  updateTag: (id: number, tagData: UpdateTagRequest) => Promise<{ id: number; name: string }>;
  deleteTag: (id: number) => Promise<void>;
  clearError: () => void;
  
  // Helper methods
  findTagById: (id: number) => Tag | undefined;
  searchTags: (searchTerm: string) => Tag[];
}

export const useTagStore = create<TagState>()(
  persist(
    (set, get) => ({
      // Initial state
      tags: [],
      suggestions: [],
      isLoading: false,
      error: null,

      // Get all tags
      getTags: async () => {
        try {
          set({ isLoading: true, error: null });
          const tags = await tagService.getTags();
          set({ tags, isLoading: false });
        } catch (caught) {
          const error = asApiError(caught);
          console.error('Failed to fetch tags:', error);
          set({ 
            error: error.message || 'Failed to fetch tags', 
            isLoading: false 
          });
        }
      },

      // Get tag suggestions for autocomplete
      getTagSuggestions: async (searchTerm?: string, limit: number = 10) => {
        try {
          set({ error: null });
          const suggestions = await tagService.getTagSuggestions(searchTerm, limit);
          set({ suggestions });
          return suggestions;
        } catch (caught) {
          const error = asApiError(caught);
          console.error('Failed to fetch tag suggestions:', error);
          set({ error: error.message || 'Failed to fetch tag suggestions' });
          return [];
        }
      },

      // Create a new tag
      createTag: async (tagData: CreateTagRequest) => {
        try {
          set({ isLoading: true, error: null });
          
          // Validate data
          const validationErrors = tagService.validateTagData(tagData);
          if (validationErrors.length > 0) {
            throw new Error(validationErrors.join(', '));
          }
          
          // Create tag with default color if not provided
          const tagToCreate = {
            ...tagData,
            color: tagData.color || tagService.generateDefaultColor()
          };
          
          const result = await tagService.createTag(tagToCreate);
          
          // Refresh tags list
          await get().getTags();
          
          set({ isLoading: false });
          return result;
        } catch (caught) {
          const error = asApiError(caught);
          console.error('Failed to create tag:', error);
          set({ 
            error: error.message || 'Failed to create tag', 
            isLoading: false 
          });
          throw error;
        }
      },

      // Update an existing tag
      updateTag: async (id: number, tagData: UpdateTagRequest) => {
        try {
          set({ isLoading: true, error: null });
          
          // Validate data
          const validationErrors = tagService.validateTagData(tagData);
          if (validationErrors.length > 0) {
            throw new Error(validationErrors.join(', '));
          }
          
          const result = await tagService.updateTag(id, tagData);
          
          // Refresh tags list
          await get().getTags();
          
          set({ isLoading: false });
          return result;
        } catch (caught) {
          const error = asApiError(caught);
          console.error('Failed to update tag:', error);
          set({ 
            error: error.message || 'Failed to update tag', 
            isLoading: false 
          });
          throw error;
        }
      },

      // Delete a tag
      deleteTag: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          await tagService.deleteTag(id);
          
          // Remove from local state
          const { tags } = get();
          set({ 
            tags: tags.filter(tag => tag.id !== id),
            isLoading: false 
          });
        } catch (caught) {
          const error = asApiError(caught);
          console.error('Failed to delete tag:', error);
          set({ 
            error: error.message || 'Failed to delete tag', 
            isLoading: false 
          });
          throw error;
        }
      },

      // Clear error state
      clearError: () => set({ error: null }),

      // Helper: Find tag by ID
      findTagById: (id: number) => {
        const { tags } = get();
        return tags.find(tag => tag.id === id);
      },

      // Helper: Search tags by name/description
      searchTags: (searchTerm: string) => {
        const { tags } = get();
        if (!searchTerm || typeof searchTerm !== 'string') return tags;
        const term = searchTerm.toLowerCase().trim();
        if (!term) return tags;
        
        return tags.filter(tag => 
          tag.name.toLowerCase().includes(term) ||
          (tag.description && tag.description.toLowerCase().includes(term))
        );
      },
    }),
    {
      name: 'voxspend-tag-store',
      // Only persist tags, not loading states or errors
      partialize: (state) => ({
        tags: state.tags,
      }),
    }
  )
);