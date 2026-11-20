import { LogoMark } from "@/components/brand/Logo";
import { useState, useEffect } from "react";
import { Link, useNavigate, useLocation } from "react-router-dom";
import { ResetPasswordRequest } from "../../types";
import { useAuthStore } from "@/stores/authStore";
import { useTranslation } from "react-i18next";
import { useTheme } from "@/contexts/ThemeContext";

const ResetPasswordPage = () => {
  const { t } = useTranslation();
  useTheme();
  const [formData, setFormData] = useState<ResetPasswordRequest>({
    email: "",
    token: "",
    newPassword: "",
    confirmPassword: "",
  });
  const [passwordError, setPasswordError] = useState("");
  const [resetSuccess, setResetSuccess] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();

  // Use authStore instead of useAuth
  const { resetPassword, isLoading } = useAuthStore();
  const [error, setError] = useState<string | null>(null);

  // For linter errors, fix the unused variable in the try/catch
  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setPasswordError("");

    if (!validateForm()) {
      return;
    }

    try {
      await resetPassword(formData);
      setResetSuccess(true);

      // Redirect to login page after 3 seconds
      setTimeout(() => {
        navigate("/login");
      }, 3000);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : t("failedToResetPassword");
      setError(errorMessage);
    }
  };

  useEffect(() => {
    // Extract token from URL query parameters
    const searchParams = new URLSearchParams(location.search);
    const tokenParam = searchParams.get("token");

    if (tokenParam) {
      setFormData((prev) => ({ ...prev, token: tokenParam }));
    }
  }, [location]);

  const validateForm = () => {
    if (formData.newPassword !== formData.confirmPassword) {
      setPasswordError(t("passwordsDoNotMatch"));
      return false;
    }

    if (formData.newPassword.length < 6) {
      setPasswordError(t("passwordMinLength"));
      return false;
    }

    return true;
  };

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));

    if (name === "newPassword" || name === "confirmPassword") {
      setPasswordError("");
    }
  };

  if (!formData.token) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-muted p-4">
        <div className="w-full max-w-md rounded-lg bg-card p-8 shadow-md">
          <div className="text-center">
            <LogoMark className="block h-12 w-12 mx-auto mb-4" />
            <h2 className="text-2xl font-semibold text-destructive mb-4">
              {t("invalidResetLink")}
            </h2>
            <p className="text-muted-foreground mb-6">
              {t("resetLinkExpired")}
            </p>
            <Link
              to="/forgot-password"
              className="inline-block bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors"
            >
              {t("requestNewLink")}
            </Link>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="flex flex-col md:flex-row min-h-screen">
      {/* Left side - Form */}
      <div className="w-full md:w-1/2 flex items-center justify-center bg-card p-8 md:p-12">
        <div className="w-full max-w-md">
          <div className="flex items-center justify-center mb-6">
            <LogoMark className="h-9 w-9 mr-3" />
            <h2 className="text-2xl font-semibold text-foreground">
              {t("resetYourPassword")}
            </h2>
          </div>

          {resetSuccess ? (
            <div className="bg-success/10 border border-success/30 rounded-md p-6 text-center">
              <svg
                className="h-12 w-12 text-success mx-auto mb-4"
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
              <h3 className="text-lg font-medium text-foreground mb-2">
                {t("passwordResetSuccessful")}
              </h3>
              <p className="text-muted-foreground mb-4">
                {t("passwordResetSuccessMessage")}
              </p>
              <Link
                to="/login"
                className="inline-block bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors"
              >
                {t("signInNow")}
              </Link>
            </div>
          ) : (
            <>
              <p className="text-muted-foreground mb-6">
                {t("resetPasswordInstructions")}
              </p>

              {error && (
                <div className="rounded-md bg-destructive/10 p-4 mb-4">
                  <div className="flex">
                    <div className="ml-3">
                      <h3 className="text-sm font-medium text-destructive">
                        {error}
                      </h3>
                    </div>
                  </div>
                </div>
              )}

              <form onSubmit={handleSubmit} className="space-y-5">
                <div>
                  <input
                    id="newPassword"
                    name="newPassword"
                    type="password"
                    autoComplete="new-password"
                    required
                    className={`block w-full border ${
                      passwordError ? "border-destructive" : "border-input"
                    } rounded-md px-3 py-2.5 placeholder-muted-foreground bg-card text-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary`}
                    placeholder={t("newPassword")}
                    value={formData.newPassword}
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
                    placeholder={t("confirmNewPassword")}
                    value={formData.confirmPassword}
                    onChange={handleChange}
                  />
                  {passwordError && (
                    <p className="mt-1 text-sm text-destructive">{passwordError}</p>
                  )}
                </div>

                <div>
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="w-full bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors"
                  >
                    {isLoading ? t("resetting") : t("resetPassword")}
                  </button>
                </div>
              </form>

              <div className="mt-6 text-center text-sm text-muted-foreground">
                <span>{t("rememberPassword")} </span>
                <Link to="/login" className="text-primary hover:text-primary">
                  {t("signIn")}
                </Link>
              </div>
            </>
          )}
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
              {t("createNewPassword")}
            </h1>

            <p className="text-white text-lg mb-6">
              {t("oneStepAway")}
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
                <span>{t("useStrongPassword")}</span>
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
                <span>{t("combineCharacters")}</span>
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
                <span>{t("avoidGuessableInfo")}</span>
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
                <span>{t("storeSecurely")}</span>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ResetPasswordPage;
