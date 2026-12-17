import { AuthAlert, AuthLayout } from "@/components/auth/AuthLayout";
import { useState, useEffect } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { ResetPasswordRequest } from "../../types";
import { useAuthStore } from "@/stores/useAuthStore";
import { useTranslation } from "react-i18next";
import { CheckCircle2, Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { FormField } from "@/components/ui/form-field";
import { PasswordRequirements } from "@/components/auth/PasswordRequirements";
import { passwordMeetsRules } from "@/lib/passwordRules";

const ResetPasswordPage = () => {
  const { t } = useTranslation();
  const [formData, setFormData] = useState<ResetPasswordRequest>({
    email: "",
    token: "",
    newPassword: "",
    confirmPassword: "",
  });
  const [passwordError, setPasswordError] = useState<{ field: "password" | "confirm"; message: string } | null>(null);
  const [resetSuccess, setResetSuccess] = useState(false);
  const location = useLocation();
  const navigate = useNavigate();

  const { resetPassword, isLoading } = useAuthStore();
  const [error, setError] = useState<string | null>(null);

  // For linter errors, fix the unused variable in the try/catch
  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setPasswordError(null);

    if (!validateForm()) {
      return;
    }

    try {
      await resetPassword(formData);
      setResetSuccess(true);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : t("failedToResetPassword");
      setError(errorMessage);
    }
  };

  useEffect(() => {
    const searchParams = new URLSearchParams(location.search);
    const tokenParam = searchParams.get("token");

    if (tokenParam) {
      setFormData((prev) => ({ ...prev, token: tokenParam }));
      void navigate(location.pathname, { replace: true });
    }
  }, [location.pathname, location.search, navigate]);

  const validateForm = () => {
    if (!passwordMeetsRules(formData.newPassword)) {
      setPasswordError({ field: "password", message: t("ux.password.invalid") });
      return false;
    }

    if (formData.newPassword !== formData.confirmPassword) {
      setPasswordError({ field: "confirm", message: t("passwordsDoNotMatch") });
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
      setPasswordError(null);
    }
  };

  const backToSignIn = (
    <>
      {t("rememberPassword")}{" "}
      <Link to="/login" className="font-medium text-primary underline-offset-4 hover:underline">
        {t("signIn")}
      </Link>
    </>
  );

  if (!formData.token) {
    return (
      <AuthLayout title={t("invalidResetLink")} description={t("resetLinkExpired")} footer={backToSignIn}>
        <Button asChild className="h-11 w-full">
          <Link to="/forgot-password">{t("requestNewLink")}</Link>
        </Button>
      </AuthLayout>
    );
  }

  if (resetSuccess) {
    return (
      <AuthLayout title={t("passwordResetSuccessful")}>
        <output className="block space-y-6">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-success/10 text-success">
            <CheckCircle2 className="h-6 w-6" aria-hidden />
          </div>
          <p className="text-muted-foreground">{t("passwordResetSuccessMessage")}</p>
          <Button asChild className="h-11 w-full">
            <Link to="/login">{t("signInNow")}</Link>
          </Button>
        </output>
      </AuthLayout>
    );
  }

  return (
    <AuthLayout title={t("resetYourPassword")} description={t("resetPasswordInstructions")} footer={backToSignIn}>
      {error && <AuthAlert variant="error">{error}</AuthAlert>}

      <form onSubmit={handleSubmit} className="space-y-4">
        <FormField
          id="newPassword"
          label={t("newPassword")}
          hint={<PasswordRequirements password={formData.newPassword} />}
          error={passwordError?.field === "password" ? passwordError.message : undefined}
        >
          <Input
            name="newPassword"
            type="password"
            autoComplete="new-password"
            required
            className="h-11"
            value={formData.newPassword}
            onChange={handleChange}
          />
        </FormField>

        <FormField
          id="confirmPassword"
          label={t("confirmNewPassword")}
          error={passwordError?.field === "confirm" ? passwordError.message : undefined}
        >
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

        <Button type="submit" disabled={isLoading} className="h-11 w-full">
          {isLoading && <Loader2 className="animate-spin" aria-hidden />}
          {isLoading ? t("resetting") : t("resetPassword")}
        </Button>
      </form>
    </AuthLayout>
  );
};

export default ResetPasswordPage;
