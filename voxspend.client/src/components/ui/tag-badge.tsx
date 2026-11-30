import React from 'react';
import { Tag as TagIcon } from 'lucide-react';
import { cn, readableTextColor } from '../../lib/utils';
import { Tag } from '../../types';

interface TagBadgeProps {
  tag: Tag;
  size?: 'sm' | 'md' | 'lg';
  showIcon?: boolean;
  onClick?: (tag: Tag) => void;
  className?: string;
}

export const TagBadge: React.FC<TagBadgeProps> = ({
  tag,
  size = 'sm',
  showIcon = true,
  onClick,
  className,
}) => {
  const sizeClasses = {
    sm: 'text-xs px-1.5 py-0.5 gap-1',
    md: 'text-sm px-2 py-1 gap-1.5',
    lg: 'text-base px-2.5 py-1.5 gap-2'
  };

  const iconSizes = {
    sm: 'h-2.5 w-2.5',
    md: 'h-3 w-3',
    lg: 'h-3.5 w-3.5'
  };

  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full font-medium transition-colors",
        sizeClasses[size],
        onClick && "cursor-pointer hover:opacity-80",
        className
      )}
      style={{ backgroundColor: tag.color, color: readableTextColor(tag.color) }}
      onClick={() => onClick?.(tag)}
      title={tag.description || tag.name}
    >
      {showIcon && <TagIcon className={iconSizes[size]} />}
      <span className="truncate max-w-[150px]">{tag.name}</span>
    </span>
  );
};

interface TagListProps {
  tags: Tag[];
  maxVisible?: number;
  size?: 'sm' | 'md' | 'lg';
  showIcon?: boolean;
  onTagClick?: (tag: Tag) => void;
  className?: string;
}

export const TagList: React.FC<TagListProps> = ({
  tags,
  maxVisible = 3,
  size = 'sm',
  showIcon = true,
  onTagClick,
  className,
}) => {
  if (!tags || tags.length === 0) {
    return null;
  }

  const visibleTags = tags.slice(0, maxVisible);
  const hiddenCount = Math.max(0, tags.length - maxVisible);

  return (
    <div className={cn("flex items-center gap-1 flex-wrap", className)}>
      {visibleTags.map((tag) => (
        <TagBadge
          key={tag.id}
          tag={tag}
          size={size}
          showIcon={showIcon}
          onClick={onTagClick}
        />
      ))}
      {hiddenCount > 0 && (
        <span
          className={cn(
            "inline-flex items-center rounded-full bg-muted text-muted-foreground font-medium",
            size === 'sm' && "text-xs px-1.5 py-0.5",
            size === 'md' && "text-sm px-2 py-1",
            size === 'lg' && "text-base px-2.5 py-1.5"
          )}
          title={`${hiddenCount} more tag${hiddenCount === 1 ? '' : 's'}: ${tags.slice(maxVisible).map(t => t.name).join(', ')}`}
        >
          +{hiddenCount}
        </span>
      )}
    </div>
  );
};