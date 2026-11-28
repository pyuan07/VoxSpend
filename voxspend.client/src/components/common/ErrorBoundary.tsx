// A class component can't use the useTranslation hook, so it reads the shared i18n instance.
import i18n from "@/lib/i18n";
import { Component, ErrorInfo, ReactNode } from "react";
import { AlertCircle, RefreshCw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { reportRenderError } from "@/lib/monitoring";

interface Props {
  children: ReactNode;
  fallback?: ReactNode;
}

interface State {
  hasError: boolean;
  error: Error | null;
}

export class ErrorBoundary extends Component<Props, State> {
  constructor(props: Props) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error: Error): State {
    return { hasError: true, error };
  }

  componentDidCatch(error: Error, info: ErrorInfo): void {
    console.error("[ErrorBoundary] Uncaught render error:", error, info.componentStack);
    reportRenderError(error, info.componentStack);
  }

  private handleReset = (): void => {
    this.setState({ hasError: false, error: null });
  };

  render(): ReactNode {
    if (!this.state.hasError) {
      return this.props.children;
    }

    if (this.props.fallback) {
      return this.props.fallback;
    }

    return (
      <div className="flex flex-col items-center justify-center min-h-[400px] p-8 text-center">
        <AlertCircle className="h-12 w-12 text-destructive mb-4" />
        <h3 className="text-lg font-semibold mb-2">{i18n.t("ui.common.somethingWentWrong")}</h3>
        <p className="text-muted-foreground mb-4 max-w-md">
          {i18n.t("ui.common.unexpectedError")}
        </p>
        <div className="flex gap-3">
          <Button onClick={this.handleReset} variant="outline" className="gap-2">
            <RefreshCw className="h-4 w-4" />
            {i18n.t("ui.common.tryAgain")}
          </Button>
          <Button onClick={() => window.location.reload()} variant="default">
            {i18n.t("ui.common.reloadPage")}
          </Button>
        </div>
      </div>
    );
  }
}
