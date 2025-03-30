import apiClient from "./apiClient";
import {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  ForgotPasswordRequest,
  ResetPasswordRequest,
} from "../../types";

const authService = {
  /**
   * Authenticate user and get JWT token
   */
  login: async (credentials: LoginRequest): Promise<AuthResponse> => {
    const response = await apiClient.post<AuthResponse>("/auth/login",credentials);
    return response.data;
  },

  /**
   * Register a new user
   */
  register: async (userData: RegisterRequest): Promise<AuthResponse> => {
    const response = await apiClient.post<AuthResponse>("/auth/register", userData);
    return response.data;
  },

  /**
   * Get Google OAuth URL
   */
  getGoogleAuthUrl: async (redirectUri: string): Promise<string> => {
    const response = await apiClient.get<string>(`/auth/google/url?redirectUri=${encodeURIComponent(redirectUri)}`);
    return response.data;
  },

  /**
   * Handle Google OAuth callback
   */
  handleGoogleCallback: async (code: string, redirectUri: string): Promise<AuthResponse> => {
    const response = await apiClient.post<AuthResponse>("/auth/google/callback", { code, redirectUri });
    return response.data;
  },

  /**
   * Link Google account to existing account
   */
  linkGoogleAccount: async (code: string, redirectUri: string): Promise<{ success: boolean; message: string }> => {
    try {
      await apiClient.post("/auth/google/link", { code, redirectUri });
      return {
        success: true,
        message: "Google account linked successfully",
      };
    } catch (error: unknown) {
      return {
        success: false,
        message: error instanceof Error ? error.message : "Failed to link Google account",
      };
    }
  },

  /**
   * Request password reset
   */
  forgotPassword: async ( data: ForgotPasswordRequest): Promise<{ success: boolean; message: string }> => {
    try {
      await apiClient.post("/auth/forgot-password", data);
      return {
        success: true,
        message: "Password reset instructions sent to your email",
      };
    } catch (error: unknown) {
      return {
        success: false,
        message:
          error instanceof Error
            ? error.message
            : "Failed to process password reset request",
      };
    }
  },

  /**
   * Reset password with token
   */
  resetPassword: async (
    resetData: ResetPasswordRequest
  ): Promise<{ success: boolean; message: string }> => {
    try {
      await apiClient.post("/auth/reset-password", resetData);
      return {
        success: true,
        message: "Password has been reset successfully",
      };
    } catch (error: unknown) {
      return {
        success: false,
        message:
          error instanceof Error ? error.message : "Failed to reset password",
      };
    }
  },
};

export default authService;
