/**
 * OAuth "state" handling (login-CSRF protection).
 *
 * Before redirecting to the provider we create a random value, remember it in sessionStorage
 * and send it along. The provider echoes it back on the redirect, and we only exchange the
 * code if it matches what this tab stored. An attacker who tricks the victim into opening a
 * callback URL carrying the attacker's own code cannot know that value, so the sign-in is refused.
 * The provider name is part of the value, which also tells the callback page which provider
 * it came from.
 */
export type OAuthProviderName = "google" | "microsoft";

const STORAGE_KEY = "voxspend.oauth.state";

export function createOAuthState(provider: OAuthProviderName): string {
  const bytes = new Uint8Array(32);
  crypto.getRandomValues(bytes);
  const nonce = Array.from(bytes, (b) => b.toString(16).padStart(2, "0")).join("");
  const state = `${provider}.${nonce}`;
  sessionStorage.setItem(STORAGE_KEY, state);
  return state;
}

/**
 * Returns the provider if `returnedState` matches the stored value, otherwise null.
 * The stored value is single-use: it is cleared whether or not it matches.
 */
export function consumeOAuthState(returnedState: string | null): OAuthProviderName | null {
  const expected = sessionStorage.getItem(STORAGE_KEY);
  sessionStorage.removeItem(STORAGE_KEY);

  if (!expected || !returnedState || expected !== returnedState) {
    return null;
  }

  const provider = expected.split(".", 1)[0];
  return provider === "google" || provider === "microsoft" ? provider : null;
}
