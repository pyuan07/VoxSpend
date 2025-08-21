import { ReactNode, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { useTranslation } from "react-i18next";
import {
  HomeIcon,
  CreditCardIcon,
  CalendarDaysIcon,
  UserCircleIcon,
  Bars3Icon,
  XMarkIcon,
  ArrowRightOnRectangleIcon,
  TagIcon,
  WalletIcon,
  ClockIcon,
  ChevronLeftIcon,
  ChevronRightIcon,
  Cog6ToothIcon,
} from "@heroicons/react/24/outline";
import { useAuthStore } from "@/stores/authStore";
import { ThemeToggle } from "../ui/theme-toggle";
import { LanguageSwitcher } from "../ui/language-switcher";

interface MainLayoutProps {
  children: ReactNode;
}

const MainLayout = ({ children }: MainLayoutProps) => {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const location = useLocation();
  const { t } = useTranslation();

  const navigation = [
    { name: t('dashboard'), href: "/dashboard", icon: HomeIcon },
    { name: t('transactions'), href: "/transactions", icon: CreditCardIcon },
    { name: t('recurring_transactions'), href: "/recurring-transactions", icon: ClockIcon },
    { name: t('accounts'), href: "/accounts", icon: WalletIcon },
    { name: t('tags'), href: "/tags", icon: TagIcon },
    { name: t('calendar'), href: "/calendar", icon: CalendarDaysIcon },
  ];

  const isActive = (path: string) => {
    return location.pathname === path;
  };

  const handleLogout = () => {
    useAuthStore.getState().logout();
  };

  return (
    <div className="min-h-screen bg-background">
      {/* Mobile sidebar */}
      <div
        className={`fixed inset-0 z-40 lg:hidden ${
          sidebarOpen ? "block" : "hidden"
        }`}
      >
        <div
          className="fixed inset-0 bg-gray-600 bg-opacity-75"
          onClick={() => setSidebarOpen(false)}
        ></div>
        <div className="fixed inset-y-0 left-0 flex flex-col w-64 bg-card border-r border-border">
          <div className="flex items-center justify-between h-16 px-4 border-b border-border">
            <div className="flex items-center">
              <span className="text-xl font-semibold text-primary">
                VoxSpend
              </span>
            </div>
            <button
              type="button"
              className="inline-flex items-center justify-center p-2 rounded-md text-muted-foreground hover:text-foreground hover:bg-muted"
              onClick={() => setSidebarOpen(false)}
            >
              <XMarkIcon className="w-6 h-6" />
            </button>
          </div>

          {/* Main Navigation */}
          <nav className="flex-1 px-2 py-4 space-y-1 overflow-y-auto">
            {navigation.map((item) => (
              <Link
                key={item.name}
                to={item.href}
                className={`group flex items-center px-2 py-2 text-sm font-medium rounded-md ${
                  isActive(item.href)
                    ? "bg-primary/10 text-primary"
                    : "text-muted-foreground hover:bg-muted hover:text-foreground"
                }`}
              >
                <item.icon
                  className={`mr-3 flex-shrink-0 h-6 w-6 ${
                    isActive(item.href)
                      ? "text-primary"
                      : "text-muted-foreground group-hover:text-muted-foreground"
                  }`}
                />
                {item.name}
              </Link>
            ))}
          </nav>

          {/* Bottom Navigation */}
          <div className="px-2 py-4 mt-auto border-t border-border">
            <Link
              to="/profile"
              className={`group flex items-center px-2 py-2 text-sm font-medium rounded-md ${
                isActive("/profile")
                  ? "bg-primary/10 text-primary"
                  : "text-muted-foreground hover:bg-muted hover:text-foreground"
              } mb-2`}
            >
              <UserCircleIcon
                className={`mr-3 flex-shrink-0 h-6 w-6 ${
                  isActive("/profile")
                    ? "text-primary"
                    : "text-muted-foreground group-hover:text-muted-foreground"
                }`}
              />
              {t('profile')}
            </Link>

            <button
              onClick={handleLogout}
              className="w-full group flex items-center px-2 py-2 text-sm font-medium rounded-md text-muted-foreground hover:bg-muted hover:text-foreground"
            >
              <ArrowRightOnRectangleIcon className="mr-3 flex-shrink-0 h-6 w-6 text-muted-foreground group-hover:text-muted-foreground" />
              {t('logout')}
            </button>
          </div>
        </div>
      </div>

      {/* Desktop sidebar */}
      <div className={`hidden lg:fixed lg:inset-y-0 lg:flex lg:flex-col transition-all duration-300 ${
        sidebarCollapsed ? 'lg:w-16' : 'lg:w-64'
      }`}>
        <div className="flex flex-col flex-1 min-h-0 bg-card border-r border-border">
          <div className="flex items-center justify-between h-16 px-4 border-b border-border">
            {!sidebarCollapsed && (
              <span className="text-xl font-semibold text-primary">
                VoxSpend
              </span>
            )}
            <button
              type="button"
              className="inline-flex items-center justify-center p-2 rounded-md text-muted-foreground hover:text-foreground hover:bg-muted"
              onClick={() => setSidebarCollapsed(!sidebarCollapsed)}
              title={sidebarCollapsed ? t('expand_sidebar') : t('collapse_sidebar')}
            >
              {sidebarCollapsed ? (
                <ChevronRightIcon className="w-5 h-5" />
              ) : (
                <ChevronLeftIcon className="w-5 h-5" />
              )}
            </button>
          </div>

          {/* Main Navigation */}
          <nav className="flex-1 px-2 py-4 space-y-1 overflow-y-auto">
            {navigation.map((item) => (
              <Link
                key={item.name}
                to={item.href}
                className={`group flex items-center ${
                  sidebarCollapsed ? 'justify-center px-2' : 'px-2'
                } py-2 text-sm font-medium rounded-md ${
                  isActive(item.href)
                    ? "bg-primary/10 text-primary"
                    : "text-muted-foreground hover:bg-muted hover:text-foreground"
                }`}
                title={sidebarCollapsed ? item.name : undefined}
              >
                <item.icon
                  className={`flex-shrink-0 h-6 w-6 ${
                    isActive(item.href)
                      ? "text-primary"
                      : "text-muted-foreground group-hover:text-muted-foreground"
                  } ${sidebarCollapsed ? '' : 'mr-3'}`}
                />
                {!sidebarCollapsed && item.name}
              </Link>
            ))}
          </nav>

          {/* Bottom Navigation */}
          <div className="px-2 py-4 mt-auto border-t border-border space-y-1">
            <Link
              to="/profile"
              className={`group flex items-center ${
                sidebarCollapsed ? 'justify-center px-2' : 'px-2'
              } py-2 text-sm font-medium rounded-md ${
                isActive("/profile")
                  ? "bg-primary/10 text-primary"
                  : "text-muted-foreground hover:bg-muted hover:text-foreground"
              }`}
              title={sidebarCollapsed ? t('profile') : undefined}
            >
              <UserCircleIcon
                className={`flex-shrink-0 h-6 w-6 ${
                  isActive("/profile")
                    ? "text-primary"
                    : "text-muted-foreground group-hover:text-muted-foreground"
                } ${sidebarCollapsed ? '' : 'mr-3'}`}
              />
              {!sidebarCollapsed && t('profile')}
            </Link>

            <button
              onClick={handleLogout}
              className={`w-full group flex items-center ${
                sidebarCollapsed ? 'justify-center px-2' : 'px-2'
              } py-2 text-sm font-medium rounded-md text-muted-foreground hover:bg-muted hover:text-foreground`}
              title={sidebarCollapsed ? t('logout') : undefined}
            >
              <ArrowRightOnRectangleIcon className={`flex-shrink-0 h-6 w-6 text-muted-foreground group-hover:text-muted-foreground ${sidebarCollapsed ? '' : 'mr-3'}`} />
              {!sidebarCollapsed && t('logout')}
            </button>
          </div>
        </div>
      </div>

      {/* Main content */}
      <div className={`flex flex-col flex-1 transition-all duration-300 ${
        sidebarCollapsed ? 'lg:pl-16' : 'lg:pl-64'
      }`}>
        {/* Mobile header */}
        <div className="sticky top-0 z-10 flex items-center justify-between h-16 px-4 bg-card border-b border-border lg:hidden">
          <span className="text-xl font-semibold text-primary">
            VoxSpend
          </span>
          <div className="flex items-center space-x-2">
            <ThemeToggle />
            <LanguageSwitcher />
            <button
              type="button"
              className="inline-flex items-center justify-center p-2 rounded-md text-muted-foreground hover:text-foreground hover:bg-muted"
              onClick={() => setSidebarOpen(true)}
            >
              <Bars3Icon className="w-6 h-6" />
            </button>
          </div>
        </div>

        {/* Desktop header */}
        <div className="hidden lg:flex items-center justify-end h-16 px-4 bg-card border-b border-border">
          <div className="flex items-center space-x-2">
            <ThemeToggle />
            <LanguageSwitcher />
          </div>
        </div>

        <main className="flex-1 p-4 sm:p-6 md:p-8">{children}</main>
      </div>
    </div>
  );
};

export default MainLayout;