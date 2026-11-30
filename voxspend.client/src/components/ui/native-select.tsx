import * as React from "react";
import { ChevronDown } from "lucide-react";

import { cn } from "@/lib/utils";
import { fieldClassName } from "./input";

/**
 * A styled native `<select>`: same look as `Input`, works with react-hook-form's `register`,
 * and opens the platform picker on phones. Use the Radix `Select` when options need rich content.
 */
const NativeSelect = React.forwardRef<HTMLSelectElement, React.ComponentProps<"select">>(
  ({ className, children, ...props }, ref) => (
    <div className={cn("relative", className)}>
      <select
        ref={ref}
        className={cn(fieldClassName, "appearance-none bg-background bg-none pr-8 text-foreground")}
        {...props}
      >
        {children}
      </select>
      <ChevronDown
        className="pointer-events-none absolute right-2.5 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
        aria-hidden
      />
    </div>
  )
);
NativeSelect.displayName = "NativeSelect";

export { NativeSelect };
