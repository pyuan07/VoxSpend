import { create } from "zustand";
import { persist } from "zustand/middleware";
import userService, { UserProfile, UpdateUserPreferencesRequest } from "../services/api/userService";

interface UserState {
  profile: UserProfile | null;
  isLoading: boolean;
  error: string | null;
  /** True once the profile was loaded from the API in this page session (the persisted copy may be stale or another user's) */
  sessionLoaded: boolean;
}

interface UserStore extends UserState {
  fetchProfile: () => Promise<void>;
  /** Loads the profile once per page session; never throws */
  ensureProfile: () => Promise<void>;
  completeOnboarding: () => Promise<void>;
  updatePreferences: (preferences: UpdateUserPreferencesRequest) => Promise<void>;
  clearError: () => void;
  resetState: () => void;
}

export const useUserStore = create<UserStore>()(
  persist(
    (set, get) => ({
      profile: null,
      isLoading: false,
      error: null,
      sessionLoaded: false,

      fetchProfile: async () => {
        set({ isLoading: true, error: null });
        try {
          const profile = await userService.getUserProfile();
          set({
            profile,
            isLoading: false,
            sessionLoaded: true,
          });
        } catch (error: unknown) {
          const errorMessage = error instanceof Error ? error.message : "Failed to fetch user profile";
          set({ isLoading: false, error: errorMessage });
          throw error;
        }
      },

      ensureProfile: async () => {
        if (get().sessionLoaded) return;
        try {
          await get().fetchProfile();
        } catch {
          // Don't block the app when the profile can't be loaded; pages show their own errors
          set({ sessionLoaded: true });
        }
      },

      completeOnboarding: async () => {
        await userService.completeOnboarding();
        set((state) => ({
          profile: state.profile ? { ...state.profile, onboardingCompleted: true } : null,
        }));
      },

      updatePreferences: async (preferences) => {
        set({ isLoading: true, error: null });
        try {
          await userService.updateUserPreferences(preferences);
          
          set((state) => ({
            profile: state.profile 
              ? {
                  ...state.profile,
                  defaultCurrency: preferences.defaultCurrency,
                  defaultLanguage: preferences.defaultLanguage,
                  ...(preferences.voiceLanguage !== undefined
                    ? { voiceLanguage: preferences.voiceLanguage === "auto" ? null : preferences.voiceLanguage }
                    : {}),
                }
              : null,
            isLoading: false,
          }));
        } catch (error: unknown) {
          const errorMessage = error instanceof Error ? error.message : "Failed to update preferences";
          set({ isLoading: false, error: errorMessage });
          throw error;
        }
      },

      clearError: () => set({ error: null }),
      
      resetState: () => {
        try {
          localStorage.removeItem("onboarding-step");
          localStorage.removeItem("onboarding-step-v2");
        } catch {
          // ignore storage errors
        }
        set({ profile: null, isLoading: false, error: null, sessionLoaded: false });
      },
    }),
    {
      name: "user-storage",
      partialize: (state) => ({
        profile: state.profile,
      }),
    }
  )
); 