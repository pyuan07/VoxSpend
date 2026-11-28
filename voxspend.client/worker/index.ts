/**
 * Cloudflare Worker entry point for VoxSpend.
 *
 * Proxies `/api/*` and `/healthcheck` to the Azure App Service backend while serving
 * the Vite SPA static assets from `env.ASSETS`.
 *
 * Why we do this:
 * - Azure App Service Free (F1) does not support custom domains or custom HTTPS certs.
 * - VoxSpend stores the short-lived JWT access token in memory only and restores sessions
 *   on page reload using an HTTP-only refresh cookie scoped to `/api/auth`.
 * - If the frontend (`voxspend.pyuan07.com`) called Azure (`voxspend.azurewebsites.net`)
 *   directly, that cookie would be cross-site (`SameSite=None`), which Safari ITP and
 *   browsers blocking third-party cookies drop on every reload.
 * - Proxying `/api/*` under the frontend's own origin makes the refresh cookie first-party,
 *   allowing `Auth__RefreshCookieSameSite=Lax` in Azure and keeping hosting $0/month.
 */

interface Env {
  /** Upstream backend origin, configured via `vars.API_ORIGIN` in wrangler.jsonc or Cloudflare dashboard. */
  API_ORIGIN?: string;
  /** Static assets binding created by `assets.binding = "ASSETS"` in wrangler.jsonc. */
  ASSETS: {
    fetch(request: Request): Promise<Response>;
  };
}

const DEFAULT_API_ORIGIN = "https://voxspend.azurewebsites.net";

function isProxiedPath(pathname: string): boolean {
  return (
    pathname === "/api" ||
    pathname.startsWith("/api/") ||
    pathname === "/healthcheck"
  );
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    const url = new URL(request.url);

    if (!isProxiedPath(url.pathname)) {
      return env.ASSETS.fetch(request);
    }

    const origin = (env.API_ORIGIN || DEFAULT_API_ORIGIN).replace(/\/$/, "");
    const targetUrl = `${origin}${url.pathname}${url.search}`;

    // Copy incoming headers but remove `host`: Azure F1 only recognizes its default
    // `*.azurewebsites.net` hostname and returns 404 if it receives the custom domain's Host header.
    const headers = new Headers(request.headers);
    headers.delete("host");

    const init: RequestInit = {
      method: request.method,
      headers,
      // Forward redirects directly to the browser instead of following them inside the Worker.
      redirect: "manual",
    };

    if (request.method !== "GET" && request.method !== "HEAD") {
      init.body = request.body;
    }

    const upstream = await fetch(targetUrl, init);

    // Forward response body, status, and headers (including `Set-Cookie`) verbatim.
    // Because the backend does not set a `Domain` attribute on the refresh cookie,
    // the browser automatically binds it to this Worker's first-party domain.
    return new Response(upstream.body, {
      status: upstream.status,
      statusText: upstream.statusText,
      headers: upstream.headers,
    });
  },
};
