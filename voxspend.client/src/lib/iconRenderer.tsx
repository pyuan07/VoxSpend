/**
 * Renders a category's stored Lucide icon name (e.g. "utensils") as an icon.
 * The names live in ./categoryIcons.
 */

import React from 'react';
import { ArrowUpFromLine, CircleDollarSign } from 'lucide-react';
import { categoryIconFor } from './categoryIcons';

/**
 * Render a Lucide icon from database icon name
 * @param iconName - Icon name from database (e.g., "utensils", "car-front")
 * @param transactionType - Transaction type for fallback (0 = expense, 1 = income)
 * @param className - CSS classes for styling
 */
export const renderIcon = (
  iconName: string,
  transactionType: number = 0,
  className: string = "w-6 h-6"
): React.ReactElement => {
  // Try to get the icon component from the map
  const IconComponent = categoryIconFor(iconName);
  
  if (IconComponent) {
    return React.createElement(IconComponent, { 
      className,
      'aria-label': `${iconName} icon`
    });
  }

  // Log missing icon for debugging (only in development)
  if (process.env.NODE_ENV === 'development' && iconName) {
    console.warn(`Icon not found: "${iconName}". Using fallback icon.`);
  }

  // Fallback based on transaction type
  const FallbackIcon = transactionType === 0 ? CircleDollarSign : ArrowUpFromLine;
  return React.createElement(FallbackIcon, { 
    className,
    'aria-label': `${transactionType === 0 ? 'expense' : 'income'} icon`
  });
};
