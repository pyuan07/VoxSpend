import { create } from "zustand";
import { persist } from "zustand/middleware";
import authService from "../services/api/authService";
import apiClient from "../services/api/apiClient";
import { User } from "../types";

// Token utilities
const checkTokenExpired = (token: string): boolean => {
  try {
    const payload = JSON.parse(atob(token.split('.')[1]));
    const currentTime = Math.floor(Date.now() / 1000);
    return payload.exp < currentTime;
  } catch {
    return true;
  }
};

const getTokenExpiryTime = (token: string): number | null => {
  try {
    const payload = JSON.parse(atob(token.split('.')[1]));
    return payload.exp * 1000; // Convert to milliseconds
  } catch {
    return null;
  }
};

interface TokenStore {
  // State
  token: string | null;
  tokenExpiryTimer: NodeJS.Timeout | null;

  // Actions
  updateTokens: (token: string, user?: User) => void;
  setTokenExpiryTimer: (token: string) => void;
  clearTokenExpiryTimer: () => void;
  refreshTokens: () => Promise<boolean>;
  checkAuthStatus: () => Promise<boolean>;

  // Getters
  getToken: () => string | null;
  isTokenExpired: () => boolean;
}

export const useTokenStore = create<TokenStore>()(
  persist(
    (set, get) => ({
      // Initial state
      token: null,
      tokenExpiryTimer: null,

      // Getters
      getToken: () => get().token,
      isTokenExpired: () => {
        const token = get().token;
        return !token || checkTokenExpired(token);
      },

      // Update tokens and manage expiry
      updateTokens: (token: string, user?: User) => {
        const state = get();

        // Update axios headers
        apiClient.defaults.headers.common["Authorization"] = `Bearer ${token}`;

        // Set auto-refresh timer
        state.setTokenExpiryTimer(token);

        set({ token });

        // Update auth store state if user provided
        if (user !== undefined) {
          // Lazy import to avoid circular dep at module load time
          import("./useAuthStore").then(({ useAuthStore }) => {
            useAuthStore.setState({
              user,
              isAuthenticated: true,
            });
          });
        } else {
          import("./useAuthStore").then(({ useAuthStore }) => {
            useAuthStore.setState({ isAuthenticated: true });
          });
        }
      },

      // Set token expiry timer for auto-refresh (2 minutes before expiry)
      setTokenExpiryTimer: (token: string) => {
        const state = get();
        state.clearTokenExpiryTimer();

        const expiryTime = getTokenExpiryTime(token);
        if (!expiryTime) return;

        // Refresh 2 minutes before expiry
        const refreshTime = expiryTime - Date.now() - 2 * 60 * 1000;

        if (refreshTime > 0) {
          const timer = setTimeout(() => {
            get().refreshTokens();
          }, refreshTime);

          set({ tokenExpiryTimer: timer });
        }
      },

      // Clear token expiry timer
      clearTokenExpiryTimer: () => {
        const { tokenExpiryTimer } = get();
        if (tokenExpiryTimer) {
          clearTimeout(tokenExpiryTimer);
          set({ tokenExpiryTimer: null });
        }
      },

      // Refresh tokens using HTTP-only cookie
      refreshTokens: async (): Promise<boolean> => {
        try {
          const response = await authService.refreshToken();
          get().updateTokens(response.token, response.user);
          return true;
        } catch (error) {
          console.error("Token refresh failed:", error);
          // Lazy import to avoid circular dep
          const { useAuthStore } = await import("./useAuthStore");
          useAuthStore.getState().logout();
          return false;
        }
      },

      // Check authentication status
      checkAuthStatus: async (): Promise<boolean> => {
        const state = get();
        const { token } = state;

        // No token available
        if (!token) {
          const { useAuthStore } = await import("./useAuthStore");
          useAuthStore.getState().logout(false);
          return false;
        }

        // Token is expired, try to refresh
        if (state.isTokenExpired()) {
          return state.refreshTokens();
        }

        // Token seems valid, verify with server
        try {
          const isValid = await authService.validateToken();
          if (!isValid) {
            return state.refreshTokens();
          }

          // Set up expiry timer if not already set
          if (!state.tokenExpiryTimer) {
            state.setTokenExpiryTimer(token);
          }

          const { useAuthStore } = await import("./useAuthStore");
          useAuthStore.setState({ isAuthenticated: true });
          return true;
        } catch {
          return state.refreshTokens();
        }
      },
    }),
    {
      name: "token-storage",
      partialize: (state) => ({
        token: state.token,
        // Don't persist tokenExpiryTimer — timers cannot be serialized
      }),
      onRehydrateStorage: () => (state) => {
        if (state?.token) {
          // Restore axios header on rehydration
          apiClient.defaults.headers.common["Authorization"] = `Bearer ${state.token}`;

          // Check auth status in the background
          setTimeout(() => {
            state.checkAuthStatus();
          }, 100);
        }
      },
    }
  )
);

// Initialize store on import
const tokenStore = useTokenStore.getState();
if (tokenStore.token) {
  apiClient.defaults.headers.common["Authorization"] = `Bearer ${tokenStore.token}`;
  tokenStore.checkAuthStatus();
}
