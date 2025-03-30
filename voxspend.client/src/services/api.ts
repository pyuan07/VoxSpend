import apiClient from "./api/apiClient";
import authService from "./api/authService";
import categoryService from "./api/categoryService";
import transactionService from "./api/transactionService";
import voiceService from "./api/voiceService";
import { AxiosError } from "axios";

export { apiClient, authService, categoryService, transactionService, voiceService };

/**
 * Common error handling helper for components
 * Provides user-friendly error messages from API errors
 */
export const handleApiError = (error: unknown): string => {
  // Handle axios errors
  if (error instanceof AxiosError) {
    // Connection error (API server not available)
    if (error.code === "ECONNREFUSED" || !error.response) {
      return "Cannot connect to the server. Please ensure the backend is running.";
    }

    if (error.response) {
      // Server responded with error status
      const status = error.response.status;
      console.log(error.response);
      // Handle common status codes
      if (status === 401) {
        return "Your session has expired. Please log in again.";
      } else if (status === 403) {
        return "You don't have permission to perform this action.";
      } else if (status === 404) {
        return "The requested resource was not found.";
      }

      return error.response.data?.Message || `Server error: ${status}`;
    }

    // Request was made but no response was received
    return "Network error. Please check your connection.";
  }

  // Handle non-axios errors
  if (error instanceof Error) {
    return error.message;
  }

  return "An unexpected error occurred";
};
