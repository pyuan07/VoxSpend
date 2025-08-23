/**
 * Direct mapping from Lucide icon names to React components
 * Maps database icon names (e.g., "utensils") to actual Lucide components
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
  Landmark,
} from 'lucide-react';

/**
 * Map Lucide icon names (as stored in database) to React components
 */
const iconMap: Record<string, React.ComponentType<any>> = {
  'utensils': Utensils,
  'car-front': CarFront,
  'house': House,
  'clapperboard': Clapperboard,
  'gamepad-2': Gamepad2,
  'shopping-cart': ShoppingCart,
  'utility-pole': UtilityPole,
  'heart-handshake': HeartHandshake,
  'baggage-claim': BaggageClaim,
  'graduation-cap': GraduationCap,
  'gift': Gift,
  'smile': Smile,
  'circle-dollar-sign': CircleDollarSign,
  'briefcase-business': BriefcaseBusiness,
  'briefcase': Briefcase,
  'trending-up': TrendingUp,
  'ticket-check': TicketCheck,
  'arrow-down-to-line': ArrowDownToLine,
  'piggy-bank': PiggyBank,
  'house-plus': HousePlus,
  'arrow-up-from-line': ArrowUpFromLine,
  'shield': Shield,
  'smartphone': Smartphone,
  'receipt': Receipt,
  'credit-card': CreditCard,
  'landmark': Landmark,
};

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
  const IconComponent = iconMap[iconName?.toLowerCase()];
  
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

/**
 * Get the React component for an icon name
 * @param iconName - Icon name from database
 * @returns React component or null if not found
 */
export const getIconComponent = (iconName: string): React.ComponentType<any> | null => {
  return iconMap[iconName?.toLowerCase()] || null;
};