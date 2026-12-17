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
 * - If the frontend (`voxspend.example.com`) called the API host (`your-api.azurewebsites.net`)
 *   directly, that cookie would be cross-site (`SameSite=None`), which Safari ITP and
 *   browsers blocking third-party cookies drop on every reload.
 * - Proxying `/api/*` under the frontend's own origin makes the refresh cookie first-party,
 *   allowing `Auth__RefreshCookieSameSite=Lax` in Azure and keeping hosting $0/month.
 */

interface Env {
  /** Upstream backend origin, configured via `vars.API_ORIGIN` in wrangler.jsonc or Cloudflare dashboard. */
  API_ORIGIN?: string;
  /** Optional shared proxy secret sent as X-VoxSpend-Proxy-Secret when configured. */
  PROXY_SECRET?: string;
  /** Static assets binding created by `assets.binding = "ASSETS"` in wrangler.jsonc. */
  ASSETS: {
    fetch(request: Request): Promise<Response>;
  };
}

type WorkerRequestInit = RequestInit & {
  cf?: {
    cacheTtl?: number;
    cacheEverything?: boolean;
  };
};

function resolveApiOrigin(rawOrigin?: string): string | null {
  const trimmed = rawOrigin?.trim();
  if (!trimmed) return null;
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol !== "http:" && parsed.protocol !== "https:") return null;
    return parsed.origin;
  } catch {
    return null;
  }
}

const STRIPPED_REQUEST_HEADERS = [
  "host",
  "x-forwarded-for",
  "x-forwarded-host",
  "x-forwarded-proto",
  "x-original-url",
  "x-rewrite-url",
  "x-voxspend-proxy-secret",
  "connection",
  "keep-alive",
  "proxy-authenticate",
  "proxy-authorization",
  "te",
  "trailers",
  "transfer-encoding",
  "upgrade",
];

function isProxiedPath(pathname: string): boolean {
  return (
    pathname === "/api" ||
    pathname.startsWith("/api/") ||
    pathname === "/healthcheck"
  );
}

function hasPathTraversal(pathname: string): boolean {
  if (pathname.includes("\\") || pathname.includes("\0")) return true;
  const segments = pathname.split("/");
  return segments.some((s) => s === "." || s === "..");
}

function jsonError(status: number, message: string): Response {
  return new Response(JSON.stringify({ success: false, message }), {
    status,
    headers: {
      "Content-Type": "application/json",
      "Cache-Control": "private, no-store",
      "X-Content-Type-Options": "nosniff",
      "X-Frame-Options": "DENY",
      "Referrer-Policy": "no-referrer",
      "Content-Security-Policy": "default-src 'none'; frame-ancestors 'none'",
    },
  });
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    const url = new URL(request.url);

    let decodedPath: string;
    try {
      decodedPath = decodeURIComponent(url.pathname);
    } catch {
      return isProxiedPath(url.pathname) ? jsonError(400, "Invalid request path") : env.ASSETS.fetch(request);
    }

    if (hasPathTraversal(url.pathname) || hasPathTraversal(decodedPath)) {
      return isProxiedPath(url.pathname) ? jsonError(400, "Invalid request path") : env.ASSETS.fetch(request);
    }

    if (!isProxiedPath(url.pathname) || !isProxiedPath(decodedPath)) {
      return env.ASSETS.fetch(request);
    }

    const origin = resolveApiOrigin(env.API_ORIGIN);
    if (!origin) {
      return jsonError(503, "API origin is not configured");
    }
    const targetUrl = `${origin}${url.pathname}${url.search}`;

    // Strip host, hop-by-hop, and client-spoofable forwarding headers before proxying to Azure App Service.
    const headers = new Headers(request.headers);
    for (const name of STRIPPED_REQUEST_HEADERS) {
      headers.delete(name);
    }

    headers.set("X-Forwarded-Proto", "https");
    headers.set("X-Forwarded-Host", url.host);

    const clientIp = request.headers.get("cf-connecting-ip");
    if (clientIp) {
      headers.set("X-Forwarded-For", clientIp);
    }
    if (env.PROXY_SECRET) {
      headers.set("X-VoxSpend-Proxy-Secret", env.PROXY_SECRET);
    }

    const init: WorkerRequestInit = {
      method: request.method,
      headers,
      // Forward redirects directly to the browser instead of following them inside the Worker.
      redirect: "manual",
      cf: {
        cacheTtl: 0,
        cacheEverything: false,
      },
    };

    if (request.method !== "GET" && request.method !== "HEAD") {
      init.body = request.body;
    }

    let upstream: Response;
    try {
      upstream = await fetch(targetUrl, init);
    } catch {
      return jsonError(502, "Upstream service temporarily unavailable");
    }

    const responseHeaders = new Headers(upstream.headers);
    const location = responseHeaders.get("Location");
    if (location?.startsWith(origin)) {
      responseHeaders.set("Location", `${url.origin}${location.slice(origin.length)}`);
    }

    responseHeaders.set("Cache-Control", "private, no-store");
    responseHeaders.set("X-Content-Type-Options", "nosniff");
    responseHeaders.set("X-Frame-Options", "DENY");
    responseHeaders.set("Referrer-Policy", "no-referrer");
    responseHeaders.set("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'");

    return new Response(upstream.body, {
      status: upstream.status,
      statusText: upstream.statusText,
      headers: responseHeaders,
    });
  },
};
