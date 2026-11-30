import { Loader2Icon } from "lucide-react";
import { useTranslation } from "react-i18next";
import { cn } from "@/lib/utils";

interface LoadingStateProps {
  message?: string;
  className?: string;
  size?: "sm" | "md" | "lg";
}

const sizeVariants = {
  sm: "h-4 w-4",
  md: "h-6 w-6", 
  lg: "h-8 w-8"
};

export const LoadingState = ({ 
  message, 
  className,
  size = "md" 
}: LoadingStateProps) => {
  const { t } = useTranslation();
  return (
    <div role="status" className={cn("flex flex-col items-center justify-center p-8", className)}>
      <Loader2Icon className={cn("animate-spin text-muted-foreground", sizeVariants[size])} aria-hidden />
      <p className="text-muted-foreground mt-2 text-sm">{message ?? t("loading")}</p>
    </div>
  );
};