import type { CapacitorConfig } from '@capacitor/cli';

// Environment-based configuration
const isDev = process.env.NODE_ENV === 'development';
const useHttps = process.env.VITE_USE_HTTPS === 'true';

const config: CapacitorConfig = {
  appId: 'com.voxspend.app',
  appName: 'VoxSpend',
  webDir: 'dist',
  server: {
    androidScheme: useHttps ? 'https' : 'http'
    // Note: For mobile builds, we don't use server.url
    // The app should use the built assets from webDir: 'dist'
    // API calls are configured via environment variables
  },
  plugins: {
    CapacitorHttp: {
      enabled: true // Enable native HTTP for better mobile API calls
    },
    SplashScreen: {
      launchShowDuration: 2000,
      backgroundColor: "#ffffff",
      showSpinner: true,
      spinnerColor: "#999999"
    },
    StatusBar: {
      style: "default",
      backgroundColor: "#ffffff"
    }
  }
};

export default config;
