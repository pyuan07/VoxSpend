import { create } from "zustand";
import authService from "../services/api/authService";
import apiClient from "../services/api/apiClient";
import { User } from "../types";
import { getErrorStatus } from "@/lib/errors";

// Token utilities (JWT uses Base64URL without padding)
const decodeJwtPayload = (token: string): { exp?: unknown } | null => {
  try {
    const part = token.split(".")[1];
    if (!part) return null;
    const base64 = part.replace(/-/g, "+").replace(/_/g, "/");
    const padLength = (4 - (base64.length % 4)) % 4;
    const padded = base64 + "=".repeat(padLength);
    return JSON.parse(atob(padded)) as { exp?: unknown };
  } catch {
    return null;
  }
};

const checkTokenExpired = (token: string): boolean => {
  const payload = decodeJwtPayload(token);
  if (!payload || typeof payload.exp !== "number") return true;
  const currentTime = Math.floor(Date.now() / 1000);
  return payload.exp < currentTime;
};

const getTokenExpiryTime = (token: string): number | null => {
  const payload = decodeJwtPayload(token);
  if (!payload || typeof payload.exp !== "number") return null;
  return payload.exp * 1000; // Convert to milliseconds
};

// The refresh currently in progress, shared by every caller (see refreshTokens)
let refreshInFlight: Promise<boolean> | null = null;
// Monotonic epoch bumped on logout so an in-flight refresh cannot log a user back in after sign-out.
let sessionEpoch = 0;

export function bumpSessionEpoch(): void {
  sessionEpoch += 1;
}

const REFRESH_LOCK_NAME = "voxspend-refresh-token";

// 409 means another request rotated the same cookie a moment earlier (the server's grace-period race) and the
// browser now holds its replacement: try once more with that instead of signing the user out.
const refreshOnce = async () => {
  try {
    return await authService.refreshToken();
  } catch (error) {
    if (getErrorStatus(error) !== 409) throw error;
    return authService.refreshToken();
  }
};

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

    const epochAtStart = sessionEpoch;
    refreshInFlight = (async () => {
      try {
        const response = await withCrossTabRefreshLock(refreshOnce);
        if (sessionEpoch !== epochAtStart) {
          return false;
        }
        get().updateTokens(response.token, response.user);
        return true;
      } catch (error) {
        console.error("Token refresh failed:", error);
        if (sessionEpoch !== epochAtStart) {
          return false;
        }
        // Any failure signs the user out: without a working refresh there is no session to keep
        const { useAuthStore } = await import("./useAuthStore");
        await useAuthStore.getState().logout();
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
      await useAuthStore.getState().logout(false);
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
  try {
    window.localStorage.removeItem("token-storage");
  } catch {
    // Ignore storage access errors in restricted privacy modes
  }
}
