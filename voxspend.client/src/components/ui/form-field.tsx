import { cloneElement, isValidElement, ReactElement, ReactNode } from "react";
import { Label } from "./label";
import { cn } from "@/lib/utils";

interface FormFieldProps {
  /** Id of the control; the label, hint and error are linked to it. */
  id: string;
  label: ReactNode;
  /** A single input/select/textarea element; it receives id, aria-invalid and aria-describedby. */
  children: ReactNode;
  error?: string;
  hint?: ReactNode;
  required?: boolean;
  /** Keep the label for screen readers only (e.g. compact sign-in forms). */
  hideLabel?: boolean;
  className?: string;
}

/** Label + control + hint + error, wired together for assistive technology. */
export const FormField = ({
  id,
  label,
  children,
  error,
  hint,
  required,
  hideLabel,
  className,
}: FormFieldProps) => {
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(" ") || undefined;

  const control = isValidElement(children)
    ? cloneElement(children as ReactElement<Record<string, unknown>>, {
        id,
        "aria-invalid": error ? true : undefined,
        "aria-describedby": describedBy,
        "aria-required": required || undefined,
      })
    : children;

  return (
    <div className={cn("space-y-1.5", className)}>
      <Label htmlFor={id} className={cn("text-foreground", hideLabel && "sr-only")}>
        {label}
        {required && !hideLabel && (
          <span className="ml-1 text-destructive" aria-hidden>
            *
          </span>
        )}
      </Label>
      {control}
      {hint && (
        <div id={hintId} className="text-sm text-muted-foreground">
          {hint}
        </div>
      )}
      {error && (
        <p id={errorId} role="alert" className="text-sm text-destructive">
          {error}
        </p>
      )}
    </div>
  );
};
