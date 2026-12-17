import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const refreshToken = vi.fn();
const validateToken = vi.fn();
vi.mock("../services/api/authService", () => ({
  default: {
    refreshToken: (...args: unknown[]) => refreshToken(...args),
    validateToken: (...args: unknown[]) => validateToken(...args),
  },
}));

const apiClient = { defaults: { headers: { common: {} as Record<string, string> } } };
vi.mock("../services/api/apiClient", () => ({ default: apiClient }));

const logout = vi.fn();
const markAuthenticated = vi.fn();
const authState = { isAuthenticated: false };
vi.mock("./authBridge", () => ({
  getAuthBridge: () => ({
    getToken: () => useTokenStore.getState().token,
    isAuthenticated: () => authState.isAuthenticated,
    refreshTokens: () => useTokenStore.getState().refreshTokens(),
    markAuthenticated: (...args: unknown[]) => markAuthenticated(...args),
    logout: (...args: unknown[]) => logout(...args),
  }),
}));

const { useTokenStore, bumpSessionEpoch } = await import("./useTokenStore");

/** An unsigned JWT whose payload expires `secondsFromNow` from now. */
const jwt = (secondsFromNow: number) =>
  `h.${btoa(JSON.stringify({ exp: Math.floor(Date.now() / 1000) + secondsFromNow }))}.s`;

const state = () => useTokenStore.getState();

