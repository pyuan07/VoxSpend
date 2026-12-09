// Error monitoring via Sentry. Entirely disabled unless VITE_SENTRY_DSN is set at build time.
// Works for the web build and the Capacitor WebView build alike.
import * as Sentry from "@sentry/react";
import type { Breadcrumb, ErrorEvent } from "@sentry/react";
import axios from "axios";
import { getBackendUrl } from "@/config/mobile.config";

const FILTERED = "[Filtered]";
const SENSITIVE_HEADER = /authorization|cookie|token|referer/i;

let monitoringEnabled = false;

function parseRate(value: string | undefined, fallback: number): number {
  if (value === undefined || value.trim() === "") return fallback;
  const rate = Number(value);
  return Number.isFinite(rate) && rate >= 0 && rate <= 1 ? rate : fallback;
}

/** Drops query string and hash, which can carry reset tokens or OAuth codes. */
export function stripUrlSecrets(url: string): string {
  const start = url.search(/[?#]/);
  if (start < 0) return url;
  return url.slice(0, start) + (url.length - start > 1 ? `?${FILTERED}` : "");
}

function scrubEvent(event: ErrorEvent): ErrorEvent {
  const request = event.request;
  if (request) {
    delete request.data;
    delete request.cookies;
    delete request.query_string;
    if (request.url) request.url = stripUrlSecrets(request.url);
    if (request.headers) {
      for (const name of Object.keys(request.headers)) {
        if (SENSITIVE_HEADER.test(name)) delete request.headers[name];
      }
    }
  }
  // Only the opaque user id may identify the user — never email or username.
  event.user = event.user?.id ? { id: event.user.id } : undefined;
  return event;
}

function scrubBreadcrumb(breadcrumb: Breadcrumb): Breadcrumb | null {
  // Console output can contain transcripts or amounts the app logged while debugging.
  if (breadcrumb.category === "console") return null;
  const data = breadcrumb.data;
  if (data) {
    for (const key of ["url", "from", "to"]) {
      if (typeof data[key] === "string") data[key] = stripUrlSecrets(data[key]);
    }
  }
  return breadcrumb;
}

export function initMonitoring(): void {
  const env = import.meta.env;
  if (!env.VITE_SENTRY_DSN) return;

  const tracesSampleRate = parseRate(env.VITE_SENTRY_TRACES_SAMPLE_RATE, 0);

  Sentry.init({
    dsn: env.VITE_SENTRY_DSN,
    environment: env.VITE_SENTRY_ENVIRONMENT || env.MODE,
    release: env.VITE_SENTRY_RELEASE || undefined,
    // SDK v11's replacement for sendDefaultPii=false: collect no user info, cookies,
    // headers, bodies or query params. beforeSend below scrubs again as a second layer.
    dataCollection: {
      userInfo: false,
      cookies: false,
      httpHeaders: false,
      httpBodies: [],
      urlQueryParams: false,
    },
    sampleRate: parseRate(env.VITE_SENTRY_SAMPLE_RATE, 1),
    tracesSampleRate,
    tracePropagationTargets: [/^\//, getBackendUrl()],
    integrations: tracesSampleRate > 0 ? [Sentry.browserTracingIntegration()] : [],
    beforeSend: scrubEvent,
    beforeBreadcrumb: scrubBreadcrumb,
  });
  monitoringEnabled = true;

  // Imported lazily: the auth store depends on the API client, which depends on this module.
  void import("@/stores/useAuthStore").then(({ useAuthStore }) => {
    const syncUser = (id: string | undefined) => Sentry.setUser(id ? { id } : null);
    syncUser(useAuthStore.getState().user?.id);
    useAuthStore.subscribe((state) => syncUser(state.user?.id));
  });
}

/** Reports an error caught by a React error boundary. */
export function reportRenderError(error: Error, componentStack?: string | null): void {
  if (!monitoringEnabled) return;
  Sentry.captureException(error, { contexts: { react: { componentStack: componentStack ?? "" } } });
}

/** Reports failed API calls, but only server (5xx) and network errors — 4xx are expected. */
export function reportApiError(error: unknown): void {
  if (!monitoringEnabled || !axios.isAxiosError(error) || error.code === axios.AxiosError.ERR_CANCELED) return;

  const status = error.response?.status;
  if (status !== undefined && status < 500) return;

  // Report a plain Error, not the AxiosError: its config holds the Authorization header and
  // the request body, which any integration that serialises error properties would send.
  const apiError = new Error(error.message);
  apiError.name = "ApiError";
  apiError.stack = error.stack;

  Sentry.captureException(apiError, {
    tags: { "api.status": status ?? "network" },
    contexts: {
      api: {
        method: error.config?.method?.toUpperCase() ?? "UNKNOWN",
        url: stripUrlSecrets(error.config?.url ?? ""),
        status: status ?? null,
      },
    },
  });
}
