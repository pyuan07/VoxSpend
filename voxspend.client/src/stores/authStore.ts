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

interface AuthStore {
  user: User | null;
  token: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (credentials: LoginRequest) => Promise<void>;
  register: (userData: RegisterRequest) => Promise<void>;
  forgotPassword: (data: ForgotPasswordRequest) => Promise<void>;
  resetPassword: (data: ResetPasswordRequest) => Promise<void>;
  logout: () => void;
  getToken: () => string | null;
  getUser: () => User | null;
  // Google OAuth methods
  getGoogleAuthUrl: (redirectUri: string) => Promise<string>;
  handleGoogleCallback: (code: string, redirectUri: string) => Promise<void>;
  linkGoogleAccount: (code: string, redirectUri: string) => Promise<{ success: boolean; message: string }>;
}

export const useAuthStore = create<AuthStore>()(
  persist(
    (set, get) => ({
      user: null,
      token: null,
      refreshToken: null,
      isAuthenticated: false,
      isLoading: false,

      getToken: () => get().token,
      getUser: () => get().user,

      login: async (credentials) => {
        set({ isLoading: true });
        try {
          const response = await authService.login(credentials);
          set({
            user: response.user,
            token: response.token,
            refreshToken: response.refreshToken,
            isAuthenticated: true,
            isLoading: false,
          });
          apiClient.defaults.headers.common["Authorization"] = `Bearer ${response.token}`;
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      register: async (userData) => {
        set({ isLoading: true });
        try {
          const response = await authService.register(userData);
          set({
            user: response.user,
            token: response.token,
            refreshToken: response.refreshToken,
            isAuthenticated: true,
            isLoading: false,
          });
          apiClient.defaults.headers.common["Authorization"] = `Bearer ${response.token}`;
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

      logout: () => {
        delete apiClient.defaults.headers.common["Authorization"];
        set({
          user: null,
          token: null,
          refreshToken: null,
          isAuthenticated: false,
        });
        window.location.href = "/login";
      },

      getGoogleAuthUrl: async (redirectUri) => {
        return await authService.getGoogleAuthUrl(redirectUri);
      },

      handleGoogleCallback: async (code, redirectUri) => {
        set({ isLoading: true });
        try {
          const response = await authService.handleGoogleCallback(code, redirectUri);
          set({
            user: response.user,
            token: response.token,
            refreshToken: response.refreshToken,
            isAuthenticated: true,
            isLoading: false,
          });
          apiClient.defaults.headers.common["Authorization"] = `Bearer ${response.token}`;
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      linkGoogleAccount: async (code, redirectUri) => {
        return await authService.linkGoogleAccount(code, redirectUri);
      },
    }),
    {
      name: "auth-storage",
      partialize: (state) => ({
        user: state.user,
        token: state.token,
        refreshToken: state.refreshToken,
        isAuthenticated: state.isAuthenticated,
      }),
    }
  )
);
