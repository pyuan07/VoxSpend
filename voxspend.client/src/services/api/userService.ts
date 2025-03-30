import apiClient from "./apiClient";
import { User } from "../../types";

export interface UserProfile extends User {
  isEmailVerified: boolean;
  defaultCurrency: string;
  defaultLanguage: string;
  lastLogin: string;
  createdAt: string;
}

export interface UpdateUserPreferencesRequest {
  defaultCurrency: string;
  defaultLanguage: string;
}

export interface Language {
  code: string;
  name: string;
}

const userService = {
  /**
   * Get current user profile
   */
  getUserProfile: async (): Promise<UserProfile> => {
    const response = await apiClient.get<UserProfile>("/user/profile");
    return response.data;
  },

  /**
   * Update user preferences
   */
  updateUserPreferences: async (
    preferences: UpdateUserPreferencesRequest
  ): Promise<void> => {
    await apiClient.put("/user/preferences", preferences);
  },

  /**
   * Get supported languages from the API
   */
  getSupportedLanguages: async (): Promise<Language[]> => {
    const response = await apiClient.get<Language[]>("/user/languages");
    return response.data;
  }
};

export default userService;
