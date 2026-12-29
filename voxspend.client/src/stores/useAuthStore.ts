import { create } from "zustand";
import { persist } from "zustand/middleware";
import authService, { type StartDemoRequest } from "../services/api/authService";
import apiClient from "../services/api/apiClient";
import {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  ForgotPasswordRequest,
  ResetPasswordRequest,
  User,
} from "../types";
import { useTokenStore, bumpSessionEpoch } from "./useTokenStore";
import { useOAuthStore } from "./useOAuthStore";
import { useUserStore } from "./userStore";
import { clearSessionState } from "./resetSessionStores";
import { registerAuthBridge } from "./authBridge";
import { setMonitoringUser } from "@/lib/monitoring";

interface AuthStore {
  // State
  user: User | null;
  isAuthenticated: boolean;
  isLoading: boolean;

  // Actions
  login: (credentials: LoginRequest) => Promise<void>;
  startDemo: (request: StartDemoRequest) => Promise<void>;
  register: (userData: RegisterRequest) => Promise<void>;
  forgotPassword: (data: ForgotPasswordRequest) => Promise<void>;
  resetPassword: (data: ResetPasswordRequest) => Promise<void>;
  logout: (redirect?: boolean) => Promise<void>;

  // Pass-throughs to useTokenStore (required by consumers)
  token: string | null;
  refreshToken: string | null;
  tokenExpiryTimer: NodeJS.Timeout | null;
  refreshTokens: () => Promise<boolean>;
  checkAuthStatus: () => Promise<boolean>;
  getToken: () => string | null;
  getUser: () => User | null;
  isTokenExpired: () => boolean;
  updateTokens: (token: string, refreshToken: string, user?: User) => void;
  setTokenExpiryTimer: (token: string) => void;
  clearTokenExpiryTimer: () => void;

  // Pass-throughs to useOAuthStore (required by consumers)
  getGoogleAuthUrl: (redirectUri: string, state: string) => Promise<string>;
  handleGoogleCallback: (code: string, redirectUri: string) => Promise<void>;
  linkGoogleAccount: (
    code: string,
    redirectUri: string
  ) => Promise<{ success: boolean; message: string }>;
  getMicrosoftAuthUrl: (redirectUri: string, state: string) => Promise<string>;
  handleMicrosoftCallback: (code: string, redirectUri: string) => Promise<void>;
  linkMicrosoftAccount: (
    code: string,
    redirectUri: string
  ) => Promise<{ success: boolean; message: string }>;
}

/** Runs a request that answers with a session, and signs the user in with it. */
async function signInWith(set: (state: Partial<AuthStore>) => void, request: () => Promise<AuthResponse>): Promise<void> {
  set({ isLoading: true });
  try {
    const response = await request();
    // Drop any cached data from a previous user before the app reads it
    clearSessionState();
    useTokenStore.getState().updateTokens(response.token, response.user);
    // updateTokens marks the user signed in only after an async import, but callers navigate to a
    // protected page as soon as this resolves, so set it here too or ProtectedRoute bounces to /login.
    set({ user: response.user, isAuthenticated: true, isLoading: false });
  } catch (error) {
    set({ isLoading: false });
    throw error;
  }
}

