import { LogoMark } from "@/components/brand/Logo";
import { useAuthStore } from "@/stores/authStore";
import { useState, useEffect } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useTheme } from "@/contexts/ThemeContext";
import { getCommonCurrencies, getCurrencyInfo } from "@/types/currency";

const RegisterPage = () => {
  const { t } = useTranslation();
  useTheme();
  const [formData, setFormData] = useState({
    username: "",
    email: "",
    password: "",
    confirmPassword: "",
    defaultCurrency: "USD",
  });
  const [agreeTerms, setAgreeTerms] = useState(false);
  const [passwordError, setPasswordError] = useState("");
  const navigate = useNavigate();

  // Use authStore instead of useAuth
  const { register, login, isLoading, isAuthenticated } = useAuthStore();
  const [error, setError] = useState<string | null>(null);

  // Redirect if already authenticated
  useEffect(() => {
    if (isAuthenticated) {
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
      setPasswordError("");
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
    if (formData.password !== formData.confirmPassword) {
      setPasswordError(t("passwordsDoNotMatch"));
      return false;
    }

    if (formData.password.length < 6) {
      setPasswordError(t("passwordMinLength"));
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
        navigate("/login", {
          replace: true,
          state: {
            message: "Registration successful! Please log in with your new account.",
            email: formData.email
          }
        });
      }
    } catch (err) {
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

          {/* Social Register Buttons */}
          <div className="flex flex-col gap-3 mb-6">
            <button className="flex items-center justify-center bg-card border border-input rounded-md py-2 px-4 text-foreground hover:bg-muted transition-colors">
              <img
                src="/images/google-icon.svg"
                alt="Google"
                className="w-5 h-5 mr-2"
              />
              {t("signInWithGoogle")}
            </button>
            <button className="flex items-center justify-center bg-[#1DA1F2] text-white rounded-md py-2 px-4 hover:bg-[#1a8cd8] transition-colors">
              <img
                src="/images/twitter-icon.svg"
                alt="Twitter"
                className="w-5 h-5 mr-2"
              />
              {t("signInWithTwitter")}
            </button>
          </div>

          <div className="relative flex items-center justify-center mb-6">
            <div className="flex-grow border-t border-input"></div>
            <span className="flex-shrink mx-4 text-muted-foreground text-sm">{t("or")}</span>
            <div className="flex-grow border-t border-input"></div>
          </div>

          {error && (
            <div className="rounded-md bg-destructive/10 p-4 mb-4">
              <div className="flex">
                <div className="ml-3">
                  <h3 className="text-sm font-medium text-destructive">{error}</h3>
                </div>
              </div>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <input
                id="username"
                name="username"
                type="text"
                required
                className="block w-full border border-input rounded-md px-3 py-2.5 placeholder-muted-foreground bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary"
                placeholder={t("username")}
                value={formData.username}
                onChange={handleChange}
              />
            </div>

            <div>
              <input
                id="email"
                name="email"
                type="email"
                autoComplete="email"
                required
                className="block w-full border border-input rounded-md px-3 py-2.5 placeholder-muted-foreground bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary"
                placeholder={t("email")}
                value={formData.email}
                onChange={handleChange}
              />
            </div>

            <div>
              <input
                id="password"
                name="password"
                type="password"
                autoComplete="new-password"
                required
                className={`block w-full border ${
                  passwordError ? "border-destructive" : "border-input"
                } rounded-md px-3 py-2.5 placeholder-muted-foreground bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary`}
                placeholder={t("password")}
                value={formData.password}
                onChange={handleChange}
              />
            </div>

            <div>
              <input
                id="confirmPassword"
                name="confirmPassword"
                type="password"
                autoComplete="new-password"
                required
                className={`block w-full border ${
                  passwordError ? "border-destructive" : "border-input"
                } rounded-md px-3 py-2.5 placeholder-muted-foreground bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary`}
                placeholder={t("confirmPassword")}
                value={formData.confirmPassword}
                onChange={handleChange}
              />
              {passwordError && (
                <p className="mt-1 text-sm text-destructive">{passwordError}</p>
              )}
            </div>

            <div>
              <select
                id="defaultCurrency"
                name="defaultCurrency"
                required
                className="block w-full border border-input rounded-md px-3 py-2.5 bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary"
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
              </select>
            </div>

            <div className="flex items-center">
              <input
                id="agree-terms"
                name="agree-terms"
                type="checkbox"
                required
                className="h-4 w-4 text-primary focus:ring-ring border-input rounded cursor-pointer"
                checked={agreeTerms}
                onChange={(e) => setAgreeTerms(e.target.checked)}
              />
              <label
                htmlFor="agree-terms"
                className="ml-2 block text-sm text-foreground cursor-pointer"
              >
                {t("agreeToTerms")}{" "}
                <a
                  href="#"
                  className="text-primary hover:text-primary transition-colors"
                >
                  {t("termsOfService")}
                </a>{" "}
                {t("and")}{" "}
                <a
                  href="#"
                  className="text-primary hover:text-primary transition-colors"
                >
                  {t("privacyPolicy")}
                </a>
              </label>
            </div>

            <div>
              <button
                type="submit"
                disabled={isLoading || !agreeTerms}
                className="w-full bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors disabled:bg-primary/70"
              >
                {isLoading ? t("creatingAccount") : t("createAccount")}
              </button>
            </div>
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
