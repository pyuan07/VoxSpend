import { LogoMark } from "@/components/brand/Logo";
import { SocialSignInButtons } from "@/components/auth/SocialSignInButtons";
import { useAuthStore } from "@/stores/useAuthStore";
import { useState, useEffect, useRef } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useTheme } from "@/contexts/ThemeContext";
import { getCommonCurrencies, getCurrencyInfo } from "@/types/currency";
import { guessCurrency } from "@/lib/guessCurrency";
import { AlertCircle, Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { NativeSelect } from "@/components/ui/native-select";
import { FormField } from "@/components/ui/form-field";
import { PasswordRequirements } from "@/components/auth/PasswordRequirements";
import { passwordMeetsRules } from "@/lib/passwordRules";

const RegisterPage = () => {
  const { t } = useTranslation();
  useTheme();
  const [formData, setFormData] = useState({
    username: "",
    email: "",
    password: "",
    confirmPassword: "",
    // Pre-selected from the time zone / language; the user can still change it below.
    defaultCurrency: guessCurrency() as string,
  });
  const [agreeTerms, setAgreeTerms] = useState(false);
  // Which field the password problem belongs to, so the message sits under that field.
  const [passwordError, setPasswordError] = useState<{ field: "password" | "confirm"; message: string } | null>(null);
  const navigate = useNavigate();

  const { register, login, isLoading, isAuthenticated } = useAuthStore();
  const [error, setError] = useState<string | null>(null);
  const isRegisteringRef = useRef(false);

  // Redirect if already authenticated (but not while handleSubmit is signing in a new user for /onboarding)
  useEffect(() => {
    if (isAuthenticated && !isRegisteringRef.current) {
      navigate("/dashboard");
    }
  }, [isAuthenticated, navigate]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));

    // Clear password error when user types in password fields
    if (name === "password" || name === "confirmPassword") {
      setPasswordError(null);
    }
  };

  const handleSelectChange = (e: React.ChangeEvent<HTMLSelectElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));
  };

  const validateForm = () => {
    if (!passwordMeetsRules(formData.password)) {
      setPasswordError({ field: "password", message: t("ux.password.invalid") });
      return false;
    }

    if (formData.password !== formData.confirmPassword) {
      setPasswordError({ field: "confirm", message: t("passwordsDoNotMatch") });
      return false;
    }

    if (!agreeTerms) {
      return false;
    }

    return true;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!validateForm()) {
      return;
    }

    isRegisteringRef.current = true;
    try {
      await register({
        username: formData.username,
        email: formData.email,
        password: formData.password,
        confirmPassword: formData.confirmPassword,
        defaultCurrency: formData.defaultCurrency,
      });
      // Sign the new user in straight away and start onboarding. If that fails, fall back to the login page.
      try {
        await login({ email: formData.email, password: formData.password });
        navigate("/onboarding", { replace: true });
      } catch {
        isRegisteringRef.current = false;
        navigate("/login", {
          replace: true,
          state: {
            message: t("ui.auth.registered"),
            email: formData.email
          }
        });
      }
    } catch (err) {
      isRegisteringRef.current = false;
      const errorMessage = err instanceof Error ? err.message : t("error");
      setError(errorMessage);
    }
  };

  return (
    <div className="flex flex-col md:flex-row min-h-screen">
      {/* Left side - Form */}
      <div className="w-full md:w-1/2 flex items-center justify-center bg-card p-8 md:p-12">
        <div className="w-full max-w-md">
          <div className="flex items-center justify-center mb-6">
            <LogoMark className="h-9 w-9 mr-3" />
            <h2 className="text-2xl font-semibold text-foreground">
              {t("createYourAccount")}
            </h2>
          </div>

          {/* Social sign-in: a first sign-in creates the account */}
          <SocialSignInButtons />

          <div className="relative flex items-center justify-center mb-6">
            <div className="flex-grow border-t border-input"></div>
            <span className="flex-shrink mx-4 text-muted-foreground text-sm">{t("or")}</span>
            <div className="flex-grow border-t border-input"></div>
          </div>

          {error && (
            <div role="alert" className="mb-4 flex gap-2 rounded-md border border-destructive/20 bg-destructive/10 p-4 text-sm font-medium text-destructive">
              <AlertCircle className="h-5 w-5 shrink-0" aria-hidden />
              {error}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <FormField id="username" label={t("username")} required>
              <Input
                name="username"
                type="text"
                autoComplete="username"
                required
                className="h-11"
                value={formData.username}
                onChange={handleChange}
              />
            </FormField>

            <FormField id="email" label={t("email")} required>
              <Input
                name="email"
                type="email"
                autoComplete="email"
                required
                className="h-11"
                value={formData.email}
                onChange={handleChange}
              />
            </FormField>

            <FormField
              id="password"
              label={t("password")}
              hint={<PasswordRequirements password={formData.password} />}
              error={passwordError?.field === "password" ? passwordError.message : undefined}
              required
            >
              <Input
                name="password"
                type="password"
                autoComplete="new-password"
                required
                className="h-11"
                value={formData.password}
                onChange={handleChange}
              />
            </FormField>

            <FormField id="confirmPassword" label={t("confirmPassword")} error={passwordError?.field === "confirm" ? passwordError.message : undefined} required>
              <Input
                name="confirmPassword"
                type="password"
                autoComplete="new-password"
                required
                className="h-11"
                value={formData.confirmPassword}
                onChange={handleChange}
              />
            </FormField>

            <FormField id="defaultCurrency" label={t("defaultCurrency")}>
              <NativeSelect
                name="defaultCurrency"
                required
                className="[&>select]:h-11"
                value={formData.defaultCurrency}
                onChange={handleSelectChange}
              >
                {getCommonCurrencies().map((currency) => {
                  const currencyInfo = getCurrencyInfo(currency);
                  return (
                    <option key={currency} value={currency}>
                      {currency} - {currencyInfo.name}
                    </option>
                  );
                })}
              </NativeSelect>
            </FormField>

            <div className="flex items-start gap-2">
              <input
                id="agree-terms"
                name="agree-terms"
                type="checkbox"
                required
                className="mt-0.5 h-4 w-4 cursor-pointer rounded border-input text-primary focus:ring-ring"
                checked={agreeTerms}
                onChange={(e) => setAgreeTerms(e.target.checked)}
              />
              <label htmlFor="agree-terms" className="block cursor-pointer text-sm text-foreground">
                {t("agreeToTerms")}{" "}
                <a href="#" className="text-primary underline-offset-4 hover:underline">
                  {t("termsOfService")}
                </a>{" "}
                {t("and")}{" "}
                <a href="#" className="text-primary underline-offset-4 hover:underline">
                  {t("privacyPolicy")}
                </a>
              </label>
            </div>

            <Button type="submit" disabled={isLoading || !agreeTerms} className="h-11 w-full text-sm">
              {isLoading && <Loader2 className="animate-spin" aria-hidden />}
              {isLoading ? t("creatingAccount") : t("createAccount")}
            </Button>
          </form>

          <div className="mt-6 text-center text-sm text-muted-foreground">
            <span>{t("alreadyHaveAccount")} </span>
            <Link to="/login" className="text-primary hover:text-primary">
              {t("signIn")}
            </Link>
          </div>
        </div>
      </div>

      {/* Right side - VoxSpend Description */}
      <div className="hidden md:block md:w-1/2 bg-brand-gradient relative overflow-hidden">
        <div className="absolute top-0 left-0 w-full h-full">
          <div className="absolute top-[15%] left-[10%] w-[70%] h-[70%] bg-white rounded-full opacity-30"></div>
          <div className="absolute bottom-[10%] right-[10%] w-[50%] h-[60%] bg-success/70 rounded-full opacity-30"></div>
          <div className="absolute top-[40%] right-[20%] w-[30%] h-[30%] bg-primary/70 rounded-full opacity-30"></div>
        </div>

        <div className="relative z-10 h-full flex flex-col justify-center p-12">
          <div className="max-w-md mx-auto">
            <h1 className="text-4xl font-bold text-white mb-6">
              {t("joinVoxSpendToday")}
            </h1>

            <p className="text-white text-lg mb-6">
              {t("joinThousandsOfUsers")}
            </p>

            <ul className="text-white space-y-4">
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>{t("free14DayTrial")}</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>{t("easyOnboarding")}</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>{t("dedicatedSupport")}</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>{t("cancelAnytime")}</span>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>
  );
};

export default RegisterPage;
