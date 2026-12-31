import axios, { type AxiosResponse, type InternalAxiosRequestConfig } from "axios";
import { getBackendUrl } from "@/config/mobile.config";
import i18n from "@/lib/i18n";
import { reportApiError } from "@/lib/monitoring";
import { translateServerMessage } from "@/lib/serverMessages";
import { getAuthBridge } from "@/stores/authBridge";

// Configuration
const API_BASE_URL = getBackendUrl();
const REQUEST_TIMEOUT = 15000; // 15 seconds

// Create axios instance
const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
    // Required by the cookie-authenticated auth endpoints (refresh, logout) as CSRF protection:
    // a custom header can't be sent cross-site without passing the API's CORS allow-list.
    "X-VoxSpend-Client": "web",
  },
  timeout: REQUEST_TIMEOUT,
  withCredentials: true, // Enable credentials for HTTP-only cookies
});

// Helper functions for response processing
interface RawApiResponse {
  Success?: boolean;
  success?: boolean;
  Message?: string | null;
  message?: string | null;
  Data?: unknown;
  data?: unknown;
}

function normalizeApiResponse(apiResponse: RawApiResponse) {
  return {
    success: apiResponse.Success ?? apiResponse.success ?? false,
    message: apiResponse.Message ?? apiResponse.message ?? null,
    data: apiResponse.Data ?? apiResponse.data ?? null
  };
}

function handleApiError(success: boolean, message: string | null) {
  if (!success) {
    console.error("API Error:", message);
    throw new Error(message ? translateServerMessage(message) : i18n.t("ui.common.serverProblem"));
  }
}

// Add request interceptor to include token
apiClient.interceptors.request.use(
  (config) => {
    const token = getAuthBridge()?.getToken();
    if (token) {
      config.headers["Authorization"] = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Auth endpoints that either issue/revoke tokens or do not accept a bearer token;
// retrying them after a 401 refresh would loop or mask genuine credential errors.
const NO_REFRESH_AUTH_PATHS = [
  "/auth/login",
  "/auth/register",
  "/auth/refresh-token",
  "/auth/logout",
  "/auth/validate-token",
  "/auth/forgot-password",
  "/auth/reset-password",
  "/auth/change-password",
  "/auth/google/url",
  "/auth/google/callback",
  "/auth/microsoft/url",
  "/auth/microsoft/callback",
];

function shouldSkipTokenRefresh(url?: string): boolean {
  if (!url) return false;
  const path = url.split("?")[0].toLowerCase();
  return NO_REFRESH_AUTH_PATHS.some((p) => path === p || path.endsWith(p));
}

// Response interceptor with automatic token refresh
apiClient.interceptors.response.use(
  (response) => {
    const apiResponse = response.data;

    // Handle different response structures (and pass binary Blob payloads through untouched)
    if (!apiResponse || typeof apiResponse !== "object" || apiResponse instanceof Blob) {
      return response;
    }

    // For 201 responses that don't follow ApiResponse pattern, assume success
    if (response.status === 201 && 
        !Object.prototype.hasOwnProperty.call(apiResponse, 'Success') && 
        !Object.prototype.hasOwnProperty.call(apiResponse, 'success')) {
      return response;
    }

    // Process ApiResponse format
    const { success, message, data } = normalizeApiResponse(apiResponse);
    handleApiError(success, message);
    
    response.data = data;
    return response;
  },
  async (error) => {
    reportApiError(error);

    // Network errors
    if (!error.response) {
      console.error("API Connection Error:", error.message);
      error.message = i18n.t("ui.common.noConnection");
      return Promise.reject(error);
    }

    const originalRequest = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
    const responseData = error.response.data as { Message?: string; message?: string } | undefined;
    const errorMessage = responseData?.Message || responseData?.message;

    // Pages show error.message, so axios's own text ("Request failed with status code 502") is replaced too
    // A 400 without a message is a value the API's own validation refused.
    error.message = errorMessage
      ? translateServerMessage(errorMessage)
      : i18n.t(error.response.status === 400 ? "ui.common.checkInput" : "ui.common.serverProblem");

    if (
      error.response.status === 401 &&
      originalRequest &&
      !shouldSkipTokenRefresh(originalRequest.url) &&
      !originalRequest._retry
    ) {
      return handleTokenRefresh(originalRequest, error);
    }

    return Promise.reject(error);
  }
);

// Handle token refresh logic
async function handleTokenRefresh(
  originalRequest: InternalAxiosRequestConfig & { _retry?: boolean },
  originalError: Error
): Promise<AxiosResponse> {
  const bridge = getAuthBridge();
  if (!bridge) {
    throw originalError;
  }

  originalRequest._retry = true;

  const retryWith = (token: string) => {
    originalRequest.headers["Authorization"] = `Bearer ${token}`;
    return apiClient(originalRequest);
  };

  // A newer token was issued after this request was sent (e.g. the reload bootstrap refresh
  // finished meanwhile): retry with it instead of rotating the refresh cookie again.
  const sentToken = String(originalRequest.headers["Authorization"] ?? "").replace(/^Bearer /, "");
  const currentToken = bridge.getToken();
  if (currentToken && currentToken !== sentToken) {
    return retryWith(currentToken);
  }

  // If the user has already signed out in this tab, do not revive the session from a stale 401.
  if (bridge.isAuthenticated() === false && !currentToken) {
    throw originalError;
  }

  // refreshTokens is single-flight and logs the user out itself when the refresh fails
  const success = await bridge.refreshTokens();
  const newToken = bridge.getToken();
  if (success && newToken) {
    return retryWith(newToken);
  }

  throw originalError;
}

export default apiClient;