export const useAuthStore = create<AuthStore>()(
  persist(
    (set, get) => ({
      // Initial state
      user: null,
      isAuthenticated: false,
      isLoading: false,

      // -----------------------------------------------------------------------
      // Pass-through token state, mirrored from useTokenStore by the subscription below so
      // components reading useAuthStore(s => s.token) re-render (apiClient reads it via authBridge)
      // -----------------------------------------------------------------------
      token: null,
      refreshToken: null,
      tokenExpiryTimer: null,

      // Getters (delegate to useTokenStore)
      getToken: () => useTokenStore.getState().token,
      getUser: () => get().user,
      isTokenExpired: () => useTokenStore.getState().isTokenExpired(),

      // Internal methods (delegate to useTokenStore)
      updateTokens: (token: string, _refreshToken: string, user?: User) => {
        useTokenStore.getState().updateTokens(token, user);
      },
      setTokenExpiryTimer: (token: string) => {
        useTokenStore.getState().setTokenExpiryTimer(token);
      },
      clearTokenExpiryTimer: () => {
        useTokenStore.getState().clearTokenExpiryTimer();
      },

      // Token actions (delegate to useTokenStore)
      refreshTokens: () => useTokenStore.getState().refreshTokens(),
      checkAuthStatus: () => useTokenStore.getState().checkAuthStatus(),

      // -----------------------------------------------------------------------
      // Auth actions
      // -----------------------------------------------------------------------
      login: (credentials) => signInWith(set, () => authService.login(credentials)),

      startDemo: (request) => signInWith(set, () => authService.startDemo(request)),

      register: async (userData) => {
        set({ isLoading: true });
        try {
          clearSessionState();
          await authService.register(userData);
          set({ isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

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

      logout: async (redirect = true) => {
        bumpSessionEpoch();

        // Clear token timer and in-memory token synchronously
        useTokenStore.getState().clearTokenExpiryTimer();
        useTokenStore.setState({ token: null, tokenExpiryTimer: null });

        // Clear axios headers
        delete apiClient.defaults.headers.common["Authorization"];

        clearSessionState();

        // Reset auth state synchronously
        set({
          user: null,
          token: null,
          refreshToken: null,
          isAuthenticated: false,
        });

        // Await server logout + cookie clearing (bounded by timeout) before hard navigation
        // so the browser does not cancel the request mid-flight.
        await Promise.race([
          authService.logout().catch(() => undefined),
          new Promise<void>((resolve) => setTimeout(resolve, 2000)),
        ]);

        // /demo opens a new session itself once the old one is found to have ended
        if (redirect && window.location.pathname !== "/demo") {
          window.location.href = "/login";
        }
      },

      // -----------------------------------------------------------------------
      // OAuth pass-throughs — delegate to useOAuthStore but mirror isLoading
      // here so consumers that read useAuthStore(state => state.isLoading) still work.
      // -----------------------------------------------------------------------
      getGoogleAuthUrl: (redirectUri, state) =>
        useOAuthStore.getState().getGoogleAuthUrl(redirectUri, state),

      handleGoogleCallback: async (code, redirectUri) => {
        set({ isLoading: true });
        try {
          await useOAuthStore.getState().handleGoogleCallback(code, redirectUri);
          set({ isAuthenticated: true, isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      linkGoogleAccount: (code, redirectUri) =>
        useOAuthStore.getState().linkGoogleAccount(code, redirectUri),

      getMicrosoftAuthUrl: (redirectUri, state) =>
        useOAuthStore.getState().getMicrosoftAuthUrl(redirectUri, state),

      handleMicrosoftCallback: async (code, redirectUri) => {
        set({ isLoading: true });
        try {
          await useOAuthStore.getState().handleMicrosoftCallback(code, redirectUri);
          set({ isAuthenticated: true, isLoading: false });
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      linkMicrosoftAccount: (code, redirectUri) =>
        useOAuthStore.getState().linkMicrosoftAccount(code, redirectUri),
    }),
    {
      name: "auth-storage",
      partialize: (state) => ({
        user: state.user,
        isAuthenticated: state.isAuthenticated,
        // access token lives in memory only (useTokenStore)
      }),
      onRehydrateStorage: () => (state) => {
        // On page reload, access token is not persisted; silently restore it via HttpOnly refresh cookie
        if (state?.isAuthenticated && !useTokenStore.getState().token) {
          queueMicrotask(() => {
            useAuthStore.setState({ isLoading: true });
            void useTokenStore.getState().refreshTokens().finally(() => {
              useAuthStore.setState({ isLoading: false });
            });
          });
        }
      },
    }
  )
);

// Keep useAuthStore.token in sync with useTokenStore.token so that
// useAuthStore.getState().token works without any consumer changes.
useTokenStore.subscribe((tokenState) => {
  useAuthStore.setState({ token: tokenState.token });
});

// Seed token from useTokenStore on startup (before subscribe fires)
const initialToken = useTokenStore.getState().token;
if (initialToken !== null) {
  useAuthStore.setState({ token: initialToken });
}

registerAuthBridge({
  getToken: () => useTokenStore.getState().token,
  isAuthenticated: () => useAuthStore.getState().isAuthenticated,
  refreshTokens: () => useTokenStore.getState().refreshTokens(),
  markAuthenticated: (user) =>
    useAuthStore.setState(user === undefined ? { isAuthenticated: true } : { user, isAuthenticated: true }),
  logout: (redirect) => useAuthStore.getState().logout(redirect),
});

// The sign-in response carries only tokens, so the id comes from the profile (cleared on login and logout)
setMonitoringUser(useUserStore.getState().profile?.id);
useUserStore.subscribe((state) => setMonitoringUser(state.profile?.id));
