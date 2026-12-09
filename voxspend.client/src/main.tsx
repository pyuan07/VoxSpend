import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "@fontsource-variable/inter";
import "./index.css";
import App from "./App";
import axios from "axios";
import "./lib/i18n";
import { initMonitoring } from "./lib/monitoring";

initMonitoring();

// In development, say so in the console when the API isn't running (silent when it is)
if (import.meta.env.DEV) {
  axios.get("/healthcheck", { timeout: 3000 }).catch((error: unknown) => {
    console.error("Cannot connect to backend server!", error);
  });
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>
);
