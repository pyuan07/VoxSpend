import { useCallback, useEffect } from 'react';
import { useAuthStore } from '../stores/authStore';
import { LoginRequest, RegisterRequest } from '../types';

/**
 * Custom hook for authentication functionality
 * Provides a clean interface for auth operations
 */
export const useAuth = () => {
  const {
    user,
    isAuthenticated,
    isLoading,
    rememberMe,
    login: storeLogin,
    register: storeRegister,
    logout: storeLogout,
    checkAuthStatus,
    refreshTokens,
    isTokenExpired,
  } = useAuthStore();

  // Enhanced login with remember me
  const login = useCallback(async (credentials: LoginRequest, rememberMe = false) => {
    await storeLogin(credentials, rememberMe);
  }, [storeLogin]);

  // Register user
  const register = useCallback(async (userData: RegisterRequest) => {
    await storeRegister(userData);
  }, [storeRegister]);

  // Logout with optional redirect
  const logout = useCallback((redirect = true) => {
    storeLogout(redirect);
  }, [storeLogout]);

  // Force token refresh
  const forceRefresh = useCallback(async () => {
    return await refreshTokens();
  }, [refreshTokens]);

  // Check if user session is valid
  const validateSession = useCallback(async () => {
    return await checkAuthStatus();
  }, [checkAuthStatus]);

  // Initialize auth on mount
  useEffect(() => {
    if (user && !isAuthenticated) {
      checkAuthStatus();
    }
  }, [user, isAuthenticated, checkAuthStatus]);

  return {
    // State
    user,
    isAuthenticated,
    isLoading,
    rememberMe,
    isTokenExpired: isTokenExpired(),

    // Actions
    login,
    register,
    logout,
    forceRefresh,
    validateSession,

    // Computed values
    isGuest: !isAuthenticated,
    userDisplayName: user?.username || user?.email || 'User',
  };
};

export default useAuth;