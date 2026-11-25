import { useState, useEffect, useRef } from "react";
import { useNavigate, Link, useSearchParams, useLocation } from "react-router-dom";
import { useTranslation } from "react-i18next";
import AuthHero from "../../components/auth/AuthHero";
import { ExclamationCircleIcon } from "@heroicons/react/24/outline";
import { useAuthStore } from "@/stores/authStore";
import { useToast } from "@/hooks/use-toast";
import { consumeOAuthState, createOAuthState } from "@/lib/oauthState";
import { ThemeToggle } from "../../components/ui/theme-toggle";
import { LanguageSwitcher } from "../../components/ui/language-switcher";

const LoginPage = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const { toast } = useToast();
  const { t } = useTranslation();
  const login = useAuthStore((state) => state.login);
  const getGoogleAuthUrl = useAuthStore((state) => state.getGoogleAuthUrl);
  const handleGoogleCallback = useAuthStore((state) => state.handleGoogleCallback);
  const getMicrosoftAuthUrl = useAuthStore((state) => state.getMicrosoftAuthUrl);
  const handleMicrosoftCallback = useAuthStore((state) => state.handleMicrosoftCallback);
  const isLoading = useAuthStore((state) => state.isLoading);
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
          description: "This sign-in link is invalid or has expired. Please start the sign-in again.",
          variant: "destructive",
        });
        navigate("/login", { replace: true });
        return;
      }

      if (provider === "microsoft") {
        // Handle Microsoft OAuth callback
        handleMicrosoftCallback(code, redirectUri)
          .then(() => {
            toast({
              title: t("success"),
              description: "You have successfully logged in with Microsoft.",
              variant: "success",
            });
            navigate("/dashboard");
          })
          .catch((error) => {
            console.error("Microsoft authentication failed:", error);
            toast({
              title: t("error"),
              description: error?.message || "Failed to authenticate with Microsoft. Please try again.",
              variant: "destructive",
            });
            navigate("/login", { replace: true });
          });
      } else {
        // Handle Google OAuth callback (default)
        handleGoogleCallback(code, redirectUri)
          .then(() => {
            toast({
              title: t("success"),
              description: "You have successfully logged in with Google.",
              variant: "success",
            });
            navigate("/dashboard");
          })
          .catch((error) => {
            console.error("Google authentication failed:", error);
            toast({
              title: t("error"),
              description: error?.message || "Failed to authenticate with Google. Please try again.",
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
      // Clear the success message after 5 seconds
      const timer = setTimeout(() => {
        setSuccessMessage(null);
      }, 5000);
      return () => clearTimeout(timer);
    }
  }, [location.state]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData({ 
      ...formData, 
      [name]: value 
    });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await login({ email: formData.email, password: formData.password });
      toast({
        title: t("success"),
        description: "You have successfully logged in.",
        variant: "success",
      });
      navigate("/dashboard");
    } catch (error) {
      const errorMessage = error instanceof Error ? error.message : "Login failed. Please try again.";
      setError(errorMessage);
      toast({
        title: t("error"),
        description: errorMessage,
        variant: "destructive",
      });
    }
  };

  const handleGoogleLogin = async () => {
    try {
      const redirectUri = `${window.location.origin}/login`;
      const url = await getGoogleAuthUrl(redirectUri, createOAuthState("google"));
      
      // Validate URL before redirecting
      if (!url || !url.includes('accounts.google.com')) {
        throw new Error('Invalid Google authentication URL received');
      }
      
      window.location.href = url;
    } catch (error) {
      console.error("Failed to get Google auth URL:", error);
      toast({
        title: t("error"),
        description: error instanceof Error ? error.message : "Failed to initiate Google login. Please try again.",
        variant: "destructive",
      });
    }
  };

  const handleMicrosoftLogin = async () => {
    try {
      const redirectUri = `${window.location.origin}/login`;
      const url = await getMicrosoftAuthUrl(redirectUri, createOAuthState("microsoft"));
      
      // Validate URL before redirecting
      if (!url || !url.includes('login.microsoftonline.com')) {
        throw new Error('Invalid Microsoft authentication URL received');
      }
      
      window.location.href = url;
    } catch (error) {
      console.error("Failed to get Microsoft auth URL:", error);
      toast({
        title: t("error"),
        description: error instanceof Error ? error.message : "Failed to initiate Microsoft login. Please try again.",
        variant: "destructive",
      });
    }
  };

  return (
    <div className="flex flex-col md:flex-row min-h-screen bg-background">
      {/* Left side - Form */}
      <div className="w-full md:w-1/2 flex items-center justify-center bg-card p-8 md:p-12">
        <div className="w-full max-w-md">
          {/* Theme and Language Controls - Mobile */}
          <div className="flex justify-between items-center mb-6 md:hidden">
            <div></div>
            <div className="flex items-center space-x-2">
              <ThemeToggle />
              <LanguageSwitcher />
            </div>
          </div>

          <div className="flex items-center justify-center mb-6">
            <span className="text-yellow-500 text-3xl mr-2">💹</span>
            <h2 className="text-2xl font-semibold text-foreground">
              {t('signIn')} to VoxSpend
            </h2>
          </div>

          {/* Theme and Language Controls - Desktop */}
          <div className="hidden md:flex justify-end items-center mb-6 space-x-2">
            <ThemeToggle />
            <LanguageSwitcher />
          </div>

          {/* Social Login Buttons */}
          <div className="flex flex-col gap-3 mb-6">
            <button
              onClick={handleGoogleLogin}
              className="flex items-center justify-center bg-background border border-border rounded-md py-2 px-4 text-foreground hover:bg-muted transition-colors"
            >
              <img
                src="/images/google-icon.svg"
                alt="Google"
                className="w-5 h-5 mr-2"
              />
              {t('signIn')} with Google
            </button>
            <button
              onClick={handleMicrosoftLogin}
              className="flex items-center justify-center bg-[#0078d4] text-white rounded-md py-2 px-4 hover:bg-[#106ebe] transition-colors"
            >
              <img
                src="/images/microsoft-icon.svg"
                alt="Microsoft"
                className="w-5 h-5 mr-2"
              />
              {t('signIn')} with Microsoft
            </button>
          </div>

          <div className="relative flex items-center justify-center mb-6">
            <div className="flex-grow border-t border-border"></div>
            <span className="flex-shrink mx-4 text-muted-foreground text-sm">Or</span>
            <div className="flex-grow border-t border-border"></div>
          </div>

          {successMessage && (
            <div className="rounded-md bg-green-50 dark:bg-green-900/20 border border-green-200 dark:border-green-800 p-4 mb-4">
              <div className="flex">
                <svg className="h-5 w-5 text-green-500 mr-2" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
                </svg>
                <div className="ml-1">
                  <h3 className="text-sm font-medium text-green-800 dark:text-green-400">{successMessage}</h3>
                </div>
              </div>
            </div>
          )}

          {error && (
            <div className="rounded-md bg-destructive/10 border border-destructive/20 p-4 mb-4">
              <div className="flex">
                <ExclamationCircleIcon className="h-5 w-5 text-destructive mr-2" />
                <div>
                  <h3 className="text-sm font-medium text-destructive">{error}</h3>
                </div>
              </div>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <input
                id="email-address"
                name="email"
                type="email"
                autoComplete="email"
                required
                className="block w-full border border-border rounded-md px-3 py-2.5 bg-background text-foreground placeholder-muted-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary"
                placeholder={t('email')}
                value={formData.email}
                onChange={handleChange}
              />
            </div>

            <div>
              <input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                required
                className="block w-full border border-border rounded-md px-3 py-2.5 bg-background text-foreground placeholder-muted-foreground focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary"
                placeholder={t('password')}
                value={formData.password}
                onChange={handleChange}
              />
            </div>

            <div className="flex items-center justify-end">
              <div className="text-sm">
                <Link
                  to="/forgot-password"
                  className="text-primary hover:text-primary/80 transition-colors"
                >
                  {t('forgotPassword')}
                </Link>
              </div>
            </div>

            <div>
              <button
                type="submit"
                disabled={isLoading}
                className="w-full bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary transition-colors disabled:opacity-50"
              >
                {isLoading ? t('loading') : t('signIn')}
              </button>
            </div>
          </form>

          <div className="mt-6 text-center text-sm text-muted-foreground">
            <span>{t('dontHaveAccount')} </span>
            <Link to="/register" className="text-primary hover:text-primary/80">
              {t('signUp')}
            </Link>
          </div>
        </div>
      </div>

      {/* Right side - VoxSpend Description */}
      <AuthHero />
    </div>
  );
};

export default LoginPage;