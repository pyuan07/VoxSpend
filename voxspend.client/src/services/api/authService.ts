import apiClient from "./apiClient";
import {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  ForgotPasswordRequest,
  ResetPasswordRequest,
  GoogleCallbackRequest,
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
  register: async (userData: RegisterRequest): Promise<void> => {
    await apiClient.post("/auth/register", userData);
  },

  /**
   * Get Google OAuth URL
   */
  getGoogleAuthUrl: async (redirectUri: string): Promise<string> => {
    try {
      const response = await apiClient.get<string>(`/auth/google/url?redirectUri=${encodeURIComponent(redirectUri)}`);
      if (!response.data || typeof response.data !== 'string') {
        throw new Error('Invalid Google auth URL response from server');
      }
      return response.data;
    } catch (error: any) {
      // If Google auth is not configured on the server, throw a clear error
      if (error.response?.status === 404 || error.response?.status === 501) {
        throw new Error('Google authentication is not configured on this server');
      }
      // Re-throw other errors
      throw error;
    }
  },

  /**
   * Handle Google OAuth callback
   */
  handleGoogleCallback: async (code: string, redirectUri: string): Promise<AuthResponse> => {
    try {
      const request: GoogleCallbackRequest = { code, redirectUri };
      const response = await apiClient.post<AuthResponse>("/auth/google/callback", request);
      return response.data;
    } catch (error: any) {
      // If Google auth is not configured on the server, throw a clear error
      if (error.response?.status === 404 || error.response?.status === 501) {
        throw new Error('Google authentication is not configured on this server');
      }
      // Re-throw other errors
      throw error;
    }
  },

  /**
   * Link Google account to existing account
   */
  linkGoogleAccount: async (code: string, redirectUri: string): Promise<{ success: boolean; message: string }> => {
    try {
      const request: GoogleCallbackRequest = { code, redirectUri };
      await apiClient.post("/auth/google/link", request);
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

  /**
   * Refresh authentication token (now uses HTTP-only cookies)
   */
  refreshToken: async (): Promise<AuthResponse> => {
    const response = await apiClient.post<AuthResponse>("/auth/refresh-token");
    return response.data;
  },

  /**
   * Logout user and clear refresh token cookie
   */
  logout: async (): Promise<void> => {
    try {
      await apiClient.post("/auth/logout");
    } catch (error) {
      // Ignore logout errors as the user is logging out anyway
      console.warn("Logout endpoint failed:", error);
    }
  },

  /**
   * Validate current token
   */
  validateToken: async (): Promise<boolean> => {
    try {
      await apiClient.get("/auth/validate-token");
      return true;
    } catch {
      return false;
    }
  },
};

export default authService;
