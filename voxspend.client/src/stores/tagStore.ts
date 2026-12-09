import { create } from 'zustand';
import { Tag, TagSuggestion, CreateTagRequest, UpdateTagRequest } from '../types';
import tagService from '../services/api/tagService';
import { getErrorMessage } from "@/lib/errors";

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

// Tags are personal data and are fetched where they are used (tag page, transaction form), so they are kept in
// memory only: nothing about them is left in the browser after the user signs out.
export const useTagStore = create<TagState>()(
    (set, get) => ({
      tags: [],
      suggestions: [],
      isLoading: false,
      error: null,

      getTags: async () => {
        try {
          set({ isLoading: true, error: null });
          const tags = await tagService.getTags();
          set({ tags, isLoading: false });
        } catch (error: unknown) {
          console.error('Failed to fetch tags:', error);
          set({ 
            error: getErrorMessage(error, 'Failed to fetch tags'), 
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
        } catch (error: unknown) {
          console.error('Failed to fetch tag suggestions:', error);
          set({ error: getErrorMessage(error, 'Failed to fetch tag suggestions') });
          return [];
        }
      },

      createTag: async (tagData: CreateTagRequest) => {
        try {
          set({ isLoading: true, error: null });
          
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
          
          await get().getTags();
          
          set({ isLoading: false });
          return result;
        } catch (error: unknown) {
          console.error('Failed to create tag:', error);
          set({ 
            error: getErrorMessage(error, 'Failed to create tag'), 
            isLoading: false 
          });
          throw error;
        }
      },

      updateTag: async (id: number, tagData: UpdateTagRequest) => {
        try {
          set({ isLoading: true, error: null });
          
          const validationErrors = tagService.validateTagData(tagData);
          if (validationErrors.length > 0) {
            throw new Error(validationErrors.join(', '));
          }
          
          const result = await tagService.updateTag(id, tagData);
          
          await get().getTags();
          
          set({ isLoading: false });
          return result;
        } catch (error: unknown) {
          console.error('Failed to update tag:', error);
          set({ 
            error: getErrorMessage(error, 'Failed to update tag'), 
            isLoading: false 
          });
          throw error;
        }
      },

      deleteTag: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          await tagService.deleteTag(id);
          
          const { tags } = get();
          set({ 
            tags: tags.filter(tag => tag.id !== id),
            isLoading: false 
          });
        } catch (error: unknown) {
          console.error('Failed to delete tag:', error);
          set({ 
            error: getErrorMessage(error, 'Failed to delete tag'), 
            isLoading: false 
          });
          throw error;
        }
      },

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
    })
);

// Earlier versions kept the tag list in localStorage, where it outlived sign-out; remove that copy.
if (typeof window !== "undefined") {
  window.localStorage.removeItem("voxspend-tag-store");
}