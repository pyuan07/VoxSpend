import React, { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import { useTranslation } from "react-i18next";
import MainLayout from "../../components/layout/MainLayout";
import { useUserStore } from "@/stores/userStore";
import { CurrencyCode, getCurrencySymbol, getCommonCurrencies } from "../../types/currency";
import userService, { UpdateUserPreferencesRequest, Language } from "@/services/api/userService";
import { TransactionExport } from "../../components/transactions/TransactionExport";
import { PageHeader } from "@/components/ui/page-header";
import { AiKeySettings } from "@/components/settings/AiKeySettings";
import { VOICE_LANGUAGES } from "@/lib/voiceLanguages";
import { useNavigate } from "react-router-dom";
import authService from "@/services/api/authService";
import { useAuthStore } from "@/stores/useAuthStore";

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

const ProfilePage: React.FC = () => {
  const { t } = useTranslation();
  const { profile, isLoading, error: userError, fetchProfile, updatePreferences } = useUserStore();
  const navigate = useNavigate();
  const [activeTab, setActiveTabState] = useState("preferences");
  const [isChangingPassword, setIsChangingPassword] = useState(false);
  const [successMessage, setSuccessMessage] = useState("");
  const [errorMessage, setErrorMessage] = useState("");
  const [languages, setLanguages] = useState<Language[]>([]);
  const [isLanguagesLoading, setIsLanguagesLoading] = useState(false);

  // A message belongs to the tab it came from; don't carry it over to another tab.
  const setActiveTab = (tab: string) => {
    setActiveTabState(tab);
    setSuccessMessage("");
    setErrorMessage("");
  };
  
  // Password change needs a current password, which OAuth-only accounts don't have.
  // Default to showing it while the profile loads (hasPassword undefined).
  const canChangePassword = profile?.hasPassword !== false;
  const hasGoogleLinked = profile?.linkedProviders?.includes("Google") ?? false;

  // Leave the security tab if this account has no password
  useEffect(() => {
    if (!canChangePassword && activeTab === "security") {
      setActiveTab("preferences");
    }
  }, [canChangePassword, activeTab]);

  useEffect(() => {
    fetchProfile().catch((err: Error) => {
      setErrorMessage(err.message || "Failed to load profile");
    });
  }, [fetchProfile]);

  useEffect(() => {
    const fetchLanguages = async () => {
      setIsLanguagesLoading(true);
      try {
        const languages = await userService.getSupportedLanguages();
        setLanguages(languages);
      } catch (err) {
        const message = err instanceof Error ? err.message : "Failed to load languages";
        setErrorMessage(message);
      } finally {
        setIsLanguagesLoading(false);
      }
    };

    fetchLanguages();
  }, []);

  const {
    register: preferencesRegister,
    handleSubmit: handlePreferencesSubmit,
    formState: { errors: preferencesErrors },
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
    formState: { errors: passwordErrors },
    reset: resetPasswordForm,
  } = useForm<PasswordFormData>({
    defaultValues: {
      currentPassword: "",
      newPassword: "",
      confirmPassword: "",
    },
  });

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

  const onPreferencesSubmit = async (data: PreferencesFormData) => {
    try {
      const preferences: UpdateUserPreferencesRequest = {
        defaultCurrency: data.defaultCurrency,
        defaultLanguage: data.defaultLanguage,
        voiceLanguage: data.voiceLanguage,
      };
      
      await updatePreferences(preferences);
      setSuccessMessage(t('preferencesUpdated'));
      setErrorMessage("");
    } catch (err) {
      const message = err instanceof Error ? err.message : t('failedToUpdatePreferences');
      setErrorMessage(message);
      setSuccessMessage("");
    }
  };

  const onPasswordSubmit = async (data: PasswordFormData) => {
    try {
      if (data.newPassword !== data.confirmPassword) {
        setErrorMessage(t('passwordsDoNotMatch'));
        return;
      }

      setIsChangingPassword(true);
      setErrorMessage("");
      await authService.changePassword(data);
      resetPasswordForm();
      // The server revokes every session on a password change, so sign in again with the new password.
      // Sign out only once the login page is showing: signing out here would let ProtectedRoute
      // redirect to /login itself, without the message.
      navigate("/login", { replace: true, state: { message: t('passwordUpdatedSignIn') } });
      setTimeout(() => useAuthStore.getState().logout(false), 0);
    } catch (err) {
      const message = err instanceof Error && err.message ? err.message : t('failedToUpdatePassword');
      setErrorMessage(message);
      setSuccessMessage("");
    } finally {
      setIsChangingPassword(false);
    }
  };

  return (
    <MainLayout>
      <div className="max-w-4xl">
        <PageHeader title={t('accountSettings')} />

        {/* Tabs */}
        <div role="tablist" aria-label={t('accountSettings')} className="-mx-4 mb-6 flex overflow-x-auto border-b border-border px-4 sm:mx-0 sm:px-0">
          <button
            className={`mr-4 shrink-0 whitespace-nowrap py-2 px-1 font-medium ${
              activeTab === "preferences"
                ? "text-primary border-b-2 border-primary"
                : "text-muted-foreground hover:text-foreground"
            }`}
            type="button"
            role="tab"
            aria-selected={activeTab === "preferences"}
            onClick={() => setActiveTab("preferences")}
          >
            {t('preferences')}
          </button>
          {canChangePassword && (
            <button
              className={`mr-4 shrink-0 whitespace-nowrap py-2 px-1 font-medium ${
                activeTab === "security"
                  ? "text-primary border-b-2 border-primary"
                  : "text-muted-foreground hover:text-foreground"
              }`}
              type="button"
              role="tab"
              aria-selected={activeTab === "security"}
              onClick={() => setActiveTab("security")}
            >
              {t('security')}
            </button>
          )}
          <button
            className={`mr-4 shrink-0 whitespace-nowrap py-2 px-1 font-medium ${
              activeTab === "ai"
                ? "text-primary border-b-2 border-primary"
                : "text-muted-foreground hover:text-foreground"
            }`}
            type="button"
            role="tab"
            aria-selected={activeTab === "ai"}
            onClick={() => setActiveTab("ai")}
          >
            {t('onboarding.ai.settingsTab')}
          </button>
          <button
            className={`mr-4 shrink-0 whitespace-nowrap py-2 px-1 font-medium ${
              activeTab === "export"
                ? "text-primary border-b-2 border-primary"
                : "text-muted-foreground hover:text-foreground"
            }`}
            type="button"
            role="tab"
            aria-selected={activeTab === "export"}
            onClick={() => setActiveTab("export")}
          >
            {t('dataExport')}
          </button>
        </div>

        {/* Messages */}
        {successMessage && (
          <div role="status" className="mb-4 p-3 bg-success/10 text-success border border-success/30 rounded">
            {successMessage}
          </div>
        )}
        {errorMessage && (
          <div role="alert" className="mb-4 p-3 bg-destructive/10 text-destructive border border-destructive/30 rounded">
            {errorMessage}
          </div>
        )}

        {/* Preferences Tab */}
        {activeTab === "preferences" && (
          <div className="bg-card border border-border p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-foreground mb-4">
              {t('userPreferences')}
            </h2>
            <form
              onSubmit={handlePreferencesSubmit(onPreferencesSubmit)}
              className="space-y-4"
            >
              <div>
                <label
                  htmlFor="defaultCurrency"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('defaultCurrency')}
                </label>
                <select
                  id="defaultCurrency"
                  {...preferencesRegister("defaultCurrency", {
                    required: t('currencyRequired'),
                  })}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                >
                  {getCommonCurrencies().map((code) => (
                    <option key={code} value={code}>
                      {code} - {getCurrencySymbol(code as CurrencyCode)}
                    </option>
                  ))}
                </select>
                {preferencesErrors.defaultCurrency && (
                  <p className="mt-1 text-sm text-destructive">
                    {preferencesErrors.defaultCurrency.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="defaultLanguage"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('defaultLanguage')}
                </label>
                <select
                  id="defaultLanguage"
                  {...preferencesRegister("defaultLanguage", {
                    required: t('languageRequired'),
                  })}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                  disabled={isLanguagesLoading}
                >
                  {isLanguagesLoading ? (
                    <option value="">{t('loadingLanguages')}</option>
                  ) : languages.length > 0 ? (
                    languages.map((language) => (
                      <option key={language.code} value={language.code}>
                        {language.name}
                      </option>
                    ))
                  ) : (
                    <option value="">{t('noLanguagesAvailable')}</option>
                  )}
                </select>
                {preferencesErrors.defaultLanguage && (
                  <p className="mt-1 text-sm text-destructive">
                    {preferencesErrors.defaultLanguage.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="voiceLanguage"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('onboarding.voice.settingsLabel')}
                </label>
                <select
                  id="voiceLanguage"
                  {...preferencesRegister("voiceLanguage")}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                >
                  <option value="auto">{t('onboarding.voice.serverDefault')}</option>
                  {VOICE_LANGUAGES.map((code) => (
                    <option key={code} value={code}>
                      {t(`onboarding.voice.languages.${code}`)}
                    </option>
                  ))}
                </select>
              </div>

              <div className="pt-2">
                <button
                  type="submit"
                  disabled={isLoading || isLanguagesLoading}
                  className="bg-primary text-primary-foreground py-2 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary transition-colors disabled:opacity-50"
                >
                  {isLoading ? t('saving') : t('saveChanges')}
                </button>
              </div>
            </form>
            
            {/* Google OAuth User Info */}
            {hasGoogleLinked && !canChangePassword && (
              <div className="mt-6 p-4 bg-primary/10 border border-primary/30 rounded-lg">
                <div className="flex items-center">
                  <div className="flex-shrink-0">
                    <svg className="h-5 w-5 text-primary" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-7-4a1 1 0 11-2 0 1 1 0 012 0zM9 9a1 1 0 000 2v3a1 1 0 001 1h1a1 1 0 100-2v-3a1 1 0 00-1-1H9z" clipRule="evenodd" />
                    </svg>
                  </div>
                  <div className="ml-3">
                    <h3 className="text-sm font-medium text-primary">
                      {t('signedInWithGoogle')}
                    </h3>
                    <div className="mt-1 text-sm text-primary">
                      {t('googleAccountInfo')}
                    </div>
                  </div>
                </div>
              </div>
            )}
          </div>
        )}

        {/* Security Tab */}
        {activeTab === "security" && canChangePassword && (
          <div className="bg-card border border-border p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-foreground mb-4">
              {t('changePassword')}
            </h2>
            <form
              onSubmit={handlePasswordSubmit(onPasswordSubmit)}
              className="space-y-4"
            >
              <div>
                <label
                  htmlFor="currentPassword"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('currentPassword')}
                </label>
                <input
                  type="password"
                  id="currentPassword"
                  {...passwordRegister("currentPassword", {
                    required: t('currentPasswordRequired'),
                  })}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                />
                {passwordErrors.currentPassword && (
                  <p className="mt-1 text-sm text-destructive">
                    {passwordErrors.currentPassword.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="newPassword"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('newPassword')}
                </label>
                <input
                  type="password"
                  id="newPassword"
                  {...passwordRegister("newPassword", {
                    required: t('newPasswordRequired'),
                    minLength: {
                      value: 8,
                      message: t('passwordMinLength'),
                    },
                  })}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                />
                {passwordErrors.newPassword && (
                  <p className="mt-1 text-sm text-destructive">
                    {passwordErrors.newPassword.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="confirmPassword"
                  className="block text-sm font-medium text-foreground"
                >
                  {t('confirmNewPassword')}
                </label>
                <input
                  type="password"
                  id="confirmPassword"
                  {...passwordRegister("confirmPassword", {
                    required: t('confirmPasswordRequired'),
                  })}
                  className="mt-1 block w-full bg-background border border-border rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-2 focus:ring-primary focus:border-primary text-foreground"
                />
                {passwordErrors.confirmPassword && (
                  <p className="mt-1 text-sm text-destructive">
                    {passwordErrors.confirmPassword.message}
                  </p>
                )}
              </div>

              <div className="pt-2">
                <button
                  type="submit"
                  disabled={isChangingPassword}
                  className="bg-primary text-primary-foreground py-2 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary transition-colors disabled:opacity-50"
                >
                  {isChangingPassword ? t('updating') : t('updatePassword')}
                </button>
              </div>
            </form>
          </div>
        )}

        {/* AI Tab: the user's own API keys */}
        {activeTab === "ai" && (
          <div className="bg-card border border-border p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-foreground mb-2">
              {t('onboarding.ai.title')}
            </h2>
            <p className="text-sm text-muted-foreground mb-4">{t('onboarding.ai.description')}</p>
            <AiKeySettings />
          </div>
        )}

        {/* Data Export Tab */}
        {activeTab === "export" && (
          <div className="bg-card border border-border p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-foreground mb-4">
              {t('exportYourData')}
            </h2>
            <p className="text-muted-foreground mb-6">
              {t('exportDataDescription')}
            </p>
            
            <div className="space-y-4">
              <div className="bg-primary/10 border border-primary/30 rounded-lg p-4">
                <h3 className="text-sm font-medium text-primary mb-2">
                  {t('exportAllTransactions')}
                </h3>
                <p className="text-sm text-primary mb-3">
                  {t('downloadAllTransactions')}
                </p>
                <TransactionExport 
                  showFilterOptions={true}
                  variant="default"
                  size="md"
                />
              </div>

              <div className="border border-border rounded-lg p-4">
                <h3 className="text-sm font-medium text-foreground mb-2">
                  {t('supportedFormats')}
                </h3>
                <ul className="text-sm text-muted-foreground space-y-1">
                  <li>• <strong>CSV:</strong> {t('csvFormat')}</li>
                  <li>• <strong>Excel:</strong> {t('excelFormat')}</li>
                </ul>
              </div>

              <div className="border border-border rounded-lg p-4">
                <h3 className="text-sm font-medium text-foreground mb-2">
                  {t('exportIncludes')}
                </h3>
                <ul className="text-sm text-muted-foreground space-y-1">
                  <li>• {t('dateTime')}</li>
                  <li>• {t('descriptionNotes')}</li>
                  <li>• {t('amountCurrency')}</li>
                  <li>• {t('transactionType')}</li>
                  <li>• {t('categoryInfo')}</li>
                  <li>• {t('voiceIndicator')}</li>
                </ul>
              </div>
            </div>
          </div>
        )}
      </div>
    </MainLayout>
  );
};

export default ProfilePage;