describe("token store", () => {
  beforeEach(() => {
    refreshToken.mockReset();
    validateToken.mockReset();
    logout.mockReset();
    markAuthenticated.mockReset();
    authState.isAuthenticated = false;
    apiClient.defaults.headers.common = {};
    state().clearTokenExpiryTimer();
    useTokenStore.setState({ token: null, tokenExpiryTimer: null });
    vi.spyOn(console, "error").mockImplementation(() => {});
  });

  afterEach(() => {
    state().clearTokenExpiryTimer();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it("shares one refresh request between concurrent callers", async () => {
    // Two refreshes with the same cookie would trip the server's reuse detection and sign the user out everywhere
    let resolve!: (value: { token: string }) => void;
    refreshToken.mockReturnValue(new Promise((r) => (resolve = r)));

    const first = state().refreshTokens();
    const second = state().refreshTokens();
    resolve({ token: jwt(600) });

    await expect(Promise.all([first, second])).resolves.toEqual([true, true]);
    expect(refreshToken).toHaveBeenCalledTimes(1);
  });

  it("starts a new request once the previous refresh has finished", async () => {
    refreshToken.mockResolvedValue({ token: jwt(600) });

    await state().refreshTokens();
    await state().refreshTokens();

    expect(refreshToken).toHaveBeenCalledTimes(2);
  });

  it("stores the new token and sends it on API requests", async () => {
    const token = jwt(600);
    refreshToken.mockResolvedValue({ token, user: { id: "u1" } });

    await state().refreshTokens();

    expect(state().token).toBe(token);
    expect(apiClient.defaults.headers.common["Authorization"]).toBe(`Bearer ${token}`);
    await vi.waitFor(() => expect(markAuthenticated).toHaveBeenCalledWith({ id: "u1" }));
  });

  it("signs the user out whenever the refresh fails", async () => {
    const failures = [
      Object.assign(new Error("revoked"), { status: 401 }),
      Object.assign(new Error("forbidden"), { isAxiosError: true, response: { status: 403 } }),
      Object.assign(new Error("service unavailable"), { status: 503 }),
      new Error("network error"),
    ];

    for (const failure of failures) {
      logout.mockClear();
      refreshToken.mockRejectedValueOnce(failure);

      await expect(state().refreshTokens()).resolves.toBe(false);
      expect(logout).toHaveBeenCalledTimes(1);
    }
  });

  it("retries once instead of signing out when another request won the refresh race (409)", async () => {
    refreshToken
      .mockRejectedValueOnce(Object.assign(new Error("conflict"), { status: 409 }))
      .mockResolvedValueOnce({ token: "fresh-token", user: undefined });

    await expect(useTokenStore.getState().refreshTokens()).resolves.toBe(true);

    expect(refreshToken).toHaveBeenCalledTimes(2);
    expect(useTokenStore.getState().token).toBe("fresh-token");
  });

  it("drops an in-flight refresh result when bumpSessionEpoch is called mid-flight", async () => {
    let resolve!: (value: { token: string; user?: { id: string } }) => void;
    refreshToken.mockReturnValue(new Promise((r) => (resolve = r)));

    const pending = state().refreshTokens();
    bumpSessionEpoch();
    resolve({ token: jwt(600), user: { id: "u1" } });

    await expect(pending).resolves.toBe(false);
    expect(state().token).toBeNull();
    expect(markAuthenticated).not.toHaveBeenCalled();
  });

  it("schedules a refresh two minutes before the token expires", async () => {
    vi.useFakeTimers();
    refreshToken.mockResolvedValue({ token: jwt(600) });

    state().setTokenExpiryTimer(jwt(5 * 60));
    vi.advanceTimersByTime(3 * 60 * 1000 - 1000);
    expect(refreshToken).not.toHaveBeenCalled();
    vi.advanceTimersByTime(2000);
    expect(refreshToken).toHaveBeenCalledTimes(1);
  });

  it("schedules nothing for a token that expires within two minutes or can't be read", () => {
    state().setTokenExpiryTimer(jwt(60));
    expect(state().tokenExpiryTimer).toBeNull();
    state().setTokenExpiryTimer("not-a-jwt");
    expect(state().tokenExpiryTimer).toBeNull();
  });

  it("decodes unpadded Base64URL JWT payloads containing - and _", () => {
    const exp = Math.floor(Date.now() / 1000) + 600;
    const rawJson = JSON.stringify({ sub: "subjects?>_~", exp });
    const base64Url = btoa(rawJson).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
    const token = `h.${base64Url}.s`;

    useTokenStore.setState({ token });
    expect(state().isTokenExpired()).toBe(false);
  });

  it("treats a missing, expired or unreadable token as expired", () => {
    expect(state().isTokenExpired()).toBe(true);
    useTokenStore.setState({ token: jwt(-10) });
    expect(state().isTokenExpired()).toBe(true);
    useTokenStore.setState({ token: "garbage" });
    expect(state().isTokenExpired()).toBe(true);
    useTokenStore.setState({ token: jwt(600) });
    expect(state().isTokenExpired()).toBe(false);
  });

  describe("checkAuthStatus", () => {
    it("restores the session from the cookie when signed in without a token (page reload)", async () => {
      authState.isAuthenticated = true;
      refreshToken.mockResolvedValue({ token: jwt(600) });

      await expect(state().checkAuthStatus()).resolves.toBe(true);
      expect(refreshToken).toHaveBeenCalledTimes(1);
    });

    it("signs out quietly when there is no session", async () => {
      await expect(state().checkAuthStatus()).resolves.toBe(false);
      expect(refreshToken).not.toHaveBeenCalled();
      expect(logout).toHaveBeenCalledWith(false);
    });

    it("refreshes an expired token", async () => {
      useTokenStore.setState({ token: jwt(-10) });
      refreshToken.mockResolvedValue({ token: jwt(600) });

      await expect(state().checkAuthStatus()).resolves.toBe(true);
      expect(validateToken).not.toHaveBeenCalled();
    });

    it("keeps a token the server accepts", async () => {
      useTokenStore.setState({ token: jwt(600) });
      validateToken.mockResolvedValue(true);

      await expect(state().checkAuthStatus()).resolves.toBe(true);
      expect(refreshToken).not.toHaveBeenCalled();
      expect(markAuthenticated).toHaveBeenCalledWith();
    });

    it("refreshes when the server rejects the token or can't be asked", async () => {
      useTokenStore.setState({ token: jwt(600) });
      validateToken.mockResolvedValueOnce(false).mockRejectedValueOnce(new Error("offline"));
      refreshToken.mockResolvedValue({ token: jwt(600) });

      await state().checkAuthStatus();
      await state().checkAuthStatus();

      expect(refreshToken).toHaveBeenCalledTimes(2);
    });
  });
});
