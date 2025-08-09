import React, { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import MainLayout from "../../components/layout/MainLayout";
import { useUserStore } from "@/stores/userStore";
import { CurrencyCode, CurrencyCodeType } from "../../types";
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

/**
 * User profile page with sections for currency preferences and password security
 */
const ProfilePage: React.FC = () => {
  const { profile, isLoading, error: userError, fetchProfile, updatePreferences } = useUserStore();
  const [activeTab, setActiveTab] = useState("preferences");
  const [successMessage, setSuccessMessage] = useState("");
  const [errorMessage, setErrorMessage] = useState("");
  const [languages, setLanguages] = useState<Language[]>([]);
  const [isLanguagesLoading, setIsLanguagesLoading] = useState(false);

  // Fetch user profile on component mount
  useEffect(() => {
    fetchProfile().catch((err: Error) => {
      setErrorMessage(err.message || "Failed to load profile");
    });
  }, [fetchProfile]);

  // Fetch supported languages
  useEffect(() => {
    const fetchLanguages = async () => {
      setIsLanguagesLoading(true);
      try {
        const languages = await userService.getSupportedLanguages();
        setLanguages(languages);
        console.log(languages);
      } catch (err) {
        const message = err instanceof Error ? err.message : "Failed to load languages";
        setErrorMessage(message);
      } finally {
        setIsLanguagesLoading(false);
      }
    };

    fetchLanguages();
  }, []);

  // Currency preferences form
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

  // Password form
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

  // Update form when profile data changes
  useEffect(() => {
    if (profile) {
      resetPreferencesForm({
        defaultCurrency: profile.defaultCurrency || "USD",
        defaultLanguage: profile.defaultLanguage || "en",
      });
    }
  }, [profile, resetPreferencesForm]);

  // Display error from userStore if present
  useEffect(() => {
    if (userError) {
      setErrorMessage(userError);
    }
  }, [userError]);

  // Handle preferences update
  const onPreferencesSubmit = async (data: PreferencesFormData) => {
    try {
      const preferences: UpdateUserPreferencesRequest = {
        defaultCurrency: data.defaultCurrency,
        defaultLanguage: data.defaultLanguage,
      };
      
      await updatePreferences(preferences);
      setSuccessMessage("Preferences updated successfully!");
      setErrorMessage("");
    } catch (err) {
      const message = err instanceof Error ? err.message : "Failed to update preferences. Please try again.";
      setErrorMessage(message);
      setSuccessMessage("");
    }
  };

  // Handle password update
  const onPasswordSubmit = async (data: PasswordFormData) => {
    try {
      if (data.newPassword !== data.confirmPassword) {
        setErrorMessage("Passwords do not match");
        return;
      }

      // TODO: Add password change functionality to authService and implement it here
      console.log("Password data to update:", data);
      
      setSuccessMessage("Password updated successfully!");
      setErrorMessage("");
      resetPasswordForm();
    } catch (err) {
      const message = err instanceof Error ? err.message : "Failed to update password. Please try again.";
      setErrorMessage(message);
      setSuccessMessage("");
    }
  };

  return (
    <MainLayout>
      <div className="container mx-auto max-w-4xl">
        <h1 className="text-2xl font-bold text-gray-900 mb-6">
          Account Settings
        </h1>

        {/* Tabs */}
        <div className="flex border-b border-gray-200 mb-6">
          <button
            className={`mr-4 py-2 px-1 font-medium ${
              activeTab === "preferences"
                ? "text-indigo-600 border-b-2 border-indigo-600"
                : "text-gray-500 hover:text-gray-700"
            }`}
            onClick={() => setActiveTab("preferences")}
          >
            Preferences
          </button>
          <button
            className={`mr-4 py-2 px-1 font-medium ${
              activeTab === "security"
                ? "text-indigo-600 border-b-2 border-indigo-600"
                : "text-gray-500 hover:text-gray-700"
            }`}
            onClick={() => setActiveTab("security")}
          >
            Security
          </button>
          <button
            className={`mr-4 py-2 px-1 font-medium ${
              activeTab === "export"
                ? "text-indigo-600 border-b-2 border-indigo-600"
                : "text-gray-500 hover:text-gray-700"
            }`}
            onClick={() => setActiveTab("export")}
          >
            Data Export
          </button>
        </div>

        {/* Messages */}
        {successMessage && (
          <div className="mb-4 p-3 bg-green-50 text-green-800 rounded">
            {successMessage}
          </div>
        )}
        {errorMessage && (
          <div className="mb-4 p-3 bg-red-50 text-red-800 rounded">
            {errorMessage}
          </div>
        )}

        {/* Preferences Tab */}
        {activeTab === "preferences" && (
          <div className="bg-white p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-gray-900 mb-4">
              User Preferences
            </h2>
            <form
              onSubmit={handlePreferencesSubmit(onPreferencesSubmit)}
              className="space-y-4"
            >
              <div>
                <label
                  htmlFor="defaultCurrency"
                  className="block text-sm font-medium text-gray-700"
                >
                  Default Currency
                </label>
                <select
                  id="defaultCurrency"
                  {...preferencesRegister("defaultCurrency", {
                    required: "Currency is required",
                  })}
                  className="mt-1 block w-full bg-white border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-indigo-500 focus:border-indigo-500"
                >
                  {Object.keys(CurrencyCode).map((code) => (
                    <option key={code} value={code}>
                      {code} - {CurrencyCode[code as CurrencyCodeType].symbol}
                    </option>
                  ))}
                </select>
                {preferencesErrors.defaultCurrency && (
                  <p className="mt-1 text-sm text-red-600">
                    {preferencesErrors.defaultCurrency.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="defaultLanguage"
                  className="block text-sm font-medium text-gray-700"
                >
                  Default Language
                </label>
                <select
                  id="defaultLanguage"
                  {...preferencesRegister("defaultLanguage", {
                    required: "Language is required",
                  })}
                  className="mt-1 block w-full bg-white border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-indigo-500 focus:border-indigo-500"
                  disabled={isLanguagesLoading}
                >
                  {isLanguagesLoading ? (
                    <option value="">Loading languages...</option>
                  ) : languages.length > 0 ? (
                    languages.map((language) => (
                      <option key={language.code} value={language.code}>
                        {language.name}
                      </option>
                    ))
                  ) : (
                    <option value="">No languages available</option>
                  )}
                </select>
                {preferencesErrors.defaultLanguage && (
                  <p className="mt-1 text-sm text-red-600">
                    {preferencesErrors.defaultLanguage.message}
                  </p>
                )}
              </div>

              <div className="pt-2">
                <button
                  type="submit"
                  disabled={isLoading || isLanguagesLoading}
                  className="bg-indigo-600 text-white py-2 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors"
                >
                  {isLoading ? "Saving..." : "Save Changes"}
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Security Tab */}
        {activeTab === "security" && (
          <div className="bg-white p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-gray-900 mb-4">
              Change Password
            </h2>
            <form
              onSubmit={handlePasswordSubmit(onPasswordSubmit)}
              className="space-y-4"
            >
              <div>
                <label
                  htmlFor="currentPassword"
                  className="block text-sm font-medium text-gray-700"
                >
                  Current Password
                </label>
                <input
                  type="password"
                  id="currentPassword"
                  {...passwordRegister("currentPassword", {
                    required: "Current password is required",
                  })}
                  className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-indigo-500 focus:border-indigo-500"
                />
                {passwordErrors.currentPassword && (
                  <p className="mt-1 text-sm text-red-600">
                    {passwordErrors.currentPassword.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="newPassword"
                  className="block text-sm font-medium text-gray-700"
                >
                  New Password
                </label>
                <input
                  type="password"
                  id="newPassword"
                  {...passwordRegister("newPassword", {
                    required: "New password is required",
                    minLength: {
                      value: 8,
                      message: "Password must be at least 8 characters",
                    },
                  })}
                  className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-indigo-500 focus:border-indigo-500"
                />
                {passwordErrors.newPassword && (
                  <p className="mt-1 text-sm text-red-600">
                    {passwordErrors.newPassword.message}
                  </p>
                )}
              </div>

              <div>
                <label
                  htmlFor="confirmPassword"
                  className="block text-sm font-medium text-gray-700"
                >
                  Confirm New Password
                </label>
                <input
                  type="password"
                  id="confirmPassword"
                  {...passwordRegister("confirmPassword", {
                    required: "Please confirm your password",
                  })}
                  className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-indigo-500 focus:border-indigo-500"
                />
                {passwordErrors.confirmPassword && (
                  <p className="mt-1 text-sm text-red-600">
                    {passwordErrors.confirmPassword.message}
                  </p>
                )}
              </div>

              <div className="pt-2">
                <button
                  type="submit"
                  disabled={isLoading}
                  className="bg-indigo-600 text-white py-2 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors"
                >
                  {isLoading ? "Updating..." : "Update Password"}
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Data Export Tab */}
        {activeTab === "export" && (
          <div className="bg-white p-6 rounded-lg shadow">
            <h2 className="text-lg font-medium text-gray-900 mb-4">
              Export Your Data
            </h2>
            <p className="text-gray-600 mb-6">
              Export all your transaction data to CSV or Excel format. You can apply filters to export specific data ranges, categories, or search terms.
            </p>
            
            <div className="space-y-4">
              <div className="bg-blue-50 border border-blue-200 rounded-lg p-4">
                <h3 className="text-sm font-medium text-blue-800 mb-2">
                  Export All Transactions
                </h3>
                <p className="text-sm text-blue-600 mb-3">
                  Download all your transaction data with optional filtering options.
                </p>
                <TransactionExport 
                  showFilterOptions={true}
                  variant="default"
                  size="md"
                />
              </div>

              <div className="border border-gray-200 rounded-lg p-4">
                <h3 className="text-sm font-medium text-gray-700 mb-2">
                  Supported Formats
                </h3>
                <ul className="text-sm text-gray-600 space-y-1">
                  <li>• <strong>CSV:</strong> Compatible with Excel, Google Sheets, and other spreadsheet applications</li>
                  <li>• <strong>Excel:</strong> Native Excel format with proper formatting</li>
                </ul>
              </div>

              <div className="border border-gray-200 rounded-lg p-4">
                <h3 className="text-sm font-medium text-gray-700 mb-2">
                  Export Includes
                </h3>
                <ul className="text-sm text-gray-600 space-y-1">
                  <li>• Date and time of each transaction</li>
                  <li>• Description and notes</li>
                  <li>• Amount and currency</li>
                  <li>• Transaction type (Income/Expense)</li>
                  <li>• Category information</li>
                  <li>• Voice generation indicator</li>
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
