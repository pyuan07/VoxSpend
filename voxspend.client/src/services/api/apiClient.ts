import { useAuthStore } from "@/stores/authStore";
import axios from "axios";

// Configuration
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "/api";
const REQUEST_TIMEOUT = 15000; // 15 seconds
const isDevelopment = import.meta.env.DEV === true;

// Create axios instance
const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
  timeout: REQUEST_TIMEOUT,
  withCredentials: isDevelopment,
});

// Add request interceptor to include token
apiClient.interceptors.request.use(
  (config) => {
    const token = useAuthStore.getState().token;
    if (token) {
      config.headers["Authorization"] = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor
apiClient.interceptors.response.use(
  (response) => {
    const apiResponse = response.data;

    // Ensure we're working with an ApiResponse
    if (!apiResponse || typeof apiResponse !== "object") {
      return response; // Non-standard response, return as is
    }

    // Normalize case-sensitive properties
    const success = apiResponse.Success ?? apiResponse.success ?? false;
    const message = apiResponse.Message ?? apiResponse.message ?? null;
    const data = apiResponse.Data ?? apiResponse.data ?? null;

    // Handle failed API responses
    if (!success) {
      const errorMessage = message || "API request failed";
      console.error("API Error:", errorMessage);
      throw new Error(errorMessage);
    }

    // Maintain the response structure but replace data with unwrapped data
    response.data = data;
    return response;
  },
  (error) => {
    const originalRequest = error.config;

    // Handle Axios errors
    if (error.response?.data) {
      const responseData = error.response.data;

      // Extract error message if available in API response format
      if (responseData.Message || responseData.message) {
        return Promise.reject(new Error(responseData.Message || responseData.message));
      }
    }

    // Network errors
    if (!error.response) {
      console.error("API Connection Error:", error.message);
    }
    // Auth errors
    else if (error.response.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      console.error("Unauthorized (401)");
      useAuthStore.getState().logout();
      window.location.href = "/login";
    }

    return Promise.reject(error);
  }
);

export default apiClient;
