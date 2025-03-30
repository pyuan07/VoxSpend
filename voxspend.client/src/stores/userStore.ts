import { create } from "zustand";
import { persist } from "zustand/middleware";
import userService, { UserProfile, UpdateUserPreferencesRequest } from "../services/api/userService";

interface UserState {
  profile: UserProfile | null;
  isLoading: boolean;
  error: string | null;
}

interface UserStore extends UserState {
  fetchProfile: () => Promise<void>;
  updatePreferences: (preferences: UpdateUserPreferencesRequest) => Promise<void>;
  clearError: () => void;
  resetState: () => void;
}

export const useUserStore = create<UserStore>()(
  persist(
    (set) => ({
      profile: null,
      isLoading: false,
      error: null,

      fetchProfile: async () => {
        set({ isLoading: true, error: null });
        try {
          const profile = await userService.getUserProfile();
          set({
            profile,
            isLoading: false,
          });
        } catch (error: unknown) {
          const errorMessage = error instanceof Error ? error.message : "Failed to fetch user profile";
          set({ isLoading: false, error: errorMessage });
          throw error;
        }
      },

      updatePreferences: async (preferences) => {
        set({ isLoading: true, error: null });
        try {
          await userService.updateUserPreferences(preferences);
          
          set((state) => ({
            profile: state.profile 
              ? { ...state.profile, defaultCurrency: preferences.defaultCurrency, defaultLanguage: preferences.defaultLanguage }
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
      
      resetState: () => set({ profile: null, isLoading: false, error: null }),
    }),
    {
      name: "user-storage",
      partialize: (state) => ({
        profile: state.profile,
      }),
    }
  )
); 