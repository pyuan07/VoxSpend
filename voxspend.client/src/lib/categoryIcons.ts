/**
 * Category icons. A category stores the kebab-case Lucide name ("utensils", "car-front"); this is the one
 * place those names turn into components. The seeded system categories use some of these names
 * (VoxSpend.Data/Configurations/CategoryConfiguration.cs), so never rename or remove an entry.
 */
import {
  type LucideIcon,
  ArrowDownToLine,
  ArrowUpFromLine,
  Baby,
  BaggageClaim,
  Banknote,
  Beer,
  Bike,
  BookOpen,
  Briefcase,
  BriefcaseBusiness,
  Building2,
  Bus,
  CarFront,
  CircleDollarSign,
  Clapperboard,
  Coffee,
  Coins,
  CreditCard,
  Droplets,
  Dumbbell,
  Fuel,
  Gamepad2,
  Gift,
  GraduationCap,
  HandCoins,
  HeartHandshake,
  HeartPulse,
  House,
  HousePlus,
  Landmark,
  Music,
  PawPrint,
  PiggyBank,
  Pill,
  Pizza,
  Plane,
  Receipt,
  Scissors,
  Shield,
  Shirt,
  ShoppingBag,
  ShoppingCart,
  Smartphone,
  Smile,
  TicketCheck,
  TrainFront,
  TrendingUp,
  Tv,
  UtilityPole,
  Utensils,
  Wallet,
  Wifi,
  Wrench,
  Zap,
} from "lucide-react";

/** Every icon a category may use, by stored name. */
export const categoryIconMap: Readonly<Record<string, LucideIcon>> = {
  // Food and drink
  utensils: Utensils,
  coffee: Coffee,
  pizza: Pizza,
  beer: Beer,
  // Shopping
  "shopping-cart": ShoppingCart,
  "shopping-bag": ShoppingBag,
  shirt: Shirt,
  gift: Gift,
  // Getting around
  "car-front": CarFront,
  fuel: Fuel,
  bus: Bus,
  "train-front": TrainFront,
  bike: Bike,
  plane: Plane,
  "baggage-claim": BaggageClaim,
  // Home and bills
  house: House,
  "building-2": Building2,
  wrench: Wrench,
  zap: Zap,
  droplets: Droplets,
  wifi: Wifi,
  "utility-pole": UtilityPole,
  smartphone: Smartphone,
  receipt: Receipt,
  // Fun
  clapperboard: Clapperboard,
  tv: Tv,
  music: Music,
  "gamepad-2": Gamepad2,
  "ticket-check": TicketCheck,
  // Health and care
  "heart-pulse": HeartPulse,
  pill: Pill,
  dumbbell: Dumbbell,
  scissors: Scissors,
  smile: Smile,
  "heart-handshake": HeartHandshake,
  shield: Shield,
  // Family and learning
  baby: Baby,
  "paw-print": PawPrint,
  "book-open": BookOpen,
  "graduation-cap": GraduationCap,
  // Money
  wallet: Wallet,
  "credit-card": CreditCard,
  banknote: Banknote,
  coins: Coins,
  "hand-coins": HandCoins,
  "piggy-bank": PiggyBank,
  landmark: Landmark,
  "trending-up": TrendingUp,
  "circle-dollar-sign": CircleDollarSign,
  // Income
  "briefcase-business": BriefcaseBusiness,
  briefcase: Briefcase,
  "house-plus": HousePlus,
  "arrow-down-to-line": ArrowDownToLine,
  "arrow-up-from-line": ArrowUpFromLine,
};

/** The icons offered when a user makes or edits a category, in picker order. */
export const CATEGORY_ICON_CHOICES: readonly string[] = Object.keys(categoryIconMap);

/** The icon a new category starts with, per type. */
export const defaultCategoryIcon = (isIncome: boolean): string => (isIncome ? "hand-coins" : "shopping-bag");

/** Lucide component for a stored icon name, or undefined when the name isn't known. */
export const categoryIconFor = (name?: string | null): LucideIcon | undefined =>
  name ? categoryIconMap[name.toLowerCase()] : undefined;

/** "car-front" → "Car front": readable name for the picker's labels. */
export const iconLabel = (name: string): string => {
  const words = name.replace(/-\d+$/, "").replace(/-/g, " ");
  return words.charAt(0).toUpperCase() + words.slice(1);
};
