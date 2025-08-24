import { ReactNode } from "react";
import MainLayout from "./MainLayout";
import { LoadingState } from "../ui/loading-state";
import { ErrorState } from "../ui/error-state";

interface PageWrapperProps {
  children?: ReactNode;
  loading?: boolean;
  error?: string | null;
  onRetry?: () => void;
  loadingMessage?: string;
}

export const PageWrapper = ({
  children,
  loading,
  error,
  onRetry,
  loadingMessage
}: PageWrapperProps) => {
  return (
    <MainLayout>
      {loading ? (
        <LoadingState message={loadingMessage} />
      ) : error ? (
        <ErrorState message={error} onRetry={onRetry} />
      ) : (
        children
      )}
    </MainLayout>
  );
};