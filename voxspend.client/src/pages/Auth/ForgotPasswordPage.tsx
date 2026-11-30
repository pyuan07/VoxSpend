import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Loader2, MailCheck } from "lucide-react";
import { useAuthStore } from "@/stores/useAuthStore";
import { AuthAlert, AuthLayout } from "@/components/auth/AuthLayout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { FormField } from "@/components/ui/form-field";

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
      setError(err instanceof Error ? err.message : t("ui.forgot.failed"));
    }
  };

  const backToSignIn = (
    <>
      {t("ui.forgot.remember")}{" "}
      <Link to="/login" className="font-medium text-primary underline-offset-4 hover:underline">
        {t("ui.forgot.signIn")}
      </Link>
    </>
  );

  if (submitted) {
    return (
      <AuthLayout title={t("ui.forgot.checkEmail")}>
        <div role="status" className="space-y-6">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-success/10 text-success">
            <MailCheck className="h-6 w-6" aria-hidden />
          </div>
          <p className="text-muted-foreground">{t("ui.forgot.sentTo", { email })}</p>
          <Button asChild className="h-11 w-full">
            <Link to="/login">{t("ui.forgot.backToLogin")}</Link>
          </Button>
          <Button type="button" variant="ghost" className="w-full" onClick={() => setSubmitted(false)}>
            {t("ui.forgot.tryAnotherEmail")}
          </Button>
        </div>
      </AuthLayout>
    );
  }

  return (
    <AuthLayout title={t("ui.forgot.title")} description={t("ui.forgot.intro")} footer={backToSignIn}>
      {error && <AuthAlert variant="error">{error}</AuthAlert>}

      <form onSubmit={handleSubmit} className="space-y-4">
        <FormField id="email" label={t("email")}>
          <Input
            name="email"
            type="email"
            autoComplete="email"
            inputMode="email"
            required
            className="h-11"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </FormField>

        <Button type="submit" disabled={isLoading} className="h-11 w-full">
          {isLoading && <Loader2 className="animate-spin" aria-hidden />}
          {isLoading ? t("ui.forgot.sending") : t("ui.forgot.send")}
        </Button>
      </form>
    </AuthLayout>
  );
};

export default ForgotPasswordPage;
