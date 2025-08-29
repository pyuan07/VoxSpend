import { create } from "zustand";
import { persist } from "zustand/middleware";
import authService from "../services/api/authService";
import apiClient from "../services/api/apiClient";
import {
  LoginRequest,
  RegisterRequest,
  ForgotPasswordRequest,
  ResetPasswordRequest,
  User,
} from "../types";

// Token utilities
const isTokenExpired = (token: string): boolean => {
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

interface AuthStore {
  // State
  user: User | null;
  token: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  tokenExpiryTimer: NodeJS.Timeout | null;

  // Actions
  login: (credentials: LoginRequest) => Promise<void>;
  register: (userData: RegisterRequest) => Promise<void>;
  forgotPassword: (data: ForgotPasswordRequest) => Promise<void>;
  resetPassword: (data: ResetPasswordRequest) => Promise<void>;
  logout: (redirect?: boolean) => void;
  refreshTokens: () => Promise<boolean>;
  checkAuthStatus: () => Promise<boolean>;
  
  // Getters
  getToken: () => string | null;
  getUser: () => User | null;
  isTokenExpired: () => boolean;
  
  // Google OAuth methods
  getGoogleAuthUrl: (redirectUri: string) => Promise<string>;
  handleGoogleCallback: (code: string, redirectUri: string) => Promise<void>;
  linkGoogleAccount: (code: string, redirectUri: string) => Promise<{ success: boolean; message: string }>;
  
  // Microsoft OAuth methods
  getMicrosoftAuthUrl: (redirectUri: string) => Promise<string>;
  handleMicrosoftCallback: (code: string, redirectUri: string) => Promise<void>;
  linkMicrosoftAccount: (code: string, redirectUri: string) => Promise<{ success: boolean; message: string }>;
  
  // Internal methods
  setTokenExpiryTimer: (token: string) => void;
  clearTokenExpiryTimer: () => void;
  updateTokens: (token: string, refreshToken: string, user?: User) => void;
}

export const useAuthStore = create<AuthStore>()(
  persist(
    (set, get) => ({
      // Initial state
      user: null,
      token: null,
      refreshToken: null,
      isAuthenticated: false,
      isLoading: false,
      tokenExpiryTimer: null,

      // Getters
      getToken: () => get().token,
      getUser: () => get().user,
      isTokenExpired: () => {
        const token = get().token;
        return !token || isTokenExpired(token);
      },

      // Update tokens and manage expiry
      updateTokens: (token: string, _refreshToken: string, user?: User) => {
        const state = get();
        
        // Update axios headers
        apiClient.defaults.headers.common["Authorization"] = `Bearer ${token}`;
        
        // Set auto-refresh timer
        state.setTokenExpiryTimer(token);
        
        set({
          token,
          refreshToken: null, // Don't store refresh token in memory anymore
          user: user || state.user,
          isAuthenticated: true,
        });
      },

      // Set token expiry timer for auto-refresh (8 minutes for 10-minute tokens)
      setTokenExpiryTimer: (token: string) => {
        const state = get();
        state.clearTokenExpiryTimer();
        
        const expiryTime = getTokenExpiryTime(token);
        if (!expiryTime) return;
        
        // Refresh 2 minutes before expiry (8 minutes for 10-minute tokens)
        const refreshTime = expiryTime - Date.now() - (2 * 60 * 1000);
        
        if (refreshTime > 0) {
          const timer = setTimeout(() => {
            state.refreshTokens();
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

      // Login
      login: async (credentials) => {
        set({ isLoading: true });
        try {
          const response = await authService.login(credentials);
          const state = get();
          
          state.updateTokens(response.token, "", response.user);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      // Register user
      register: async (userData) => {
        set({ isLoading: true });
        try {
          await authService.register(userData);
          set({ isLoading: false });
          // Don't redirect here - let the component handle navigation
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      // Refresh tokens (now uses HTTP-only cookies)
      refreshTokens: async (): Promise<boolean> => {
        try {
          const response = await authService.refreshToken();
          const state = get();
          
          state.updateTokens(response.token, "", response.user);
          return true;
        } catch (error) {
          console.error("Token refresh failed:", error);
          get().logout();
          return false;
        }
      },

      // Check authentication status
      checkAuthStatus: async (): Promise<boolean> => {
        const state = get();
        const { token } = state;

        // No token available
        if (!token) {
          state.logout(false);
          return false;
        }

        // Token is expired, try to refresh
        if (state.isTokenExpired()) {
          return await state.refreshTokens();
        }

        // Token seems valid, verify with server
        try {
          const isValid = await authService.validateToken();
          if (!isValid) {
            return await state.refreshTokens();
          }
          
          // Set up expiry timer if not already set
          if (!state.tokenExpiryTimer) {
            state.setTokenExpiryTimer(token);
          }
          
          set({ isAuthenticated: true });
          return true;
        } catch {
          return await state.refreshTokens();
        }
      },

      // Logout
      logout: (redirect = true) => {
        const state = get();
        
        // Clear timers
        state.clearTokenExpiryTimer();
        
        // Clear axios headers
        delete apiClient.defaults.headers.common["Authorization"];
        
        // Call logout endpoint to clear HTTP-only cookie
        authService.logout().catch(() => {
          // Ignore errors on logout
        });
        
        // Reset state
        set({
          user: null,
          token: null,
          refreshToken: null,
          isAuthenticated: false,
        });

        // Redirect to login if requested
        if (redirect) {
          window.location.href = "/login";
        }
      },

      // Forgot password
      forgotPassword: async (data) => {
        set({ isLoading: true });
        try {
          await authService.forgotPassword(data);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      // Reset password
      resetPassword: async (data) => {
        set({ isLoading: true });
        try {
          await authService.resetPassword(data);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      // Google OAuth methods
      getGoogleAuthUrl: async (redirectUri) => {
        return await authService.getGoogleAuthUrl(redirectUri);
      },

      handleGoogleCallback: async (code, redirectUri) => {
        set({ isLoading: true });
        try {
          const response = await authService.handleGoogleCallback(code, redirectUri);
          const state = get();
          
          state.updateTokens(response.token, "", response.user);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      linkGoogleAccount: async (code, redirectUri) => {
        return await authService.linkGoogleAccount(code, redirectUri);
      },

      // Microsoft OAuth methods
      getMicrosoftAuthUrl: async (redirectUri) => {
        return await authService.getMicrosoftAuthUrl(redirectUri);
      },

      handleMicrosoftCallback: async (code, redirectUri) => {
        set({ isLoading: true });
        try {
          const response = await authService.handleMicrosoftCallback(code, redirectUri);
          const state = get();
          
          state.updateTokens(response.token, "", response.user);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      linkMicrosoftAccount: async (code, redirectUri) => {
        return await authService.linkMicrosoftAccount(code, redirectUri);
      },
    }),
    {
      name: "auth-storage",
      partialize: (state) => ({
        user: state.user,
        token: state.token,
        // Don't persist refresh token anymore
        isAuthenticated: state.isAuthenticated,
      }),
      onRehydrateStorage: () => (state) => {
        // Initialize auth status on app start
        if (state?.token) {
          // Set up axios headers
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
const store = useAuthStore.getState();
if (store.token) {
  // Set up axios headers immediately
  apiClient.defaults.headers.common["Authorization"] = `Bearer ${store.token}`;
  
  // Check auth status
  store.checkAuthStatus();
}