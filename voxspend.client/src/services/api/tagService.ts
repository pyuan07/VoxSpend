import apiClient from './apiClient';
import { 
  Tag, 
  TagSuggestion, 
  CreateTagRequest, 
  UpdateTagRequest
} from '../../types';
import { asApiError } from "@/lib/utils";

class TagService {
  private readonly baseUrl = '/tags';

  /**
   * Get all tags for the current user
   */
  async getTags(): Promise<Tag[]> {
    const response = await apiClient.get<Tag[]>(this.baseUrl);
    return response.data || [];
  }

  /**
   * Get tag suggestions for autocomplete
   * @param searchTerm Optional search term to filter suggestions
   * @param limit Maximum number of suggestions (default: 10)
   */
  async getTagSuggestions(searchTerm?: string, limit: number = 10): Promise<TagSuggestion[]> {
    const params = new URLSearchParams();
    if (searchTerm) params.append('searchTerm', searchTerm);
    params.append('limit', limit.toString());

    const response = await apiClient.get<TagSuggestion[]>(
      `${this.baseUrl}/suggestions?${params.toString()}`
    );
    return response.data || [];
  }

  /**
   * Get a specific tag by ID
   * @param id Tag ID
   */
  async getTagById(id: number): Promise<Tag | null> {
    try {
      const response = await apiClient.get<Tag>(`${this.baseUrl}/${id}`);
      return response.data || null;
    } catch (caught) {
      const error = asApiError(caught);
      if (error.response?.status === 404) {
        return null;
      }
      throw error;
    }
  }

  /**
   * Create a new tag
   * @param tagData Tag creation data
   */
  async createTag(tagData: CreateTagRequest): Promise<{ id: number; name: string }> {
    const response = await apiClient.post<{ id: number; name: string }>(
      this.baseUrl, 
      tagData
    );
    
    if (!response.data) {
      throw new Error('Failed to create tag - no data returned');
    }
    
    return response.data;
  }

  /**
   * Update an existing tag
   * @param id Tag ID
   * @param tagData Tag update data
   */
  async updateTag(id: number, tagData: UpdateTagRequest): Promise<{ id: number; name: string }> {
    const response = await apiClient.put<{ id: number; name: string }>(
      `${this.baseUrl}/${id}`, 
      tagData
    );
    
    if (!response.data) {
      throw new Error('Failed to update tag - no data returned');
    }
    
    return response.data;
  }

  /**
   * Delete a tag
   * @param id Tag ID
   */
  async deleteTag(id: number): Promise<void> {
    await apiClient.delete(`${this.baseUrl}/${id}`);
  }

  /**
   * Search tags by name (client-side utility for existing tags)
   * @param tags Array of tags to search through
   * @param searchTerm Search term
   */
  searchTags(tags: Tag[], searchTerm: string): Tag[] {
    if (!searchTerm.trim()) return tags;
    
    const term = searchTerm.toLowerCase();
    return tags.filter(tag => 
      tag.name.toLowerCase().includes(term) ||
      tag.description?.toLowerCase().includes(term)
    );
  }

  /**
   * Generate a default color for a new tag
   */
  generateDefaultColor(): string {
    const colors = [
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
    ];
    
    return colors[Math.floor(Math.random() * colors.length)];
  }

  /**
   * Validate tag data before submission
   * @param tagData Tag data to validate
   */
  validateTagData(tagData: CreateTagRequest | UpdateTagRequest): string[] {
    const errors: string[] = [];
    
    if (!tagData.name?.trim()) {
      errors.push('Tag name is required');
    } else if (tagData.name.length > 50) {
      errors.push('Tag name must be 50 characters or less');
    }
    
    if (tagData.description && tagData.description.length > 200) {
      errors.push('Tag description must be 200 characters or less');
    }
    
    if (tagData.color && !/^#[0-9A-Fa-f]{6}$/.test(tagData.color)) {
      errors.push('Tag color must be a valid hex color (e.g., #FF0000)');
    }
    
    return errors;
  }
}

export default new TagService();