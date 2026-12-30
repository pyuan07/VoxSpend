import React, { ReactNode } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Logo } from "@/components/brand/Logo";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { LanguageSwitcher } from "@/components/ui/language-switcher";
import { AlertCircle, CheckCircle2 } from "lucide-react";
import AuthHero from "./AuthHero";

interface AuthLayoutProps {
  title: ReactNode;
  description?: ReactNode;
  children: ReactNode;
  /** Small print under the form, e.g. "Don't have an account? Sign up". */
  footer?: ReactNode;
}

/**
 * Shared frame for sign-in, sign-up and password pages: logo and app settings (language, theme)
 * in a slim top bar, the form centred below, and the brand panel beside it on wide screens.
 */
export const AuthLayout: React.FC<AuthLayoutProps> = ({ title, description, children, footer }) => (
  <div className="min-h-dvh bg-card lg:grid lg:grid-cols-2">
    <div className="flex min-h-dvh flex-col">
      <header className="safe-area-top flex items-center justify-between gap-4 px-4 py-3 sm:px-8 sm:py-5">
        <Link to="/login" className="flex rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">
          <Logo markClassName="h-8 w-8" />
        </Link>
        <div className="flex items-center gap-1">
          <LanguageSwitcher />
          <ThemeToggle />
        </div>
      </header>

      <main className="flex flex-1 items-center justify-center px-4 pb-10 pt-4 sm:px-8">
        <div className="w-full max-w-sm">
          <div className="mb-8">
            <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">{title}</h1>
            {description && <p className="mt-2 text-sm text-muted-foreground sm:text-base">{description}</p>}
          </div>
          {children}
          {footer && <div className="mt-8 text-center text-sm text-muted-foreground">{footer}</div>}
        </div>
      </main>

      <LegalLinks />
    </div>

    <AuthHero />
  </div>
);

const LegalLinks = () => {
  const { t } = useTranslation();
  const link = "px-2 py-2 underline-offset-4 hover:text-foreground hover:underline";
  return (
    <nav className="safe-area-bottom flex justify-center gap-2 px-4 pb-4 text-xs text-muted-foreground">
      <Link to="/terms" className={link}>{t("termsOfService")}</Link>
      <Link to="/privacy" className={link}>{t("privacyPolicy")}</Link>
    </nav>
  );
};

/** Success or error message above an auth form; announced by screen readers. */
export const AuthAlert: React.FC<{ variant: "success" | "error"; children: ReactNode }> = ({ variant, children }) => {
  const Icon = variant === "success" ? CheckCircle2 : AlertCircle;
  return (
    <div
      role={variant === "success" ? "status" : "alert"}
      className={
        variant === "success"
          ? "mb-5 flex gap-2.5 rounded-lg border border-success/30 bg-success/10 p-3 text-sm font-medium text-success"
          : "mb-5 flex gap-2.5 rounded-lg border border-destructive/30 bg-destructive/10 p-3 text-sm font-medium text-destructive"
      }
    >
      <Icon className="mt-0.5 h-4 w-4 shrink-0" aria-hidden />
      <div>{children}</div>
    </div>
  );
};
