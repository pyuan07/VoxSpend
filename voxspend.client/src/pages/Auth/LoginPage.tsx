import { ArrowRight, Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { PasswordInput } from "@/components/ui/password-input";
import { Label } from "@/components/ui/label";
import { FormField } from "@/components/ui/form-field";
import { useState, useEffect, useRef } from "react";
import { useNavigate, Link, useSearchParams, useLocation, Navigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AuthAlert, AuthLayout } from "../../components/auth/AuthLayout";
import { useAuthStore } from "@/stores/useAuthStore";
import { useToast } from "@/hooks/use-toast";
import { consumeOAuthState } from "@/lib/oauthState";
import { SocialSignInButtons } from "@/components/auth/SocialSignInButtons";

const LoginPage = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const { toast } = useToast();
  const { t } = useTranslation();
  const login = useAuthStore((state) => state.login);
  const handleGoogleCallback = useAuthStore((state) => state.handleGoogleCallback);
  const handleMicrosoftCallback = useAuthStore((state) => state.handleMicrosoftCallback);
  const isLoading = useAuthStore((state) => state.isLoading);
  const signedIn = useAuthStore((state) => state.isAuthenticated && !!state.token);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const [formData, setFormData] = useState({
    email: "",
    password: "",
  });

  // The callback effect can run twice for one URL (StrictMode, dependency changes);
  // the code and the stored state are single-use, so process each code once.
  const handledOAuthCode = useRef<string | null>(null);

  // Handle OAuth callback (Google & Microsoft)
  useEffect(() => {
    const code = searchParams.get("code");
    const error = searchParams.get("error");
    const state = searchParams.get("state");
    
    // Handle OAuth error responses
    if (error) {
      const errorDescription = searchParams.get("error_description") || "OAuth authentication failed";
      console.error("OAuth error:", error, errorDescription);
      toast({
        title: t("error"),
        description: errorDescription,
        variant: "destructive",
      });
      // Clean up URL
      navigate("/login", { replace: true });
      return;
    }
    
    // Handle successful OAuth callback
    if (code && handledOAuthCode.current !== code) {
      handledOAuthCode.current = code;
      const redirectUri = `${window.location.origin}/login`;

      // Only accept a callback this tab started (login-CSRF protection); the state also names the provider
      const provider = consumeOAuthState(state);
      if (!provider) {
        toast({
          title: t("error"),
          description: t("ui.auth.oauthLinkInvalid"),
          variant: "destructive",
        });
        navigate("/login", { replace: true });
        return;
      }

      if (provider === "microsoft") {
        // Handle Microsoft OAuth callback
        handleMicrosoftCallback(code, redirectUri)
          .then(() => {
            navigate("/dashboard", { replace: true });
          })
          .catch((error) => {
            console.error("Microsoft authentication failed:", error);
            toast({
              title: t("error"),
              description: error?.message || t("ui.auth.oauthFailed", { provider: "Microsoft" }),
              variant: "destructive",
            });
            navigate("/login", { replace: true });
          });
      } else {
        // Handle Google OAuth callback (default)
        handleGoogleCallback(code, redirectUri)
          .then(() => {
            navigate("/dashboard", { replace: true });
          })
          .catch((error) => {
            console.error("Google authentication failed:", error);
            toast({
              title: t("error"),
              description: error?.message || t("ui.auth.oauthFailed", { provider: "Google" }),
              variant: "destructive",
            });
            navigate("/login", { replace: true });
          });
      }
    }
  }, [searchParams, handleGoogleCallback, handleMicrosoftCallback, navigate, toast, t]);

  // Handle registration success state
  useEffect(() => {
    if (location.state?.message) {
      setSuccessMessage(location.state.message);
      setError(null); // Clear any existing error
      // Pre-fill email if provided
      if (location.state.email) {
        setFormData(prev => ({
          ...prev,
          email: location.state.email
        }));
      }
    }
  }, [location.state]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData({ 
      ...formData, 
      [name]: value 
    });
  };

  // ProtectedRoute sends signed-out visitors here with the page they asked for; go back there after signing in.
  // It is a router location, so it can only be a path inside the app.
  const from = (location.state as { from?: { pathname?: string; search?: string } } | null)?.from;
  const returnTo = from?.pathname && from.pathname !== "/login" ? `${from.pathname}${from.search ?? ""}` : "/dashboard";
  const hasNotice = Boolean((location.state as { message?: string } | null)?.message);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccessMessage(null);
    try {
      await login({ email: formData.email, password: formData.password });
      void navigate(returnTo, { replace: true });
    } catch (error) {
      const errorMessage = error instanceof Error ? error.message : t("ui.auth.signInFailed");
      // Shown inline above the form (role="alert"); a toast as well would announce it twice.
      setError(errorMessage);
    }
  };

  // Already signed in (the site's address, a bookmark, the back button): skip the form.
  // An OAuth return (?code=) is still being handled by the effect above.
  if (signedIn && !isLoading && !searchParams.get("code") && !hasNotice) {
    return <Navigate to={returnTo} replace />;
  }

  return (
    <AuthLayout
      title={t('ui.auth.signInTitle')}
      description={t('ui.auth.signInSubtitle')}
      footer={
        <>
          {t('dontHaveAccount')}{' '}
          <Link to="/register" className="font-medium text-primary underline-offset-4 hover:underline">
            {t('signUp')}
          </Link>
        </>
      }
    >
      {successMessage && <AuthAlert variant="success">{successMessage}</AuthAlert>}
      {error && <AuthAlert variant="error">{error}</AuthAlert>}

      <Link
        to="/demo"
        className="mb-6 flex min-h-11 items-center justify-between gap-3 rounded-lg border border-primary/30 bg-primary/5 px-4 py-2.5 text-sm transition-colors hover:bg-primary/10 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
      >
        <span>
          <span className="text-muted-foreground">{t("ux.demo.prompt")}</span>{" "}
          <span className="font-medium text-primary">{t("ux.demo.start")}</span>
        </span>
        <ArrowRight className="h-4 w-4 shrink-0 text-primary" aria-hidden />
      </Link>

      <SocialSignInButtons />

      <form onSubmit={handleSubmit} className="space-y-4">
        <FormField id="email-address" label={t('email')}>
          <Input
            name="email"
            type="email"
            autoComplete="email"
            inputMode="email"
            required
            className="h-11"
            value={formData.email}
            onChange={handleChange}
          />
        </FormField>

        <div className="space-y-1.5">
          <div className="flex items-baseline justify-between gap-3">
            <Label htmlFor="password" className="text-foreground">{t('password')}</Label>
            <Link to="/forgot-password" className="text-sm font-medium text-primary underline-offset-4 hover:underline">
              {t('forgotPassword')}
            </Link>
          </div>
          <PasswordInput
            id="password"
            name="password"
            autoComplete="current-password"
            required
            className="h-11"
            value={formData.password}
            onChange={handleChange}
          />
        </div>

        <Button type="submit" disabled={isLoading} className="h-11 w-full">
          {isLoading && <Loader2 className="animate-spin" aria-hidden />}
          {isLoading ? t('loading') : t('signIn')}
        </Button>
      </form>
    </AuthLayout>
  );
};

export default LoginPage;
