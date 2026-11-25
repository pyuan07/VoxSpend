import axios, { type AxiosResponse, type InternalAxiosRequestConfig } from "axios";
import { getBackendUrl } from "@/config/mobile.config";
import { reportApiError } from "@/lib/monitoring";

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

// Flag to prevent multiple refresh attempts
let isRefreshing = false;
let refreshPromise: Promise<boolean> | null = null;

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
    const errorMessage = message || "API request failed";
    console.error("API Error:", errorMessage);
    throw new Error(errorMessage);
  }
}

// Add request interceptor to include token
apiClient.interceptors.request.use(
  async (config) => {
    try {
      // Import dynamically to avoid circular dependency
      const { useAuthStore } = await import("@/stores/authStore");
      const token = useAuthStore.getState().token;
      
      if (token) {
        config.headers["Authorization"] = `Bearer ${token}`;
      }
    } catch (error) {
      console.error("Failed to get auth token:", error);
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor with automatic token refresh
apiClient.interceptors.response.use(
  (response) => {
    const apiResponse = response.data;

    // Handle different response structures
    if (!apiResponse || typeof apiResponse !== "object") {
      return response; // Non-standard response, return as is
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
    const originalRequest = error.config;

    // Handle Axios errors
    if (error.response?.data) {
      const responseData = error.response.data;

      // Extract error message if available in API response format
      if (responseData.Message || responseData.message) {
        const errorMessage = responseData.Message || responseData.message;
        
        // Don't try to refresh on specific auth endpoints
        const isAuthEndpoint = originalRequest?.url?.includes('/auth/');
        
        if (error.response.status === 401 && originalRequest && !isAuthEndpoint && !originalRequest._retry) {
          return handleTokenRefresh(originalRequest, errorMessage);
        }
        
        return Promise.reject(new Error(errorMessage));
      }
    }

    // Network errors
    if (!error.response) {
      console.error("API Connection Error:", error.message);
      return Promise.reject(error);
    }
    
    // Handle 401 errors with token refresh
    if (error.response.status === 401 && originalRequest && !originalRequest._retry) {
      return handleTokenRefresh(originalRequest);
    }

    return Promise.reject(error);
  }
);

// Handle token refresh logic
async function handleTokenRefresh(
  originalRequest: InternalAxiosRequestConfig & { _retry?: boolean },
  errorMessage?: string
): Promise<AxiosResponse> {
  // Import dynamically to avoid circular dependency
  const { useAuthStore } = await import("@/stores/authStore");
  const authStore = useAuthStore.getState();
  
  originalRequest._retry = true;

  // If already refreshing, wait for it to complete
  if (isRefreshing && refreshPromise) {
    try {
      const success = await refreshPromise;
      if (success) {
        // Update the authorization header with new token
        const newToken = useAuthStore.getState().token;
        if (newToken) {
          originalRequest.headers["Authorization"] = `Bearer ${newToken}`;
          return apiClient(originalRequest);
        }
      }
    } catch {
      // Refresh failed, logout user
      authStore.logout();
      return Promise.reject(new Error(errorMessage || "Authentication failed"));
    }
  }

  // Start refresh process
  if (!isRefreshing) {
    isRefreshing = true;
    refreshPromise = authStore.refreshTokens();

    try {
      const success = await refreshPromise;
      
      if (success) {
        // Update the authorization header with new token
        const newToken = useAuthStore.getState().token;
        if (newToken) {
          originalRequest.headers["Authorization"] = `Bearer ${newToken}`;
          return apiClient(originalRequest);
        }
      } else {
        // Refresh failed, logout user
        authStore.logout();
        return Promise.reject(new Error(errorMessage || "Authentication failed"));
      }
    } catch {
      // Refresh failed, logout user
      authStore.logout();
      return Promise.reject(new Error(errorMessage || "Authentication failed"));
    } finally {
      isRefreshing = false;
      refreshPromise = null;
    }
  }

  // If we get here, something went wrong
  authStore.logout();
  return Promise.reject(new Error(errorMessage || "Authentication failed"));
}

export default apiClient;