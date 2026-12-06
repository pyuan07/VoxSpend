import React, { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { AlertCircle, Info, Loader2 } from "lucide-react";
import MainLayout from "../../components/layout/MainLayout";
import { useUserStore } from "@/stores/userStore";
import { useAuthStore } from "@/stores/useAuthStore";
import { CurrencyCode, getCurrencySymbol, getCommonCurrencies } from "../../types/currency";
import userService, { UpdateUserPreferencesRequest, Language } from "@/services/api/userService";
import authService from "@/services/api/authService";
import { TransactionExport } from "../../components/transactions/TransactionExport";
import { DisplaySettings } from "@/components/settings/DisplaySettings";
import { PageHeader } from "@/components/ui/page-header";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { NativeSelect } from "@/components/ui/native-select";
import { FormField } from "@/components/ui/form-field";
import { useToast } from "@/hooks/use-toast";
import { AiKeySettings } from "@/components/settings/AiKeySettings";
import { PasswordRequirements } from "@/components/auth/PasswordRequirements";
import { passwordMeetsRules } from "@/lib/passwordRules";
import { VOICE_LANGUAGES } from "@/lib/voiceLanguages";

interface PreferencesFormData {
  defaultCurrency: string;
  defaultLanguage: string;
  /** "auto" = server default */
  voiceLanguage: string;
}

interface PasswordFormData {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

type ProfileTab = "preferences" | "security" | "ai" | "export";

const Section = ({ title, description, children }: { title: string; description?: string; children: React.ReactNode }) => (
  <section className="rounded-xl border border-border bg-card p-4 shadow-sm sm:p-6">
    <h2 className="text-lg font-semibold text-foreground">{title}</h2>
    {description && <p className="mt-1 text-sm text-muted-foreground">{description}</p>}
    <div className="mt-4">{children}</div>
  </section>
);

const ErrorBanner = ({ message }: { message: string }) => (
  <div
    role="alert"
    className="mb-4 flex gap-2 rounded-md border border-destructive/30 bg-destructive/10 p-3 text-sm text-destructive"
  >
    <AlertCircle className="h-5 w-5 shrink-0" aria-hidden />
    {message}
  </div>
);

const ProfilePage: React.FC = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const navigate = useNavigate();
  const { profile, error: userError, fetchProfile, updatePreferences } = useUserStore();
  const [activeTab, setActiveTab] = useState<ProfileTab>("preferences");
  const [errorMessage, setErrorMessage] = useState("");
  const [languages, setLanguages] = useState<Language[]>([]);
  const [isLanguagesLoading, setIsLanguagesLoading] = useState(false);

  // Password change needs a current password, which OAuth-only accounts don't have.
  // Default to showing it while the profile loads (hasPassword undefined).
  const canChangePassword = profile?.hasPassword !== false;
  const oauthProvider = profile?.linkedProviders?.[0];

  // Leave the security tab if this account has no password
  useEffect(() => {
    if (!canChangePassword && activeTab === "security") {
      setActiveTab("preferences");
    }
  }, [canChangePassword, activeTab]);

  useEffect(() => {
    fetchProfile().catch((err: Error) => {
      setErrorMessage(err.message || t("ui.common.somethingWentWrong"));
    });
  }, [fetchProfile, t]);

  useEffect(() => {
    const fetchLanguages = async () => {
      setIsLanguagesLoading(true);
      try {
        setLanguages(await userService.getSupportedLanguages());
      } catch (err) {
        setErrorMessage(err instanceof Error ? err.message : t("noLanguagesAvailable"));
      } finally {
        setIsLanguagesLoading(false);
      }
    };

    void fetchLanguages();
  }, [t]);

  const {
    register: preferencesRegister,
    handleSubmit: handlePreferencesSubmit,
    formState: { errors: preferencesErrors, isSubmitting: isSavingPreferences },
    reset: resetPreferencesForm,
  } = useForm<PreferencesFormData>({
    defaultValues: {
      defaultCurrency: profile?.defaultCurrency || "USD",
      defaultLanguage: profile?.defaultLanguage || "en",
      voiceLanguage: profile?.voiceLanguage || "auto",
    },
  });

  const {
    register: passwordRegister,
    handleSubmit: handlePasswordSubmit,
    formState: { errors: passwordErrors, isSubmitting: isChangingPassword },
    reset: resetPasswordForm,
    watch: watchPassword,
  } = useForm<PasswordFormData>({
    defaultValues: {
      currentPassword: "",
      newPassword: "",
      confirmPassword: "",
    },
  });
  const newPassword = watchPassword("newPassword");

  useEffect(() => {
    if (profile) {
      resetPreferencesForm({
        defaultCurrency: profile.defaultCurrency || "USD",
        defaultLanguage: profile.defaultLanguage || "en",
        voiceLanguage: profile.voiceLanguage || "auto",
      });
    }
  }, [profile, resetPreferencesForm]);

  useEffect(() => {
    if (userError) {
      setErrorMessage(userError);
    }
  }, [userError]);

  const changeTab = (tab: string) => {
    setActiveTab(tab as ProfileTab);
    // An error belongs to the tab it came from
    setErrorMessage("");
  };

  const onPreferencesSubmit = async (data: PreferencesFormData) => {
    try {
      const preferences: UpdateUserPreferencesRequest = {
        defaultCurrency: data.defaultCurrency,
        defaultLanguage: data.defaultLanguage,
        voiceLanguage: data.voiceLanguage,
      };

      await updatePreferences(preferences);
      setErrorMessage("");
      toast({ variant: "success", title: t("preferencesUpdated") });
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : t("failedToUpdatePreferences"));
    }
  };

  const onPasswordSubmit = async (data: PasswordFormData) => {
    try {
      setErrorMessage("");
      await authService.changePassword(data);
      resetPasswordForm();
      // The server revokes every session on a password change, so sign in again with the new password.
      // Sign out only once the login page is showing: signing out here would let ProtectedRoute
      // redirect to /login itself, without the message.
      navigate("/login", { replace: true, state: { message: t("signInAgainAfterChange") } });
      setTimeout(() => useAuthStore.getState().logout(false), 0);
    } catch (err) {
      setErrorMessage(err instanceof Error && err.message ? err.message : t("failedToUpdatePassword"));
    }
  };

  const renderLanguageOptions = () => {
    if (isLanguagesLoading) return <option value="">{t("loadingLanguages")}</option>;
    if (languages.length === 0) return <option value="">{t("noLanguagesAvailable")}</option>;
    return languages.map((language) => (
      <option key={language.code} value={language.code}>
        {language.name}
      </option>
    ));
  };
  const languageOptions = renderLanguageOptions();

  const tabTriggerClass =
    "shrink-0 rounded-none border-b-2 border-transparent px-1 pb-2.5 pt-2 text-sm text-muted-foreground shadow-none hover:text-foreground data-[state=active]:border-primary data-[state=active]:bg-transparent data-[state=active]:text-primary data-[state=active]:shadow-none sm:text-base";

  return (
    <MainLayout>
      <PageHeader title={t("ux.settings")} description={t("ux.settingsDescription")} />

      <Tabs value={activeTab} onValueChange={changeTab}>
        {/* Scrolls sideways on narrow phones instead of wrapping */}
        <div className="-mx-4 mb-6 overflow-x-auto border-b border-border px-4 sm:mx-0 sm:px-0">
          <TabsList className="h-auto justify-start gap-5 rounded-none bg-transparent p-0">
            <TabsTrigger value="preferences" className={tabTriggerClass}>
              {t("preferences")}
            </TabsTrigger>
            {canChangePassword && (
              <TabsTrigger value="security" className={tabTriggerClass}>
                {t("security")}
              </TabsTrigger>
            )}
            <TabsTrigger value="ai" className={tabTriggerClass}>
              {t("onboarding.ai.settingsTab")}
            </TabsTrigger>
            <TabsTrigger value="export" className={tabTriggerClass}>
              {t("dataExport")}
            </TabsTrigger>
          </TabsList>
        </div>

        {/* Forms read best at a comfortable line length, so the content stays narrower than the page */}
        <div className="max-w-2xl">
          {errorMessage && <ErrorBanner message={errorMessage} />}

          <TabsContent value="preferences" className="mt-0 space-y-6">
            <Section title={t("ux.displaySettings")}>
              <DisplaySettings />
            </Section>

            <Section title={t("userPreferences")}>
              <form onSubmit={handlePreferencesSubmit(onPreferencesSubmit)} className="space-y-4">
                <FormField
                  id="defaultCurrency"
                  label={t("defaultCurrency")}
                  hint={t("ux.reportCurrencyHint")}
                  error={preferencesErrors.defaultCurrency?.message}
                >
                  <NativeSelect {...preferencesRegister("defaultCurrency", { required: t("currencyRequired") })}>
                    {getCommonCurrencies().map((code) => (
                      <option key={code} value={code}>
                        {code} - {getCurrencySymbol(code as CurrencyCode)}
                      </option>
                    ))}
                  </NativeSelect>
                </FormField>

                <FormField id="defaultLanguage" label={t("defaultLanguage")} error={preferencesErrors.defaultLanguage?.message}>
                  <NativeSelect
                    {...preferencesRegister("defaultLanguage", { required: t("languageRequired") })}
                    disabled={isLanguagesLoading}
                  >
                    {languageOptions}
                  </NativeSelect>
                </FormField>

                <FormField id="voiceLanguage" label={t("onboarding.voice.settingsLabel")}>
                  <NativeSelect {...preferencesRegister("voiceLanguage")}>
                    <option value="auto">{t("onboarding.voice.serverDefault")}</option>
                    {VOICE_LANGUAGES.map((code) => (
                      <option key={code} value={code}>
                        {t(`onboarding.voice.languages.${code}`)}
                      </option>
                    ))}
                  </NativeSelect>
                </FormField>

                <Button type="submit" disabled={isSavingPreferences || isLanguagesLoading}>
                  {isSavingPreferences && <Loader2 className="animate-spin" aria-hidden />}
                  {isSavingPreferences ? t("saving") : t("saveChanges")}
                </Button>
              </form>

              {/* Accounts that only sign in with Google or Microsoft */}
              {oauthProvider && !canChangePassword && (
                <div className="mt-6 flex gap-3 rounded-lg border border-primary/30 bg-primary/10 p-4 text-sm">
                  <Info className="h-5 w-5 shrink-0 text-primary" aria-hidden />
                  <div>
                    <p className="font-medium text-foreground">
                      {t("ux.signedInWithProvider", { provider: oauthProvider })}
                    </p>
                    <p className="mt-1 text-muted-foreground">
                      {t("ux.providerAccountInfo", { provider: oauthProvider })}
                    </p>
                  </div>
                </div>
              )}
            </Section>
          </TabsContent>

          {canChangePassword && (
            <TabsContent value="security" className="mt-0">
              <Section title={t("changePassword")}>
                <form onSubmit={handlePasswordSubmit(onPasswordSubmit)} className="space-y-4" noValidate>
                  <FormField
                    id="currentPassword"
                    label={t("currentPassword")}
                    error={passwordErrors.currentPassword?.message}
                    required
                  >
                    <Input
                      type="password"
                      autoComplete="current-password"
                      {...passwordRegister("currentPassword", { required: t("currentPasswordRequired") })}
                    />
                  </FormField>

                  <FormField
                    id="newPassword"
                    label={t("newPassword")}
                    hint={<PasswordRequirements password={newPassword} />}
                    error={passwordErrors.newPassword?.message}
                    required
                  >
                    <Input
                      type="password"
                      autoComplete="new-password"
                      {...passwordRegister("newPassword", {
                        required: t("newPasswordRequired"),
                        validate: (value) => passwordMeetsRules(value) || t("ux.password.invalid"),
                      })}
                    />
                  </FormField>

                  <FormField
                    id="confirmPassword"
                    label={t("confirmNewPassword")}
                    error={passwordErrors.confirmPassword?.message}
                    required
                  >
                    <Input
                      type="password"
                      autoComplete="new-password"
                      {...passwordRegister("confirmPassword", {
                        required: t("confirmPasswordRequired"),
                        validate: (value, values) => value === values.newPassword || t("passwordsDoNotMatch"),
                      })}
                    />
                  </FormField>

                  <Button type="submit" disabled={isChangingPassword}>
                    {isChangingPassword && <Loader2 className="animate-spin" aria-hidden />}
                    {isChangingPassword ? t("updating") : t("updatePassword")}
                  </Button>
                </form>
              </Section>
            </TabsContent>
          )}

          <TabsContent value="ai" className="mt-0">
            <Section title={t("onboarding.ai.title")} description={t("onboarding.ai.description")}>
              <AiKeySettings />
            </Section>
          </TabsContent>

          <TabsContent value="export" className="mt-0">
            <Section title={t("exportYourData")} description={t("exportDataDescription")}>
              <div className="space-y-4">
                <div className="rounded-lg border border-primary/30 bg-primary/5 p-4">
                  <h3 className="mb-1 text-sm font-medium text-foreground">{t("exportAllTransactions")}</h3>
                  <p className="mb-3 text-sm text-muted-foreground">{t("downloadAllTransactions")}</p>
                  <TransactionExport showFilterOptions={true} variant="default" size="md" />
                </div>

                <div className="grid gap-4 sm:grid-cols-2">
                  <div className="rounded-lg border border-border p-4">
                    <h3 className="mb-2 text-sm font-medium text-foreground">{t("supportedFormats")}</h3>
                    <ul className="list-inside list-disc space-y-1 text-sm text-muted-foreground">
                      <li>
                        <strong className="text-foreground">CSV:</strong> {t("csvFormat")}
                      </li>
                      <li>
                        <strong className="text-foreground">Excel:</strong> {t("excelFormat")}
                      </li>
                    </ul>
                  </div>

                  <div className="rounded-lg border border-border p-4">
                    <h3 className="mb-2 text-sm font-medium text-foreground">{t("exportIncludes")}</h3>
                    <ul className="list-inside list-disc space-y-1 text-sm text-muted-foreground">
                      <li>{t("dateTime")}</li>
                      <li>{t("descriptionNotes")}</li>
                      <li>{t("amountCurrency")}</li>
                      <li>{t("transactionType")}</li>
                      <li>{t("categoryInfo")}</li>
                      <li>{t("voiceIndicator")}</li>
                    </ul>
                  </div>
                </div>
              </div>
            </Section>
          </TabsContent>
        </div>
      </Tabs>
    </MainLayout>
  );
};

export default ProfilePage;
