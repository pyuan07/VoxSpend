import { useTranslation } from "react-i18next";
import { ReactNode, useEffect } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { useAuthStore } from "@/stores/useAuthStore";
import { useUserStore } from "@/stores/userStore";
import { LoadingState } from "@/components/ui/loading-state";

interface ProtectedRouteProps {
  children: ReactNode;
}

const ONBOARDING_PATH = "/onboarding";

export const ProtectedRoute = ({ children }: ProtectedRouteProps) => {
  const { t } = useTranslation();
  const { isAuthenticated, isLoading, token } = useAuthStore();
  const { profile, sessionLoaded, ensureProfile } = useUserStore();
  const location = useLocation();
  const signedIn = isAuthenticated && !!token;

  // Load the profile once per page session to know whether onboarding is done
  useEffect(() => {
    if (signedIn && !sessionLoaded) {
      void ensureProfile();
    }
  }, [signedIn, sessionLoaded, ensureProfile]);

  // Show loading state while checking authentication
  if (isLoading) {
    return <LoadingState message={t("ui.common.checkingSignIn")} />;
  }

  // If not authenticated or no token, redirect to login
  if (!signedIn) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (!sessionLoaded) {
    return <LoadingState message={t("ui.common.loadingSettings")} />;
  }

  // New users finish (or skip) onboarding first. An older API without the flag sends no value: don't block.
  if (profile && profile.onboardingCompleted === false && location.pathname !== ONBOARDING_PATH) {
    return <Navigate to={ONBOARDING_PATH} replace />;
  }

  // User is authenticated, render the protected content
  return <>{children}</>;
};
