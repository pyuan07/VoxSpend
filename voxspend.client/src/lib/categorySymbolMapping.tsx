/**
 * Frontend mapping of category names to Lucide React icons
 * This provides consistent category icons without requiring database changes
 */

import React from 'react';
import {
  Utensils,
  CarFront,
  House,
  Clapperboard,
  Gamepad2,
  ShoppingCart,
  UtilityPole,
  HeartHandshake,
  BaggageClaim,
  GraduationCap,
  Gift,
  Smile,
  CircleDollarSign,
  BriefcaseBusiness,
  Briefcase,
  TrendingUp,
  TicketCheck,
  ArrowDownToLine,
  PiggyBank,
  HousePlus,
  ArrowUpFromLine,
  Shield,
  Smartphone,
  Receipt,
  CreditCard,
  Landmark
} from 'lucide-react';

export interface CategoryIconMapping {
  [key: string]: React.ComponentType<any>;
}

/**
 * Map category names to their corresponding Lucide React icons
 * Based on your specific category structure
 */
export const categoryIconMap: CategoryIconMapping = {
  // Expense Categories (IDs 1-13)
  'food & dining': Utensils,           // utensils
  'transportation': CarFront,          // car-front
  'housing': House,                    // house
  'entertainment': Clapperboard,       // clapperboard
  'gaming': Gamepad2,                  // gamepad-2
  'shopping': ShoppingCart,            // shopping-cart
  'utilities': UtilityPole,            // utility-pole
  'health': HeartHandshake,            // heart-plus (using HeartHandshake as closest)
  'travel': BaggageClaim,              // baggage-claim
  'education': GraduationCap,          // graduation-cap
  'gifts & donations': Gift,           // gift
  'personal care': Smile,              // smile
  'other expenses': CircleDollarSign,  // circle-dollar-sign

  // Income Categories (IDs 14-21)
  'salary': BriefcaseBusiness,         // briefcase-business
  'freelance': Briefcase,              // briefcase
  'investments': TrendingUp,           // chart-candlestick (using TrendingUp as closest)
  'bonus': TicketCheck,                // ticket-check
  'refund': ArrowDownToLine,           // banknote-arrow-down (using ArrowDownToLine)
  'savings interest': PiggyBank,       // piggy-bank
  'rental income': HousePlus,          // house-plus
  'other income': ArrowUpFromLine,     // banknote-arrow-up (using ArrowUpFromLine)

  // New Categories (IDs 22-26)
  'insurance': Shield,                 // shield
  'subscriptions': Smartphone,         // smartphone
  'taxes': Receipt,                    // receipt
  'debt payments': CreditCard,         // credit-card
  'savings': Landmark,                 // landmark (for bank/savings)
  
  // Common aliases and variations
  'food': Utensils,
  'dining': Utensils,
  'restaurant': Utensils,
  'car': CarFront,
  'transport': CarFront,
  'home': House,
  'rent': House,
  'movie': Clapperboard,
  'movies': Clapperboard,
  'games': Gamepad2,
  'shop': ShoppingCart,
  'electricity': UtilityPole,
  'medical': HeartHandshake,
  'flight': BaggageClaim,
  'school': GraduationCap,
  'gift': Gift,
  'beauty': Smile,
  'work': BriefcaseBusiness,
  'investment': TrendingUp,
  'savings': Landmark,
  'rental': HousePlus,
  'income': ArrowUpFromLine,
  'expense': CircleDollarSign,
  'health insurance': Shield,
  'auto insurance': Shield,
  'life insurance': Shield,
  'netflix': Smartphone,
  'spotify': Smartphone,
  'subscription': Smartphone,
  'tax': Receipt,
  'taxes': Receipt,
  'loan': CreditCard,
  'debt': CreditCard,
  'payment': CreditCard,
  'bank': Landmark,
};

/**
 * Get Lucide icon component for a category name (case-insensitive partial matching)
 */
export const getCategoryIcon = (categoryName: string): React.ComponentType<any> | null => {
  if (!categoryName) return null;
  
  const name = categoryName.toLowerCase().trim();
  
  // First try exact match
  if (categoryIconMap[name]) {
    return categoryIconMap[name];
  }
  
  // Then try partial matches
  for (const [key, IconComponent] of Object.entries(categoryIconMap)) {
    if (name.includes(key) || key.includes(name)) {
      return IconComponent;
    }
  }
  
  return null;
};

/**
 * Get icon component with fallback based on transaction type
 */
export const getCategoryIconWithFallback = (
  categoryName: string, 
  transactionType: number
): React.ComponentType<any> => {
  const IconComponent = getCategoryIcon(categoryName);
  
  if (IconComponent) return IconComponent;
  
  // Fallback based on transaction type
  return transactionType === 0 ? CircleDollarSign : ArrowUpFromLine; // 0 = expense, 1 = income
};

/**
 * Render category icon component with consistent styling
 */
export const renderCategoryIcon = (
  categoryName: string,
  transactionType: number,
  className: string = "w-6 h-6"
): React.ReactElement => {
  const IconComponent = getCategoryIconWithFallback(categoryName, transactionType);
  
  return React.createElement(IconComponent, { 
    className,
    'aria-label': `${categoryName} category icon`
  });
};