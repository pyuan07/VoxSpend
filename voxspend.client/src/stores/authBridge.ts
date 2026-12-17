import type { User } from "@/types";

export interface AuthBridge {
  getToken: () => string | null;
  isAuthenticated: () => boolean;
  refreshTokens: () => Promise<boolean>;
  markAuthenticated: (user?: User) => void;
  logout: (redirect?: boolean) => Promise<void>;
}

let bridge: AuthBridge | null = null;

/**
 * Registers the active auth/token store adapter so leaf modules (apiClient, useTokenStore)
 * can coordinate without circular imports.
 */
export function registerAuthBridge(adapter: AuthBridge): void {
  bridge = adapter;
}

export function getAuthBridge(): AuthBridge | null {
  return bridge;
}
