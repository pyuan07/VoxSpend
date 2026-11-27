import { ReactNode, useEffect } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { useAuthStore } from "@/stores/authStore";
import { useUserStore } from "@/stores/userStore";
import { LoadingState } from "@/components/ui/loading-state";

interface ProtectedRouteProps {
  children: ReactNode;
}

const ONBOARDING_PATH = "/onboarding";

export const ProtectedRoute = ({ children }: ProtectedRouteProps) => {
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
    return <LoadingState message="Checking authentication..." />;
  }

  // If not authenticated or no token, redirect to login
  if (!signedIn) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (!sessionLoaded) {
    return <LoadingState message="Loading your settings..." />;
  }

  // New users finish (or skip) onboarding first. An older API without the flag sends no value: don't block.
  if (profile && profile.onboardingCompleted === false && location.pathname !== ONBOARDING_PATH) {
    return <Navigate to={ONBOARDING_PATH} replace />;
  }

  // User is authenticated, render the protected content
  return <>{children}</>;
};
