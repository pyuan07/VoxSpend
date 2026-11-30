import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CircleUser, CreditCard, LayoutDashboard, LogOut, Menu, Mic, Moon, PieChart } from "lucide-react";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { useTheme } from "@/contexts/ThemeContext";
import { useAuthStore } from "@/stores/useAuthStore";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { cn } from "@/lib/utils";
import { APP_LANGUAGES, setAppLanguage } from "@/lib/appLanguage";
import { isNavActive, useNavGroups, type NavItem } from "./navigation";



const MoreLink = ({ item, active }: Readonly<{ item: NavItem; active: boolean }>) => (
  <Link
    to={item.href}
    aria-current={active ? "page" : undefined}
    className={cn(
      "flex flex-col items-center gap-1.5 rounded-xl p-2 text-center text-xs font-medium",
      active ? "bg-primary/10 text-primary" : "text-foreground hover:bg-muted"
    )}
  >
    <span
      className={cn(
        "flex h-11 w-11 items-center justify-center rounded-full",
        active ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground"
      )}
    >
      <item.icon className="h-5 w-5" aria-hidden />
    </span>
    <span className="line-clamp-2">{item.label}</span>
  </Link>
);

/**
 * Phone navigation (below `lg`): a bottom tab bar with the four most-used places, a raised
 * "Record" button in the middle that opens the add-transaction sheet, and a "More" sheet with
 * everything else, including theme, language and logout.
 */
