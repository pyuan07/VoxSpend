import { AuthAlert, AuthLayout } from "@/components/auth/AuthLayout";
import { SocialSignInButtons } from "@/components/auth/SocialSignInButtons";
import { useAuthStore } from "@/stores/useAuthStore";
import { useState, useEffect, useRef } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { getCommonCurrencies, getCurrencyInfo } from "@/types/currency";
import { guessCurrency } from "@/lib/guessCurrency";
import { Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { NativeSelect } from "@/components/ui/native-select";
import { FormField } from "@/components/ui/form-field";
import { PasswordRequirements } from "@/components/auth/PasswordRequirements";
import { passwordMeetsRules } from "@/lib/passwordRules";

const RegisterPage = () => {
  const { t } = useTranslation();
  const [formData, setFormData] = useState({
    username: "",
    email: "",
    password: "",
    confirmPassword: "",
    // Pre-selected from the time zone / language; the user can still change it below.
    defaultCurrency: guessCurrency() as string,
  });
  const [agreeTerms, setAgreeTerms] = useState(false);
  const [termsError, setTermsError] = useState(false);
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
      setTermsError(true);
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
    <AuthLayout
      title={t("createYourAccount")}
      description={t("ui.auth.registerSubtitle")}
      footer={
        <>
          {t("alreadyHaveAccount")}{" "}
          <Link to="/login" className="font-medium text-primary underline-offset-4 hover:underline">
            {t("signIn")}
          </Link>
        </>
      }
    >
      {error && <AuthAlert variant="error">{error}</AuthAlert>}

      {/* Social sign-in: a first sign-in creates the account */}
      <SocialSignInButtons />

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
            aria-invalid={termsError || undefined}
            aria-describedby={termsError ? "agree-terms-error" : undefined}
            id="agree-terms"
            name="agree-terms"
            type="checkbox"
            className="mt-0.5 h-4 w-4 cursor-pointer rounded border-input text-primary focus:ring-ring"
            checked={agreeTerms}
            onChange={(e) => {
              setAgreeTerms(e.target.checked);
              setTermsError(false);
            }}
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
        {termsError && (
          <p id="agree-terms-error" role="alert" className="-mt-2 text-sm text-destructive">
            {t("ux.mustAgreeTerms")}
          </p>
        )}

        <Button type="submit" disabled={isLoading} className="h-11 w-full">
          {isLoading && <Loader2 className="animate-spin" aria-hidden />}
          {isLoading ? t("creatingAccount") : t("createAccount")}
        </Button>
      </form>
    </AuthLayout>
  );
};

export default RegisterPage;
