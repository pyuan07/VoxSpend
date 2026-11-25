/**
 * Mobile-specific configuration
 * This file handles mobile environment variables and configuration
 */

// Get environment variables with fallbacks
export const MOBILE_CONFIG = {
  // API Configuration
  API_BASE_URL: import.meta.env.VITE_API_BASE_URL || '/api',
  USE_HTTPS: import.meta.env.VITE_USE_HTTPS === 'true',
  
  // Determine if we're in mobile environment
  IS_MOBILE: typeof window !== 'undefined' && 
             (window as Window & { Capacitor?: unknown }).Capacitor !== undefined,
             
  // Determine if we're in development
  IS_DEV: import.meta.env.DEV,
} as const;

/**
 * Get the appropriate backend URL for the current environment
 */
export const getBackendUrl = (): string => {
  if (MOBILE_CONFIG.IS_MOBILE) {
    return MOBILE_CONFIG.API_BASE_URL;
  }
  
  // Web environment - check if we have a custom API URL
  if (MOBILE_CONFIG.API_BASE_URL && MOBILE_CONFIG.API_BASE_URL !== '/api') {
    return MOBILE_CONFIG.API_BASE_URL;
  }
  
  // Development - use relative URLs (proxy)
  if (MOBILE_CONFIG.IS_DEV) {
    return '/api';
  }
  
  // Production fallback to your deployed API
  return 'https://voxspend.pyuan07.online/api';
};

/**
 * Check if HTTPS should be enforced
 */
export const shouldUseHttps = (): boolean => {
  if (MOBILE_CONFIG.IS_DEV) {
    return MOBILE_CONFIG.USE_HTTPS;
  }
  
  // Production should always use HTTPS
  return true;
};

/**
 * Mobile configuration summary for debugging
 */
export const getMobileConfigSummary = () => ({
  isMobile: MOBILE_CONFIG.IS_MOBILE,
  isDev: MOBILE_CONFIG.IS_DEV,
  apiBaseUrl: MOBILE_CONFIG.API_BASE_URL,
  useHttps: MOBILE_CONFIG.USE_HTTPS,
  backendUrl: getBackendUrl(),
  shouldUseHttps: shouldUseHttps(),
});