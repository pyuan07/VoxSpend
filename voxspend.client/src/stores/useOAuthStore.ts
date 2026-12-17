import { create } from "zustand";
import authService from "../services/api/authService";
import { useTokenStore } from "./useTokenStore";
import { clearSessionState, registerSessionReset } from "./resetSessionStores";

interface OAuthStore {
  // State
  isLoading: boolean;

  // Google OAuth methods
  getGoogleAuthUrl: (redirectUri: string, state: string) => Promise<string>;
  handleGoogleCallback: (code: string, redirectUri: string) => Promise<void>;
  linkGoogleAccount: (
    code: string,
    redirectUri: string
  ) => Promise<{ success: boolean; message: string }>;

  // Microsoft OAuth methods
  getMicrosoftAuthUrl: (redirectUri: string, state: string) => Promise<string>;
  handleMicrosoftCallback: (code: string, redirectUri: string) => Promise<void>;
  linkMicrosoftAccount: (
    code: string,
    redirectUri: string
  ) => Promise<{ success: boolean; message: string }>;
}

export const useOAuthStore = create<OAuthStore>()((set) => ({
  isLoading: false,

  // Google OAuth methods
  getGoogleAuthUrl: async (redirectUri, state) => {
    return authService.getGoogleAuthUrl(redirectUri, state);
  },

  handleGoogleCallback: async (code, redirectUri) => {
    set({ isLoading: true });
    try {
      const response = await authService.handleGoogleCallback(code, redirectUri);
      clearSessionState();
      useTokenStore.getState().updateTokens(response.token, response.user);
      set({ isLoading: false });
    } catch (error) {
      set({ isLoading: false });
      throw error;
    }
  },

  linkGoogleAccount: async (code, redirectUri) => {
    return authService.linkGoogleAccount(code, redirectUri);
  },

  // Microsoft OAuth methods
  getMicrosoftAuthUrl: async (redirectUri, state) => {
    return authService.getMicrosoftAuthUrl(redirectUri, state);
  },

  handleMicrosoftCallback: async (code, redirectUri) => {
    set({ isLoading: true });
    try {
      const response = await authService.handleMicrosoftCallback(code, redirectUri);
      clearSessionState();
      useTokenStore.getState().updateTokens(response.token, response.user);
      set({ isLoading: false });
    } catch (error) {
      set({ isLoading: false });
      throw error;
    }
  },

  linkMicrosoftAccount: async (code, redirectUri) => {
    return authService.linkMicrosoftAccount(code, redirectUri);
  },
}));

registerSessionReset(() => {
  useOAuthStore.setState({ isLoading: false });
});
