import { useAuthStore } from "@/stores/authStore";
import { useState, useEffect } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useTheme } from "@/contexts/ThemeContext";
import { getCommonCurrencies, getCurrencyInfo, CurrencyCode } from "@/types/currency";

const RegisterPage = () => {
  const { t } = useTranslation();
  const { theme } = useTheme();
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
  const { register, isLoading, isAuthenticated } = useAuthStore();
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
      // Successfully registered, navigate to login page
      navigate("/login", { 
        replace: true,
        state: { 
          message: "Registration successful! Please log in with your new account.",
          email: formData.email 
        }
      });
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : t("error");
      setError(errorMessage);
    }
  };

  return (
    <div className="flex flex-col md:flex-row min-h-screen">
      {/* Left side - Form */}
      <div className="w-full md:w-1/2 flex items-center justify-center bg-white dark:bg-gray-900 p-8 md:p-12">
        <div className="w-full max-w-md">
          <div className="flex items-center justify-center mb-6">
            <span className="text-yellow-500 text-3xl mr-2">💹</span>
            <h2 className="text-2xl font-semibold text-gray-900 dark:text-white">
              {t("createYourAccount")}
            </h2>
          </div>

          {/* Social Register Buttons */}
          <div className="flex flex-col gap-3 mb-6">
            <button className="flex items-center justify-center bg-white dark:bg-gray-800 border border-gray-300 dark:border-gray-600 rounded-md py-2 px-4 text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors">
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
            <div className="flex-grow border-t border-gray-300 dark:border-gray-600"></div>
            <span className="flex-shrink mx-4 text-gray-500 dark:text-gray-400 text-sm">{t("or")}</span>
            <div className="flex-grow border-t border-gray-300 dark:border-gray-600"></div>
          </div>

          {error && (
            <div className="rounded-md bg-red-50 dark:bg-red-900/20 p-4 mb-4">
              <div className="flex">
                <div className="ml-3">
                  <h3 className="text-sm font-medium text-red-800 dark:text-red-400">{error}</h3>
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
                className="block w-full border border-gray-300 dark:border-gray-600 rounded-md px-3 py-2.5 placeholder-gray-400 dark:placeholder-gray-500 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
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
                className="block w-full border border-gray-300 dark:border-gray-600 rounded-md px-3 py-2.5 placeholder-gray-400 dark:placeholder-gray-500 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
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
                  passwordError ? "border-red-500" : "border-gray-300 dark:border-gray-600"
                } rounded-md px-3 py-2.5 placeholder-gray-400 dark:placeholder-gray-500 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500`}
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
                  passwordError ? "border-red-500" : "border-gray-300 dark:border-gray-600"
                } rounded-md px-3 py-2.5 placeholder-gray-400 dark:placeholder-gray-500 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500`}
                placeholder={t("confirmPassword")}
                value={formData.confirmPassword}
                onChange={handleChange}
              />
              {passwordError && (
                <p className="mt-1 text-sm text-red-600 dark:text-red-400">{passwordError}</p>
              )}
            </div>

            <div>
              <select
                id="defaultCurrency"
                name="defaultCurrency"
                required
                className="block w-full border border-gray-300 dark:border-gray-600 rounded-md px-3 py-2.5 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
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
                className="h-4 w-4 text-blue-600 focus:ring-blue-500 border-gray-300 rounded cursor-pointer"
                checked={agreeTerms}
                onChange={(e) => setAgreeTerms(e.target.checked)}
              />
              <label
                htmlFor="agree-terms"
                className="ml-2 block text-sm text-gray-700 dark:text-gray-300 cursor-pointer"
              >
                {t("agreeToTerms")}{" "}
                <a
                  href="#"
                  className="text-blue-600 hover:text-blue-800 dark:text-blue-400 dark:hover:text-blue-300 transition-colors"
                >
                  {t("termsOfService")}
                </a>{" "}
                {t("and")}{" "}
                <a
                  href="#"
                  className="text-blue-600 hover:text-blue-800 dark:text-blue-400 dark:hover:text-blue-300 transition-colors"
                >
                  {t("privacyPolicy")}
                </a>
              </label>
            </div>

            <div>
              <button
                type="submit"
                disabled={isLoading || !agreeTerms}
                className="w-full bg-indigo-600 text-white py-2.5 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors disabled:bg-indigo-400"
              >
                {isLoading ? t("creatingAccount") : t("createAccount")}
              </button>
            </div>
          </form>

          <div className="mt-6 text-center text-sm text-gray-500 dark:text-gray-400">
            <span>{t("alreadyHaveAccount")} </span>
            <Link to="/login" className="text-blue-600 hover:text-blue-800 dark:text-blue-400 dark:hover:text-blue-300">
              {t("signIn")}
            </Link>
          </div>
        </div>
      </div>

      {/* Right side - VoxSpend Description */}
      <div className="hidden md:block md:w-1/2 bg-gradient-to-br from-purple-600 via-violet-600 to-blue-500 relative overflow-hidden">
        <div className="absolute top-0 left-0 w-full h-full">
          <div className="absolute top-[15%] left-[10%] w-[70%] h-[70%] bg-pink-300 rounded-full opacity-30"></div>
          <div className="absolute bottom-[10%] right-[10%] w-[50%] h-[60%] bg-green-400 rounded-full opacity-30"></div>
          <div className="absolute top-[40%] right-[20%] w-[30%] h-[30%] bg-blue-400 rounded-full opacity-30"></div>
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
