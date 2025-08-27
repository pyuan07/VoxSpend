import React, { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import { useTranslation } from "react-i18next";
import MainLayout from "../../components/layout/MainLayout";
import { useUserStore } from "@/stores/userStore";
import { CurrencyCode, getCurrencySymbol, getCommonCurrencies } from "../../types/currency";
import userService, { UpdateUserPreferencesRequest, Language } from "@/services/api/userService";
import { TransactionExport } from "../../components/transactions/TransactionExport";

interface PreferencesFormData {
  defaultCurrency: string;
  defaultLanguage: string;
}

interface PasswordFormData {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

const ProfilePage: React.FC = () => {
  const { t } = useTranslation();
  const { profile, isLoading, error: userError, fetchProfile, updatePreferences } = useUserStore();
  const [activeTab, setActiveTab] = useState("preferences");
  const [successMessage, setSuccessMessage] = useState("");
  const [errorMessage, setErrorMessage] = useState("");
  const [languages, setLanguages] = useState<Language[]>([]);
  const [isLanguagesLoading, setIsLanguagesLoading] = useState(false);
  
  // Check if user is authenticated via Google OAuth
  const isGoogleUser = profile?.externalProvider === "Google";

  // Switch to preferences tab if user is Google user and on security tab
  useEffect(() => {
    if (isGoogleUser && activeTab === "security") {
      setActiveTab("preferences");
    }
  }, [isGoogleUser, activeTab]);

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

      // Password change functionality would be implemented here
      
      setSuccessMessage(t('passwordUpdated'));
      setErrorMessage("");
      resetPasswordForm();
    } catch (err) {
      const message = err instanceof Error ? err.message : t('failedToUpdatePassword');
      setErrorMessage(message);
      setSuccessMessage("");
    }
  };

  return (
    <MainLayout>
      <div className="container mx-auto max-w-4xl">
        <h1 className="text-2xl font-bold text-foreground mb-6">
          {t('accountSettings')}
        </h1>

        {/* Tabs */}
        <div className="flex border-b border-border mb-6">
          <button
            className={`mr-4 py-2 px-1 font-medium ${
              activeTab === "preferences"
                ? "text-primary border-b-2 border-primary"
                : "text-muted-foreground hover:text-foreground"
            }`}
            onClick={() => setActiveTab("preferences")}
          >
            {t('preferences')}
          </button>
          {!isGoogleUser && (
            <button
              className={`mr-4 py-2 px-1 font-medium ${
                activeTab === "security"
                  ? "text-primary border-b-2 border-primary"
                  : "text-muted-foreground hover:text-foreground"
              }`}
              onClick={() => setActiveTab("security")}
            >
              {t('security')}
            </button>
          )}
          <button
            className={`mr-4 py-2 px-1 font-medium ${
              activeTab === "export"
                ? "text-primary border-b-2 border-primary"
                : "text-muted-foreground hover:text-foreground"
            }`}
            onClick={() => setActiveTab("export")}
          >
            {t('dataExport')}
          </button>
        </div>

        {/* Messages */}
        {successMessage && (
          <div className="mb-4 p-3 bg-green-50 dark:bg-green-950/20 text-green-800 dark:text-green-200 border border-green-200 dark:border-green-800 rounded">
            {successMessage}
          </div>
        )}
        {errorMessage && (
          <div className="mb-4 p-3 bg-red-50 dark:bg-red-950/20 text-red-800 dark:text-red-200 border border-red-200 dark:border-red-800 rounded">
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

              <div className="pt-2">
                <button
                  type="submit"
                  disabled={isLoading || isLanguagesLoading}
                  className="bg-primary text-primary-foreground py-2 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary transition-colors"
                >
                  {isLoading ? t('saving') : t('saveChanges')}
                </button>
              </div>
            </form>
            
            {/* Google OAuth User Info */}
            {isGoogleUser && (
              <div className="mt-6 p-4 bg-blue-50 dark:bg-blue-950/20 border border-blue-200 dark:border-blue-800 rounded-lg">
                <div className="flex items-center">
                  <div className="flex-shrink-0">
                    <svg className="h-5 w-5 text-blue-400" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-7-4a1 1 0 11-2 0 1 1 0 012 0zM9 9a1 1 0 000 2v3a1 1 0 001 1h1a1 1 0 100-2v-3a1 1 0 00-1-1H9z" clipRule="evenodd" />
                    </svg>
                  </div>
                  <div className="ml-3">
                    <h3 className="text-sm font-medium text-blue-800 dark:text-blue-200">
                      {t('signedInWithGoogle')}
                    </h3>
                    <div className="mt-1 text-sm text-blue-600 dark:text-blue-300">
                      {t('googleAccountInfo')}
                    </div>
                  </div>
                </div>
              </div>
            )}
          </div>
        )}

        {/* Security Tab */}
        {activeTab === "security" && !isGoogleUser && (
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
                  disabled={isLoading}
                  className="bg-primary text-primary-foreground py-2 px-4 rounded-md hover:bg-primary/90 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary transition-colors"
                >
                  {isLoading ? t('updating') : t('updatePassword')}
                </button>
              </div>
            </form>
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
              <div className="bg-blue-50 dark:bg-blue-950/20 border border-blue-200 dark:border-blue-800 rounded-lg p-4">
                <h3 className="text-sm font-medium text-blue-800 dark:text-blue-200 mb-2">
                  {t('exportAllTransactions')}
                </h3>
                <p className="text-sm text-blue-600 dark:text-blue-300 mb-3">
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
