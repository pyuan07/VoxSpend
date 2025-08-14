import { Loader2Icon } from "lucide-react";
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
  message = "Loading...", 
  className,
  size = "md" 
}: LoadingStateProps) => {
  return (
    <div className={cn("flex flex-col items-center justify-center p-8", className)}>
      <Loader2Icon className={cn("animate-spin", sizeVariants[size])} />
      {message && (
        <p className="text-muted-foreground mt-2 text-sm">{message}</p>
      )}
    </div>
  );
};