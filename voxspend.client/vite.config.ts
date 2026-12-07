import { fileURLToPath, URL } from "node:url";

import { defineConfig } from "vite";
import plugin from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";
import fs from "fs";
import path from "path";
import child_process from "child_process";
import { env } from "process";

// Only create certificates in development environment
const isProduction = process.env.NODE_ENV === 'production';

let certFilePath: string | undefined;
let keyFilePath: string | undefined;

if (!isProduction) {
  const baseFolder =
    env.APPDATA !== undefined && env.APPDATA !== ""
      ? `${env.APPDATA}/ASP.NET/https`
      : `${env.HOME}/.aspnet/https`;

  const certificateName = "voxspend.client";
  certFilePath = path.join(baseFolder, `${certificateName}.pem`);
  keyFilePath = path.join(baseFolder, `${certificateName}.key`);

  if (!fs.existsSync(certFilePath) || !fs.existsSync(keyFilePath)) {
    // `dotnet dev-certs` won't create the folder, which doesn't exist on a fresh machine
    fs.mkdirSync(baseFolder, { recursive: true });
    if (
      0 !==
      child_process.spawnSync(
        "dotnet",
        [
          "dev-certs",
          "https",
          "--export-path",
          certFilePath,
          "--format",
          "Pem",
          "--no-password",
        ],
        { stdio: "inherit" }
      ).status
    ) {
      throw new Error("Could not create certificate.");
    }
  }
}

const BASE_API_URL = "http://localhost:5298";

// https://vitejs.dev/config/
export default defineConfig(({ mode }) => ({
  plugins: [
    plugin(),
    // Installable web app with an offline-capable app shell. Off for the Capacitor build
    // (`--mode mobile`), which already ships the files inside the native app.
    VitePWA({
      disable: mode === "mobile",
      // The app asks before reloading into a new version (UpdatePrompt), so unsaved
      // transaction drafts aren't lost to an automatic reload.
      registerType: "prompt",
      injectRegister: false,
      // The icons are already precached by globPatterns below.
      includeManifestIcons: false,
      manifest: {
        id: "/",
        name: "VoxSpend - Voice Expense Tracker",
        short_name: "VoxSpend",
        description: "Track your spending by voice",
        start_url: "/dashboard",
        scope: "/",
        display: "standalone",
        orientation: "portrait",
        theme_color: "#4f46e5",
        background_color: "#f9fafb",
        categories: ["finance", "productivity"],
        lang: "en",
        icons: [
          { src: "/icons/pwa-192.png", sizes: "192x192", type: "image/png", purpose: "any" },
          { src: "/icons/pwa-512.png", sizes: "512x512", type: "image/png", purpose: "any" },
          { src: "/icons/maskable-512.png", sizes: "512x512", type: "image/png", purpose: "maskable" },
        ],
      },
      workbox: {
        // Precache only the app's own static files. API responses (personal financial data)
        // are never cached: the API is on another origin and no runtime caching is configured.
        globPatterns: ["**/*.{js,css,html,svg,png,woff2}"],
        navigateFallback: "/index.html",
        navigateFallbackDenylist: [/^\/api\//, /^\/swagger/, /^\/healthcheck/],
        cleanupOutdatedCaches: true,
      },
    }),
  ],
  resolve: {
    alias: {
      "@": fileURLToPath(new URL("./src", import.meta.url)),
    },
  },
  build: {
    rollupOptions: {
      output: {
        manualChunks: {
          // Vendor chunks
          'react-vendor': ['react', 'react-dom'],
          'ui-vendor': [
            '@radix-ui/react-checkbox',
            '@radix-ui/react-dialog',
            '@radix-ui/react-dropdown-menu',
            '@radix-ui/react-label',
            '@radix-ui/react-popover',
            '@radix-ui/react-radio-group',
            '@radix-ui/react-scroll-area',
            '@radix-ui/react-select',
            '@radix-ui/react-slot',
            '@radix-ui/react-tabs',
            '@radix-ui/react-toast',
          ],
          'sentry-vendor': ['@sentry/react'],
          'chart-vendor': ['chart.js', 'react-chartjs-2'],
          'form-vendor': ['react-hook-form', '@hookform/resolvers', 'zod'],
          'router-vendor': ['react-router-dom'],
          'date-vendor': ['date-fns', 'react-day-picker'],
          'i18n-vendor': ['i18next', 'react-i18next', 'i18next-browser-languagedetector']
        }
      }
    },
    chunkSizeWarningLimit: 1000
  },
  server: {
    proxy: {
      "/api": {
        target: BASE_API_URL,
        secure: false,
        changeOrigin: true,
      },
      "/swagger": {
        target: BASE_API_URL,
        secure: false,
        changeOrigin: true,
      },
      "/healthcheck": {
        target: BASE_API_URL,
        secure: false,
        changeOrigin: true,
      },
    },
    
    host: '0.0.0.0',
    port: 5173,
    ...(certFilePath && keyFilePath ? {
      https: {
        key: fs.readFileSync(keyFilePath),
        cert: fs.readFileSync(certFilePath),
      }
    } : {}),
  },
}));
