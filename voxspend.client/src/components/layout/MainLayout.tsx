import { ChevronLeft, ChevronRight, CircleUser, LogOut, Mic } from "lucide-react";
import { ReactNode, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { Keyboard } from "lucide-react";
import { useKeyboardShortcuts } from "@/hooks/useKeyboardShortcuts";
import { ShortcutsDialog } from "./ShortcutsDialog";
import { useTranslation } from "react-i18next";
import { useAuthStore } from "@/stores/useAuthStore";
import { ThemeToggle } from "../ui/theme-toggle";
import { LanguageSwitcher } from "../ui/language-switcher";
import { Logo } from "@/components/brand/Logo";
import { Button } from "@/components/ui/button";
import { useQuickAddStore } from "@/stores/quickAddStore";
import QuickAddTransaction from "@/components/transactions/QuickAddTransaction";
import { useQuickAddShortcut } from "@/hooks/useQuickAddShortcut";
import { cn } from "@/lib/utils";
import { MobileNav } from "./MobileNav";
import { isNavActive, useNavGroups, type NavItem } from "./navigation";

interface MainLayoutProps {
  children: ReactNode;
}

interface SidebarLinkProps {
  item: NavItem;
  active: boolean;
  collapsed: boolean;
}

const SidebarLink = ({ item, active, collapsed }: Readonly<SidebarLinkProps>) => (
  <Link
    to={item.href}
    aria-current={active ? "page" : undefined}
    title={collapsed ? item.label : undefined}
    className={cn(
      "group flex items-center rounded-md px-2 py-2 text-sm font-medium",
      collapsed && "justify-center",
      active ? "bg-primary/10 text-primary" : "text-muted-foreground hover:bg-muted hover:text-foreground"
    )}
  >
    <item.icon className={cn("h-5 w-5 flex-shrink-0", !collapsed && "mr-3")} aria-hidden />
    {collapsed ? <span className="sr-only">{item.label}</span> : item.label}
  </Link>
);

const MainLayout = ({ children }: MainLayoutProps) => {
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const location = useLocation();
  const { t } = useTranslation();
  const openQuickAdd = useQuickAddStore((state) => state.open);
  const groups = useNavGroups();
  useQuickAddShortcut();
  const navigate = useNavigate();
  const [shortcutsOpen, setShortcutsOpen] = useState(false);
  useKeyboardShortcuts({ navigate, showHelp: () => setShortcutsOpen(true) });

  const profileItem: NavItem = { label: t("profile"), href: "/profile", icon: CircleUser };

  return (
    <div className="min-h-screen bg-background">
      {/* Desktop sidebar */}
      <div
        className={cn(
          "hidden transition-all duration-300 lg:fixed lg:inset-y-0 lg:flex lg:flex-col",
          sidebarCollapsed ? "lg:w-16" : "lg:w-64"
        )}
      >
        <div className="flex min-h-0 flex-1 flex-col border-r border-border bg-card">
          <div className="flex h-16 items-center justify-between border-b border-border px-4">
            {!sidebarCollapsed && <Logo markClassName="h-8 w-8" />}
            <Button
              variant="ghost"
              size="icon"
              onClick={() => setSidebarCollapsed(!sidebarCollapsed)}
              aria-label={sidebarCollapsed ? t("expand_sidebar") : t("collapse_sidebar")}
              title={sidebarCollapsed ? t("expand_sidebar") : t("collapse_sidebar")}
              aria-expanded={!sidebarCollapsed}
            >
              {sidebarCollapsed ? <ChevronRight className="h-5 w-5" /> : <ChevronLeft className="h-5 w-5" />}
            </Button>
          </div>

          {/* Main navigation, in three short groups so it scans quickly */}
          <nav aria-label={t("nav.label")} className="flex-1 space-y-5 overflow-y-auto px-2 py-4">
            {groups.map((group) => (
              <div key={group.id}>
                {sidebarCollapsed ? (
                  <div className="mx-2 mb-2 border-t border-border first:hidden" aria-hidden />
                ) : (
                  <p
                    id={`nav-${group.id}`}
                    className="mb-1 px-2 text-[11px] font-semibold uppercase tracking-wider text-muted-foreground/80"
                  >
                    {group.label}
                  </p>
                )}
                {/* Each group is a list named by its heading */}
                <ul className="space-y-0.5" aria-labelledby={sidebarCollapsed ? undefined : `nav-${group.id}`}>
                  {group.items.map((item) => (
                    <li key={item.href}>
                      <SidebarLink
                        item={item}
                        active={isNavActive(location.pathname, item.href)}
                        collapsed={sidebarCollapsed}
                      />
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </nav>

          {/* Bottom navigation */}
          <div className="mt-auto space-y-1 border-t border-border px-2 py-4">
            <SidebarLink
              item={profileItem}
              active={isNavActive(location.pathname, profileItem.href)}
              collapsed={sidebarCollapsed}
            />
            <button
              type="button"
              onClick={() => useAuthStore.getState().logout()}
              title={sidebarCollapsed ? t("logout") : undefined}
              className={cn(
                "flex w-full items-center rounded-md px-2 py-2 text-sm font-medium text-muted-foreground hover:bg-muted hover:text-foreground",
                sidebarCollapsed && "justify-center"
              )}
            >
              <LogOut className={cn("h-5 w-5 flex-shrink-0", !sidebarCollapsed && "mr-3")} aria-hidden />
              {sidebarCollapsed ? <span className="sr-only">{t("logout")}</span> : t("logout")}
            </button>
          </div>
        </div>
      </div>

      {/* Main content */}
      <div className={cn("flex flex-1 flex-col transition-all duration-300", sidebarCollapsed ? "lg:pl-16" : "lg:pl-64")}>
        {/* Mobile header: navigation lives in the bottom bar (MobileNav) */}
        <div className="safe-area-top sticky top-0 z-10 border-b border-border bg-card lg:hidden">
          <div className="flex h-14 items-center px-4">
            <Logo markClassName="h-7 w-7" />
          </div>
        </div>

        {/* Desktop header */}
        <div className="hidden h-16 items-center justify-end border-b border-border bg-card px-4 lg:flex">
          <div className="flex items-center gap-1">
            <Button onClick={openQuickAdd} className="mr-2 gap-2" title={t("ux.recordShortcut")} data-testid="header-record">
              <Mic className="h-4 w-4" aria-hidden />
              {t("nav.record")}
              <kbd className="ml-1 rounded border border-primary-foreground/30 px-1 text-[10px] font-normal opacity-80">N</kbd>
            </Button>
            <Button
              variant="ghost"
              size="icon"
              onClick={() => setShortcutsOpen(true)}
              aria-label={t("ux.shortcutsTitle")}
              title={`${t("ux.shortcutsTitle")} (?)`}
            >
              <Keyboard className="h-5 w-5" aria-hidden />
            </Button>
            <ThemeToggle />
            <LanguageSwitcher />
          </div>
        </div>

        {/* Bottom padding keeps the last row clear of the phone's bottom bar */}
        <main className="flex-1 px-4 pb-[calc(6rem+env(safe-area-inset-bottom))] pt-4 sm:px-6 sm:pt-6 md:px-8 md:pt-8 lg:pb-8">
          {/* Every page shares these gutters and this width; pages add no outer padding of their own. */}
          <div className="mx-auto w-full max-w-6xl">{children}</div>
        </main>
      </div>

      <MobileNav />
      <ShortcutsDialog open={shortcutsOpen} onOpenChange={setShortcutsOpen} />
      <QuickAddTransaction />
    </div>
  );
};

export default MainLayout;
