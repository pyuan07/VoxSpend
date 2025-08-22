import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "./index.css";
import App from "./App";
import axios from "axios";
import "./lib/i18n";

// Import mobile styles if in mobile environment
import { MOBILE_CONFIG } from "./config/mobile.config";
if (MOBILE_CONFIG.IS_MOBILE) {
  import("./styles/mobile.css");
}

// Check backend health in development mode
if (import.meta.env.DEV) {
  const checkBackendConnection = async () => {
    try {
      // Try to ping the backend API
      await axios.get("/healthcheck", { timeout: 3000 });
      console.log("✅ Backend connection successful!");
    } catch (error) {
      console.error("❌ Cannot connect to backend server!", error);
    }
  };

  checkBackendConnection();
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>
);
