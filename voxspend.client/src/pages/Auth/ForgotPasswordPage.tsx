import { LogoMark } from "@/components/brand/Logo";
import { useAuthStore } from "@/stores/useAuthStore";
import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";

const ForgotPasswordPage = () => {
  const { t } = useTranslation();
  const [email, setEmail] = useState("");
  const [submitted, setSubmitted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const { forgotPassword, isLoading } = useAuthStore();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    try {
      await forgotPassword({ email });
      setSubmitted(true);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : t("ui.forgot.failed");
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
              {t("ui.forgot.title")}
            </h2>
          </div>

          {submitted ? (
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
                {t("ui.forgot.checkEmail")}
              </h3>
              <p className="text-muted-foreground mb-4">
                {t("ui.forgot.sentTo", { email })}
              </p>
              <Link
                to="/login"
                className="inline-block bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors"
              >
                {t("ui.forgot.backToLogin")}
              </Link>
            </div>
          ) : (
            <>
              <p className="text-muted-foreground mb-6">
                {t("ui.forgot.intro")}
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
                    id="email"
                    name="email"
                    type="email"
                    autoComplete="email"
                    required
                    className="block w-full border border-input rounded-md px-3 py-2.5 placeholder-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:border-primary"
                    placeholder={t("ui.forgot.emailPlaceholder")}
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </div>

                <div>
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="w-full bg-primary text-primary-foreground py-2.5 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-ring transition-colors"
                  >
                    {isLoading ? t("ui.forgot.sending") : t("ui.forgot.send")}
                  </button>
                </div>
              </form>

              <div className="mt-6 text-center text-sm text-muted-foreground">
                <span>{t("ui.forgot.remember")} </span>
                <Link to="/login" className="text-primary hover:text-primary">
                  {t("ui.forgot.signIn")}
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
              {t("ui.forgot.heroTitle")}
            </h1>

            <p className="text-white text-lg mb-6">
              {t("ui.forgot.heroText")}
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
                <span>{t("ui.forgot.heroPoint1")}</span>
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
                <span>{t("ui.forgot.heroPoint2")}</span>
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
                <span>{t("ui.forgot.heroPoint3")}</span>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ForgotPasswordPage;