export const MobileNav = () => {
  const { t, i18n } = useTranslation();
  const location = useLocation();
  const openQuickAdd = useQuickAddStore((s) => s.open);
  const navGroups = useNavGroups();
  const { theme, toggleTheme } = useTheme();
  const [moreOpen, setMoreOpen] = useState(false);

  // Close the sheet once a link in it has navigated.
  useEffect(() => setMoreOpen(false), [location.pathname]);

  const isActive = (href: string) => isNavActive(location.pathname, href);

  const left: NavItem[] = [
    { label: t("nav.home"), href: "/dashboard", icon: LayoutDashboard },
    { label: t("transactions"), href: "/transactions", icon: CreditCard },
  ];
  const right: NavItem[] = [{ label: t("reports.title"), href: "/reports", icon: PieChart }];
  // "More" holds everything not in the bar, in the same groups as the desktop sidebar.
  const inBar = new Set([...left, ...right].map((item) => item.href));
  const moreGroups = navGroups
    .map((group) => ({ ...group, items: group.items.filter((item) => !inBar.has(item.href)) }))
    .filter((group) => group.items.length > 0);
  const profileItem: NavItem = { label: t("profile"), href: "/profile", icon: CircleUser };
  const moreActive = [...moreGroups.flatMap((group) => group.items), profileItem].some((item) => isActive(item.href));

  const changeLanguage = (code: string) => setAppLanguage(i18n, code);

  const tab = (item: NavItem) => {
    const active = isActive(item.href);
    return (
      <Link
        key={item.href}
        to={item.href}
        aria-current={active ? "page" : undefined}
        className={cn(
          "flex min-w-0 flex-1 flex-col items-center justify-center gap-1 text-[11px] font-medium",
          active ? "text-primary" : "text-muted-foreground"
        )}
      >
        <item.icon className="h-6 w-6" aria-hidden />
        <span className="max-w-full truncate">{item.label}</span>
      </Link>
    );
  };

  return (
    <>
      <nav
        aria-label={t("nav.label")}
        className="fixed inset-x-0 bottom-0 z-40 border-t border-border bg-card/95 pb-[env(safe-area-inset-bottom)] backdrop-blur supports-[backdrop-filter]:bg-card/80 lg:hidden"
      >
        <div className="mx-auto flex h-16 max-w-lg items-stretch px-2">
          {left.map(tab)}

          <div className="flex flex-1 items-start justify-center">
            <button
              type="button"
              onClick={openQuickAdd}
              aria-label={t("nav.recordHint")}
              data-testid="nav-record"
              className="-mt-5 flex h-14 w-14 items-center justify-center rounded-full bg-primary text-primary-foreground shadow-lg ring-4 ring-background transition-transform active:scale-95 focus-visible:outline-none focus-visible:ring-primary/40"
            >
              <Mic className="h-6 w-6" aria-hidden />
            </button>
          </div>

          {right.map(tab)}

          <button
            type="button"
            data-testid="open-mobile-menu"
            onClick={() => setMoreOpen(true)}
            aria-haspopup="dialog"
            aria-expanded={moreOpen}
            className={cn(
              "flex min-w-0 flex-1 flex-col items-center justify-center gap-1 text-[11px] font-medium",
              moreActive ? "text-primary" : "text-muted-foreground"
            )}
          >
            <Menu className="h-6 w-6" aria-hidden />
            <span className="max-w-full truncate">{t("nav.more")}</span>
          </button>
        </div>
      </nav>

      <Dialog open={moreOpen} onOpenChange={setMoreOpen}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{t("nav.moreTitle")}</DialogTitle>
            <DialogDescription className="sr-only">{t("nav.moreDescription")}</DialogDescription>
          </DialogHeader>

          <div className="space-y-4">
            {moreGroups.map((group) => (
              <section key={group.id} aria-labelledby={`more-${group.id}`}>
                <h3
                  id={`more-${group.id}`}
                  className="mb-1.5 px-1 text-[11px] font-semibold uppercase tracking-wider text-muted-foreground"
                >
                  {group.label}
                </h3>
                <div className="grid grid-cols-4 gap-2">
                  {(group.id === "organise" ? [...group.items, profileItem] : group.items).map((item) => (
                    <MoreLink key={item.href} item={item} active={isActive(item.href)} />
                  ))}
                </div>
              </section>
            ))}
          </div>

          <div className="divide-y divide-border rounded-xl border border-border">
            <label className="flex min-h-12 cursor-pointer items-center justify-between gap-3 px-4 py-2 text-sm">
              <span className="flex items-center gap-3">
                <Moon className="h-5 w-5 text-muted-foreground" aria-hidden />
                {t("nav.appearance")}
              </span>
              <input
                type="checkbox"
                role="switch"
                checked={theme === "dark"}
                onChange={toggleTheme}
                className="peer sr-only"
              />
              <span
                aria-hidden
                className="relative h-6 w-11 rounded-full bg-muted transition-colors peer-checked:bg-primary peer-focus-visible:ring-2 peer-focus-visible:ring-ring after:absolute after:left-0.5 after:top-0.5 after:h-5 after:w-5 after:rounded-full after:bg-background after:shadow after:transition-transform peer-checked:after:translate-x-5"
              />
            </label>

            <div className="space-y-2 px-4 py-3 text-sm">
              <span className="text-muted-foreground">{t("nav.language")}</span>
              <div className="grid grid-cols-3 gap-1 rounded-lg bg-muted p-1" role="radiogroup" aria-label={t("nav.language")}>
                {APP_LANGUAGES.map((lang) => {
                  const selected = i18n.language === lang.code;
                  return (
                    <button
                      key={lang.code}
                      type="button"
                      role="radio"
                      aria-checked={selected}
                      onClick={() => changeLanguage(lang.code)}
                      className={cn(
                        "min-h-9 rounded-md px-2 text-xs font-medium",
                        selected ? "bg-background text-foreground shadow-sm" : "text-muted-foreground"
                      )}
                    >
                      {lang.nativeName}
                    </button>
                  );
                })}
              </div>
            </div>

            <button
              type="button"
              onClick={() => useAuthStore.getState().logout()}
              className="flex min-h-12 w-full items-center gap-3 px-4 py-2 text-left text-sm text-destructive"
            >
              <LogOut className="h-5 w-5" aria-hidden />
              {t("logout")}
            </button>
          </div>
        </DialogContent>
      </Dialog>
    </>
  );
};
