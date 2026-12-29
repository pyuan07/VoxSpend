import apiClient from "./apiClient";
import { User } from "../../types";

export interface UserProfile extends User {
  isEmailVerified: boolean;
  defaultCurrency: string;
  defaultLanguage: string;
  /** Voice recognition language ("cn", "tw", "en"); null = server default */
  voiceLanguage?: string | null;
  /** False until the user finishes or skips first-run onboarding */
  onboardingCompleted?: boolean;
  /** A temporary "Try the demo" account */
  isDemo?: boolean;
  lastLogin: string;
  createdAt: string;
}

export interface UpdateUserPreferencesRequest {
  defaultCurrency: string;
  defaultLanguage: string;
  /** "cn" | "tw" | "en", or "auto" for the server default; omit to leave unchanged */
  voiceLanguage?: string;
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
   * Mark first-run onboarding as done (or skipped)
   */
  completeOnboarding: async (): Promise<void> => {
    await apiClient.post("/user/onboarding/complete");
  },
};

export default userService;
