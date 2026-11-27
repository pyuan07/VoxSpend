import { create } from "zustand";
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

// The refresh currently in progress, shared by every caller (see refreshTokens)
let refreshInFlight: Promise<boolean> | null = null;

const REFRESH_LOCK_NAME = "voxspend-refresh-token";

// Every tab shares the refresh cookie, and each refresh rotates it. Two tabs refreshing at once (e.g. a browser
// restoring several tabs) would both present the same cookie, which the server treats as theft. The Web Lock makes
// tabs refresh one after another, so a waiting tab sends the cookie the previous tab's response just set.
// Browsers without the Web Locks API fall back to refreshing without the cross-tab lock.
const withCrossTabRefreshLock = <T>(refresh: () => Promise<T>): Promise<T> => {
  const locks = typeof navigator !== "undefined" ? navigator.locks : undefined;
  return locks ? locks.request(REFRESH_LOCK_NAME, refresh) : refresh();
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

export const useTokenStore = create<TokenStore>()((set, get) => ({
  // Initial state (kept in memory only; never persisted to localStorage to protect against XSS)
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

    // Lazy import to avoid a circular dependency at module load time
    void import("./useAuthStore").then(({ useAuthStore }) => {
      useAuthStore.setState(user === undefined ? { isAuthenticated: true } : { user, isAuthenticated: true });
    });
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

  // Refresh tokens using HTTP-only cookie. Single-flight: concurrent callers in this tab share one
  // request, and the cross-tab lock serialises refreshes between tabs, because the server rotates the
  // cookie on every refresh and treats a second use of the old cookie as token theft (revoking every
  // session of the user).
  refreshTokens: (): Promise<boolean> => {
    if (refreshInFlight) return refreshInFlight;

    refreshInFlight = (async () => {
      try {
        const response = await withCrossTabRefreshLock(() => authService.refreshToken());
        get().updateTokens(response.token, response.user);
        return true;
      } catch (error) {
        console.error("Token refresh failed:", error);
        // Lazy import to avoid circular dep
        const { useAuthStore } = await import("./useAuthStore");
        useAuthStore.getState().logout();
        return false;
      } finally {
        refreshInFlight = null;
      }
    })();

    return refreshInFlight;
  },

  // Check authentication status
  checkAuthStatus: async (): Promise<boolean> => {
    const state = get();
    const { token } = state;

    // No in-memory token: try silent refresh via HTTP-only cookie if a session was active
    if (!token) {
      const { useAuthStore } = await import("./useAuthStore");
      if (useAuthStore.getState().isAuthenticated) {
        return state.refreshTokens();
      }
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
}));

// Remove any legacy persisted access token from localStorage
if (typeof window !== "undefined") {
  window.localStorage.removeItem("token-storage");
}
