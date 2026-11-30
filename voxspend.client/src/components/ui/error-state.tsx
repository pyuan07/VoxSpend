import { useTranslation } from "react-i18next";
import { AlertCircle, RefreshCw } from "lucide-react";
import { Button } from "./button";
import { cn } from "@/lib/utils";

interface ErrorStateProps {
  title?: string;
  message: string;
  onRetry?: () => void;
  className?: string;
}

export const ErrorState = ({
  title,
  message,
  onRetry,
  className
}: ErrorStateProps) => {
  const { t } = useTranslation();
  return (
    <div role="alert" className={cn("flex flex-col items-center justify-center p-8 text-center", className)}>
      <AlertCircle className="h-12 w-12 text-destructive mb-4" aria-hidden />
      <h3 className="text-lg font-semibold mb-2">{title ?? t("ui.common.somethingWentWrong")}</h3>
      <p className="text-muted-foreground mb-4 max-w-md">{message}</p>
      {onRetry && (
        <Button onClick={onRetry} variant="outline" className="gap-2">
          <RefreshCw className="h-4 w-4" />
          {t("ui.common.tryAgain")}
        </Button>
      )}
    </div>
  );
};