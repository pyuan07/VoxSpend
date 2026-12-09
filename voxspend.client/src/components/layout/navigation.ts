import { useTranslation } from "react-i18next";
import {
  CalendarDays,
  CreditCard,
  LayoutDashboard,
  PieChart,
  PiggyBank,
  Repeat,
  Shapes,
  Sparkles,
  Tag,
  Wallet,
  type LucideIcon,
} from "lucide-react";

export interface NavItem {
  label: string;
  href: string;
  icon: LucideIcon;
}

export interface NavGroup {
  id: "track" | "plan" | "organise";
  label: string;
  items: NavItem[];
}

/** The app's places, in three short groups (sidebar on desktop, "More" sheet on phones). */
export function useNavGroups(): NavGroup[] {
  const { t } = useTranslation();
  return [
    {
      id: "track",
      label: t("ux.navGroups.track"),
      items: [
        { label: t("dashboard"), href: "/dashboard", icon: LayoutDashboard },
        { label: t("transactions"), href: "/transactions", icon: CreditCard },
        { label: t("calendar"), href: "/calendar", icon: CalendarDays },
        { label: t("recurring.title"), href: "/recurring", icon: Repeat },
      ],
    },
    {
      id: "plan",
      label: t("ux.navGroups.plan"),
      items: [
        { label: t("budgets.title"), href: "/budgets", icon: PiggyBank },
        { label: t("reports.title"), href: "/reports", icon: PieChart },
      ],
    },
    {
      id: "organise",
      label: t("ux.navGroups.organise"),
      items: [
        { label: t("accounts"), href: "/accounts", icon: Wallet },
        { label: t("categoriesPage.title"), href: "/categories", icon: Shapes },
        { label: t("tags"), href: "/tags", icon: Tag },
        { label: t("assistant.nav"), href: "/assistant", icon: Sparkles },
      ],
    },
  ];
}

/** Active for the page itself and anything nested under it (e.g. /recurring?tab=pending). */
export const isNavActive = (pathname: string, href: string): boolean =>
  pathname === href || pathname.startsWith(`${href}/`);
