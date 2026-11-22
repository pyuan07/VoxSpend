import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "@fontsource-variable/inter";
import "./index.css";
import App from "./App";
import axios from "axios";
import "./lib/i18n";
import { initMonitoring } from "./lib/monitoring";

initMonitoring();

// Check backend health in development mode
if (import.meta.env.DEV) {
  const checkBackendConnection = async () => {
    try {
      // Try to ping the backend API
      await axios.get("/healthcheck", { timeout: 3000 });
      console.log("Backend connection successful!");
    } catch (error) {
      console.error("Cannot connect to backend server!", error);
    }
  };

  checkBackendConnection();
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>
);
