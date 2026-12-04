import { ReactNode } from "react";
import type { LucideIcon } from "lucide-react";
import { cn } from "@/lib/utils";

interface EmptyStateProps {
  icon: LucideIcon;
  title: ReactNode;
  description?: ReactNode;
  /** Primary action (usually one Button); a second one can sit beside it. */
  action?: ReactNode;
  className?: string;
}

/**
 * The one empty state used on every page: an icon in a soft circle, a title, one line of help and an
 * optional action, inside a dashed outline. Use it for "nothing yet" and for "no results for this filter".
 */
export const EmptyState = ({ icon: Icon, title, description, action, className }: EmptyStateProps) => (
  <div
    className={cn(
      "flex flex-col items-center rounded-xl border border-dashed border-border bg-card/50 px-6 py-12 text-center",
      className
    )}
  >
    <span className="mb-4 flex h-12 w-12 items-center justify-center rounded-full bg-muted" aria-hidden>
      <Icon className="h-6 w-6 text-muted-foreground" />
    </span>
    <h2 className="text-base font-semibold text-foreground">{title}</h2>
    {description && <p className="mt-1 max-w-sm text-sm text-muted-foreground">{description}</p>}
    {action && <div className="mt-5 flex flex-wrap justify-center gap-2">{action}</div>}
  </div>
);
