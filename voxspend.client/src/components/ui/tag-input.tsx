import { useTranslation } from "react-i18next";
import React, { useState, useRef, useEffect, useCallback, useMemo } from 'react';
import { X, Tag as TagIcon, Plus } from 'lucide-react';
import { cn, readableTextColor } from '../../lib/utils';
import { Tag, TagSuggestion } from '../../types';
import { useTagStore } from '../../stores/tagStore';

interface TagInputProps {
  /** Id of the text input, for a <Label htmlFor>. */
  id?: string;
  value?: Tag[];
  onChange: (tags: Tag[]) => void;
  placeholder?: string;
  maxTags?: number;
  className?: string;
  disabled?: boolean;
  allowCreate?: boolean;
}

export const TagInput: React.FC<TagInputProps> = ({
  id,
  value = [],
  onChange,
  placeholder,
  maxTags = 10,
  className,
  disabled = false,
  allowCreate = true,
}) => {
  const { t } = useTranslation();
  const resolvedPlaceholder = placeholder ?? t('addTagsPlaceholder');
  const [inputValue, setInputValue] = useState('');
  const [isOpen, setIsOpen] = useState(false);
  const [suggestions, setSuggestions] = useState<TagSuggestion[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const containerRef = useRef<HTMLDivElement>(null);

  const { getTagSuggestions, createTag, findTagById, tags } = useTagStore();
  
  // Memoize selected tag IDs to prevent unnecessary re-renders
  const selectedTagIds = useMemo(() => 
    new Set(value.map(tag => tag.id)), 
    [value]
  );
  
  // Memoize filtered available tags
  const availableTags = useMemo(() => 
    tags.filter(tag => !selectedTagIds.has(tag.id)), 
    [tags, selectedTagIds]
  );
  

  // Handle click outside to close dropdown
  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false);
      }
    };

    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  // Optimized autocomplete: Filter existing tags first, then fetch if needed
  useEffect(() => {
    if (!isOpen) {
      setSuggestions([]);
      setIsLoading(false);
      return;
    }

    // If no input, show all available tags
    if (!inputValue.trim()) {
      const allAvailable = availableTags
        .map(tag => ({
          id: tag.id,
          name: tag.name,
          color: tag.color,
          usageCount: 0
        }))
        .slice(0, 8);
      
      setSuggestions(allAvailable);
      setIsLoading(false);
      return;
    }

    const searchTerm = inputValue.toLowerCase().trim();

    // Step 1: Filter existing tags from store (instant, no API call)
    const localMatches = availableTags
      .filter(tag => tag.name.toLowerCase().includes(searchTerm))
      .map(tag => ({
        id: tag.id,
        name: tag.name,
        color: tag.color,
        usageCount: 0
      }))
      .slice(0, 8);

    setSuggestions(localMatches);

    // Step 2: If we have fewer than 3 results, fetch more from server (debounced)
    if (localMatches.length < 3) {
      setIsLoading(true);
      const debounceTimer = setTimeout(async () => {
        try {
          const serverResults = await getTagSuggestions(searchTerm, 8);
          
          // Combine local + server results, remove duplicates
          const combinedResults = [...localMatches];
          serverResults.forEach(serverTag => {
            const isDuplicate = combinedResults.some(existing => existing.id === serverTag.id);
            if (!isDuplicate) {
              combinedResults.push(serverTag);
            }
          });

          setSuggestions(combinedResults.slice(0, 8));
        } catch (error) {
          console.error('Failed to fetch additional tag suggestions:', error);
          // Keep local results even if server fails
        } finally {
          setIsLoading(false);
        }
      }, 300); // Increased debounce time to reduce API calls

      return () => clearTimeout(debounceTimer);
    } else {
      setIsLoading(false);
    }
  }, [inputValue, isOpen, availableTags, getTagSuggestions]);

  const handleInputChange = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    const newValue = e.target.value;
    setInputValue(newValue);
    if (!isOpen) {
      setIsOpen(true);
    }
  }, [isOpen]);

  const handleInputFocus = useCallback(() => {
    // Always show suggestions on focus (either filtered by input or all tags)
    setIsOpen(true);
  }, []);

  const handleAddTag = useCallback(async () => {
    const trimmedValue = inputValue.trim();
    if (!trimmedValue || value.length >= maxTags) return;

    try {
      // Check if tag already exists in selected tags
      if (value.some(tag => tag.name.toLowerCase() === trimmedValue.toLowerCase())) {
        setInputValue('');
        return;
      }

      // Try to find existing tag in suggestions
      const existingSuggestion = suggestions.find(
        s => s.name.toLowerCase() === trimmedValue.toLowerCase()
      );

      if (existingSuggestion) {
        // Use existing tag
        const existingTag = findTagById(existingSuggestion.id);
        if (existingTag) {
          onChange([...value, existingTag]);
        } else {
          // Create tag object from suggestion
          const tagFromSuggestion: Tag = {
            id: existingSuggestion.id,
            name: existingSuggestion.name,
            color: existingSuggestion.color,
            createdAt: new Date().toISOString(),
            updatedAt: new Date().toISOString(),
          };
          onChange([...value, tagFromSuggestion]);
        }
      } else if (allowCreate) {
        // Create new tag
        try {
          const result = await createTag({ name: trimmedValue });
          
          // Refresh the tag store to include the newly created tag
          // No need to manually refresh suggestions - the useEffect will handle it
          // when the tag store updates
          // Create tag object for immediate use
          const newTag: Tag = {
            id: result.id,
            name: result.name,
            color: '#6B7280', // Default color
            createdAt: new Date().toISOString(),
            updatedAt: new Date().toISOString(),
          };
          onChange([...value, newTag]);
        } catch (error) {
          console.error('Failed to create new tag:', error);
        }
      }

      setInputValue('');
      setIsOpen(false);
    } catch (error) {
      console.error('Error adding tag:', error);
    }
  }, [inputValue, value, maxTags, suggestions, findTagById, allowCreate, createTag, onChange]);

  const handleKeyDown = useCallback(async (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' || e.key === ',') {
      e.preventDefault();
      await handleAddTag();
    } else if (e.key === 'Backspace' && !inputValue && value.length > 0) {
      // Remove last tag when backspace is pressed on empty input
      const newTags = [...value];
      newTags.pop();
      onChange(newTags);
    } else if (e.key === 'Escape') {
      setIsOpen(false);
    }
  }, [inputValue, value, onChange, handleAddTag]);

  const handleSuggestionClick = useCallback((suggestion: TagSuggestion) => {
    const existingTag = findTagById(suggestion.id);
    if (existingTag) {
      onChange([...value, existingTag]);
    } else {
      // Create tag object from suggestion
      const tagFromSuggestion: Tag = {
        id: suggestion.id,
        name: suggestion.name,
        color: suggestion.color,
        createdAt: new Date().toISOString(),
        updatedAt: new Date().toISOString(),
      };
      onChange([...value, tagFromSuggestion]);
    }
    setInputValue('');
    setIsOpen(false);
  }, [findTagById, value, onChange]);

  const handleRemoveTag = useCallback((tagToRemove: Tag) => {
    onChange(value.filter(tag => tag.id !== tagToRemove.id));
  }, [value, onChange]);

  return (
    <div className={cn("relative", className)} ref={containerRef}>
      <div className={cn(
        "flex min-h-[2.5rem] w-full rounded-md border border-input bg-transparent px-3 py-2 text-sm shadow-sm transition-colors",
        "flex-wrap items-center gap-1",
        disabled && "cursor-not-allowed opacity-50",
        "focus-within:outline-none focus-within:ring-1 focus-within:ring-ring"
      )}>
        {/* Selected tags */}
        {value.map((tag) => (
          <span
            key={tag.id}
            className="inline-flex items-center gap-1 rounded-md px-2 py-1 text-xs font-medium"
            style={{ backgroundColor: tag.color, color: readableTextColor(tag.color) }}
          >
            <TagIcon className="h-3 w-3" />
            {tag.name}
            {!disabled && (
              <button
                type="button"
                onClick={() => handleRemoveTag(tag)}
                aria-label={`${t('remove', 'Remove')} ${tag.name}`}
                // Small icon inside the chip; on touch screens it gets a larger invisible hit area
                data-touch-hitarea=""
                className="-my-1 -mr-1 ml-0.5 rounded-sm p-1 opacity-70 hover:opacity-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
              >
                <X className="h-3 w-3" aria-hidden />
              </button>
            )}
          </span>
        ))}

        {/* Input field */}
        {!disabled && value.length < maxTags && (
          <input
            id={id}
            ref={inputRef}
            type="text"
            value={inputValue}
            onChange={handleInputChange}
            onFocus={handleInputFocus}
            onKeyDown={handleKeyDown}
            placeholder={value.length === 0 ? resolvedPlaceholder : ""}
            className="min-h-0 flex-1 min-w-[120px] bg-transparent border-none outline-none focus:outline-none placeholder:text-muted-foreground"
            disabled={disabled}
          />
        )}
      </div>

      {/* Suggestions dropdown */}
      {isOpen && (
        <div className="absolute top-full left-0 right-0 z-50 mt-1 max-h-60 overflow-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md">
          {isLoading ? (
            <div className="px-2 py-1.5 text-sm text-muted-foreground">
              {t("ui.tags.loadingSuggestions")}
            </div>
          ) : suggestions.length > 0 ? (
            suggestions.map((suggestion) => (
              <button
                key={suggestion.id}
                type="button"
                onClick={() => handleSuggestionClick(suggestion)}
                className="flex w-full items-center gap-2 rounded-sm px-2 py-1.5 text-sm hover:bg-accent hover:text-accent-foreground focus:bg-accent focus:text-accent-foreground"
              >
                <div
                  className="h-3 w-3 rounded-full"
                  style={{ backgroundColor: suggestion.color }}
                />
                <span className="flex-1 text-left">{suggestion.name}</span>
                <span className="text-xs text-muted-foreground">
                  {suggestion.usageCount}
                </span>
              </button>
            ))
          ) : inputValue.trim() && allowCreate ? (
            <button
              type="button"
              onClick={handleAddTag}
              className="flex w-full items-center gap-2 rounded-sm px-2 py-1.5 text-sm hover:bg-accent hover:text-accent-foreground focus:bg-accent focus:text-accent-foreground"
            >
              <Plus className="h-3 w-3" />
              <span>{t("ui.tags.create", { name: inputValue.trim() })}</span>
            </button>
          ) : inputValue.trim() ? (
            <div className="px-2 py-1.5 text-sm text-muted-foreground">
              {t("ui.tags.noMatch")}
            </div>
          ) : null}
        </div>
      )}
    </div>
  );
};