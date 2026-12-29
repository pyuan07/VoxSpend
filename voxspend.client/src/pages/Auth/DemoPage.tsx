import { useCallback, useEffect, useRef, useState } from "react";
import { Link, Navigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { AuthAlert, AuthLayout } from "@/components/auth/AuthLayout";
import { Button } from "@/components/ui/button";
import { useAuthStore } from "@/stores/useAuthStore";
import { guessCurrency } from "@/lib/guessCurrency";
import { toBackendLanguage } from "@/lib/appLanguage";

/** /demo: opens a private demo account with sample data straight away, so the link can be shared as it is. */
const DemoPage = () => {
  const { t, i18n } = useTranslation();
  const startDemo = useAuthStore((state) => state.startDemo);
  const signedIn = useAuthStore((state) => state.isAuthenticated && !!state.token);
  // After a reload the stored session is checked first. It may have ended (demo accounts last a day), and its
  // sign-out clears the refresh cookie, so a new demo must not start before that has finished.
  const checkingSession = useAuthStore((state) => !signedIn && (state.isAuthenticated || state.isLoading));
  const [error, setError] = useState<string | null>(null);
  // StrictMode runs effects twice; one visit must create one account
  const started = useRef(false);

  const start = useCallback(() => {
    setError(null);
    startDemo({ currency: guessCurrency(), language: toBackendLanguage(i18n.language) }).catch((err: unknown) =>
      setError(err instanceof Error ? err.message : t("error"))
    );
  }, [startDemo, i18n, t]);

  useEffect(() => {
    // Someone already signed in keeps their own session
    if (signedIn || checkingSession || started.current) return;
    started.current = true;
    start();
  }, [signedIn, checkingSession, start]);

  if (signedIn) return <Navigate to="/dashboard" replace />;

  return (
    <AuthLayout
      title={t("ux.demo.title")}
      description={t("ux.demo.description")}
      footer={
        <Link to="/login" className="font-medium text-primary underline-offset-4 hover:underline">
          {t("ux.demo.backToSignIn")}
        </Link>
      }
    >
      {error ? (
        <>
          <AuthAlert variant="error">{error}</AuthAlert>
          <Button className="h-11 w-full" onClick={start}>
            {t("ux.demo.retry")}
          </Button>
        </>
      ) : (
        <output className="flex items-start gap-3 text-sm text-muted-foreground">
          <Loader2 className="mt-0.5 h-5 w-5 shrink-0 animate-spin text-primary" aria-hidden />
          {t("ux.demo.preparing")}
        </output>
      )}
    </AuthLayout>
  );
};

export default DemoPage;
