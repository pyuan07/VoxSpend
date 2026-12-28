import { ReactNode } from "react";
import { cn } from "@/lib/utils";

interface PageHeaderProps {
  title: ReactNode;
  description?: ReactNode;
  /** Right-aligned actions (buttons, menus). Beside the title; wraps below it when there isn't room. */
  actions?: ReactNode;
  className?: string;
}

/** Page title block shared by every page, so headings look the same everywhere. */
export const PageHeader = ({ title, description, actions, className }: PageHeaderProps) => (
  <header
    className={cn(
      "mb-6 flex flex-wrap items-center justify-between gap-x-4 gap-y-3 sm:flex-nowrap sm:items-end",
      className
    )}
  >
    <div className="min-w-0">
      <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">
        {title}
      </h1>
      {/* One line under the title on tablets and desktops; left out on phones, where space is short */}
      {description && (
        <p className="mt-1 hidden text-sm text-muted-foreground sm:block">{description}</p>
      )}
    </div>
    {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
  </header>
);
