/**
 * Where the API lives.
 *
 * - Web (dev and production): the same-origin `/api`. Locally the Vite dev server proxies it to the API;
 *   in production the Cloudflare Worker (`worker/index.ts`) does, which keeps the refresh cookie first-party.
 * - Capacitor app: there is no same-origin server, so `VITE_API_BASE_URL` must be an absolute URL
 *   (see `.env.mobile.example`).
 *
 * `VITE_API_BASE_URL` always wins when set.
 */
export const DEFAULT_API_BASE_URL = '/api';

export const getBackendUrl = (): string =>
  import.meta.env.VITE_API_BASE_URL || DEFAULT_API_BASE_URL;
