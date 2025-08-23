/**
 * Utility functions for category-related operations
 * Standardized to use the centralized Lucide icon mapping
 */

import React from 'react';
import { renderIcon } from './iconRenderer';
import {
  ShoppingBagIcon,
  HomeIcon,
  TruckIcon,
  WifiIcon,
  CurrencyDollarIcon,
  CreditCardIcon,
} from "@heroicons/react/24/outline";

/**
 * Get icon component for a category based on its icon name
 * @param iconName - The icon name from database (e.g., "utensils", "car-front")
 * @param type - Transaction type (0 = expense, 1 = income)
 * @param iconSet - Which icon set to use ('heroicons' or 'lucide')
 * @returns Icon component
 */
export const getCategoryIcon = (
  iconName?: string, 
  type?: number,
  iconSet: 'heroicons' | 'lucide' = 'lucide'
) => {
  // For backward compatibility, still support heroicons
  if (iconSet === 'heroicons') {
    if (!iconName) return CurrencyDollarIcon;
    
    const name = iconName.toLowerCase();
    if (name.includes('food') || name.includes('dining') || name.includes('utensils')) return ShoppingBagIcon;
    if (name.includes('transport') || name.includes('car') || name.includes('vehicle')) return TruckIcon;
    if (name.includes('house') || name.includes('home') || name.includes('rent')) return HomeIcon;
    if (name.includes('utilities') || name.includes('internet')) return WifiIcon;
    if (name.includes('card') || name.includes('payment')) return CreditCardIcon;
    if (name.includes('salary') || name.includes('income') || name.includes('dollar')) return CurrencyDollarIcon;
    return ShoppingBagIcon;
  }
  
  // Use standardized Lucide icon mapping - return the icon component directly
  // This is now a simplified approach since renderIcon handles the mapping
  return null; // Let the caller use renderIcon directly for better control
};

/**
 * Get icon component as React element for category display
 * @param iconName - The icon name from database (e.g., "utensils", "car-front")
 * @param type - Transaction type (0 = expense, 1 = income)
 * @param className - CSS classes to apply to icon
 * @returns React icon element
 */
export const getCategoryIconElement = (
  iconName?: string, 
  type?: number,
  className: string = "h-6 w-6"
): React.ReactElement => {
  // Use the new renderIcon function
  return renderIcon(iconName || '', type || 0, className);
};

/**
 * Get icon with circular background (like CategorySelectModal style)
 * @param iconName - The icon name from database (e.g., "utensils", "car-front")
 * @param type - Transaction type (0 = expense, 1 = income)
 * @param categoryColor - Category color (hex)
 * @param iconClassName - CSS classes for the icon
 * @returns React element with circular background
 */
export const getCategoryIconWithCircle = (
  iconName?: string, 
  type?: number,
  categoryColor?: string,
  iconClassName: string = "h-4 w-4"
): React.ReactElement => {
  const backgroundColor = categoryColor || '#e5e7eb';
  
  return (
    <div 
      className="w-8 h-8 rounded-full flex items-center justify-center text-white"
      style={{ backgroundColor }}
    >
      {renderIcon(iconName || '', type || 0, `${iconClassName} text-white`)}
    </div>
  );
};

/**
 * Get color class for a category based on category color or generate one
 * @param categoryColor - The hex color of the category
 * @param fallbackColors - Array of fallback color classes
 * @returns CSS color class string
 */
export const getCategoryColor = (
  categoryColor?: string,
  fallbackColors: string[] = [
    "bg-blue-100 text-blue-600",
    "bg-green-100 text-green-600", 
    "bg-yellow-100 text-yellow-600",
    "bg-purple-100 text-purple-600",
    "bg-red-100 text-red-600",
    "bg-indigo-100 text-indigo-600",
  ]
): string => {
  if (!categoryColor) return "bg-gray-100 text-gray-600";
  
  // Convert hex to Tailwind-like colors (simplified)
  return fallbackColors[Math.abs(categoryColor?.charCodeAt(0) || 0) % fallbackColors.length];
};

/**
 * Generate a consistent color from category ID
 * @param categoryId - The category ID
 * @param colors - Array of color options
 * @returns Color string
 */
export const getCategoryColorById = (
  categoryId: number,
  colors: string[] = [
    '#3B82F6', // blue
    '#10B981', // green
    '#F59E0B', // yellow
    '#8B5CF6', // purple
    '#EF4444', // red
    '#6366F1', // indigo
    '#EC4899', // pink
    '#14B8A6', // teal
  ]
): string => {
  return colors[categoryId % colors.length];
};