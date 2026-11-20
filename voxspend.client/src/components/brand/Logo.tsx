import React, { useId } from "react";
import { cn } from "@/lib/utils";

interface LogoMarkProps {
  className?: string;
  /** Render without the gradient tile (white pig + amber coin), for use on coloured backgrounds. */
  bare?: boolean;
  title?: string;
}

/**
 * VoxSpend mark: an outline piggy bank with an amber coin dropping into its slot.
 */
export const LogoMark: React.FC<LogoMarkProps> = ({ className, bare = false, title = "VoxSpend" }) => {
  const gradientId = useId();

  return (
    <svg
      viewBox="0 0 64 64"
      xmlns="http://www.w3.org/2000/svg"
      className={cn("h-8 w-8 shrink-0", className)}
      role="img"
      aria-label={title}
    >
      <title>{title}</title>
      {!bare && (
        <>
          <defs>
            <linearGradient id={gradientId} x1="0" y1="0" x2="64" y2="64" gradientUnits="userSpaceOnUse">
              <stop offset="0" stopColor="#4f46e5" />
              <stop offset="1" stopColor="#7c3aed" />
            </linearGradient>
          </defs>
          <rect width="64" height="64" rx="16" fill={`url(#${gradientId})`} />
        </>
      )}
      <g fill="none" stroke="#ffffff" strokeWidth="3.5" strokeLinecap="round" strokeLinejoin="round">
        <path d="M46 31c-2-5-8-8-15-8-9 0-17 6-17 14 0 4 2 7 5 9v5h6v-3h11v3h6v-5c2-1 3-3 4-5h3v-8h-3z" />
        <path d="M25 24l-2-6 7 3" />
        <path d="M14 36c-3 0-4-2-4-4" />
        <path d="M28 29h8" />
      </g>
      <circle cx="41" cy="33" r="1.8" fill="#ffffff" />
      <circle cx="32" cy="14" r="5.5" fill="#fbbf24" />
      <path d="M32 11.5v5" stroke="#b45309" strokeWidth="2" strokeLinecap="round" />
    </svg>
  );
};

interface LogoProps {
  className?: string;
  markClassName?: string;
  textClassName?: string;
  showText?: boolean;
}

/** Mark + "VoxSpend" wordmark. */
export const Logo: React.FC<LogoProps> = ({ className, markClassName, textClassName, showText = true }) => (
  <span className={cn("inline-flex items-center gap-2", className)}>
    <LogoMark className={markClassName} />
    {showText && (
      <span className={cn("text-xl font-bold tracking-tight text-foreground", textClassName)}>
        Vox<span className="text-primary">Spend</span>
      </span>
    )}
  </span>
);

export default Logo;
