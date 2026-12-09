import { AxiosError, type AxiosResponse } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";

const post = vi.fn();
const get = vi.fn();
vi.mock("./apiClient", () => ({
  default: {
    post: (...args: unknown[]) => post(...args),
    get: (...args: unknown[]) => get(...args),
  },
}));

const { default: authService } = await import("./authService");

const httpError = (status: number) =>
  new AxiosError("Request failed", "ERR_BAD_REQUEST", undefined, undefined, { status } as AxiosResponse);

beforeEach(() => {
  post.mockReset();
  get.mockReset();
});

describe("authService.changePassword", () => {
  it("posts to the change-password endpoint", async () => {
    post.mockResolvedValueOnce({ data: null });
    const body = { currentPassword: "Old-pass1", newPassword: "New-pass2", confirmPassword: "New-pass2" };
    await authService.changePassword(body);
    expect(post).toHaveBeenCalledWith("/auth/change-password", body);
  });

  it("lets a server error reach the form", async () => {
    post.mockRejectedValueOnce(new Error("Current password is incorrect"));
    await expect(
      authService.changePassword({ currentPassword: "x", newPassword: "New-pass2", confirmPassword: "New-pass2" })
    ).rejects.toThrow("Current password is incorrect");
  });
});

describe("authService sign-in", () => {
  it("logs in and returns the token response", async () => {
    post.mockResolvedValueOnce({ data: { token: "jwt" } });
    await expect(authService.login({ email: "a@b.c", password: "p" } as never)).resolves.toEqual({ token: "jwt" });
    expect(post).toHaveBeenCalledWith("/auth/login", { email: "a@b.c", password: "p" });
  });

  it("registers", async () => {
    post.mockResolvedValueOnce({ data: null });
    const body = { email: "a@b.c" } as never;
    await authService.register(body);
    expect(post).toHaveBeenCalledWith("/auth/register", body);
  });

  it("refreshes through the cookie endpoint", async () => {
    post.mockResolvedValueOnce({ data: { token: "new" } });
    await expect(authService.refreshToken()).resolves.toEqual({ token: "new" });
    expect(post).toHaveBeenCalledWith("/auth/refresh-token");
  });

  it("ignores a failed logout request", async () => {
    vi.spyOn(console, "warn").mockImplementation(() => {});
    post.mockRejectedValueOnce(new Error("offline"));
    await expect(authService.logout()).resolves.toBeUndefined();
    expect(post).toHaveBeenCalledWith("/auth/logout");
  });

  it("reports whether the token is still valid", async () => {
    get.mockResolvedValueOnce({ data: null });
    await expect(authService.validateToken()).resolves.toBe(true);
    get.mockRejectedValueOnce(httpError(401));
    await expect(authService.validateToken()).resolves.toBe(false);
  });
});

describe("authService password reset", () => {
  it("reports success for forgot-password and reset-password", async () => {
    post.mockResolvedValue({ data: null });
    await expect(authService.forgotPassword({ email: "a@b.c" } as never)).resolves.toMatchObject({ success: true });
    await expect(authService.resetPassword({ token: "t" } as never)).resolves.toMatchObject({ success: true });
    expect(post).toHaveBeenCalledWith("/auth/forgot-password", { email: "a@b.c" });
    expect(post).toHaveBeenCalledWith("/auth/reset-password", { token: "t" });
  });

  it("returns the server's message on failure, or a fallback", async () => {
    post.mockRejectedValueOnce(new Error("Too many requests"));
    await expect(authService.forgotPassword({} as never)).resolves.toEqual({
      success: false,
      message: "Too many requests",
    });
    post.mockRejectedValueOnce("boom");
    await expect(authService.forgotPassword({} as never)).resolves.toEqual({
      success: false,
      message: "Failed to process password reset request",
    });
    post.mockRejectedValueOnce(new Error("Token expired"));
    await expect(authService.resetPassword({} as never)).resolves.toEqual({ success: false, message: "Token expired" });
    post.mockRejectedValueOnce(null);
    await expect(authService.resetPassword({} as never)).resolves.toEqual({
      success: false,
      message: "Failed to reset password",
    });
  });
});

describe.each([
  { name: "Google", url: "getGoogleAuthUrl", callback: "handleGoogleCallback", link: "linkGoogleAccount", path: "google" },
  { name: "Microsoft", url: "getMicrosoftAuthUrl", callback: "handleMicrosoftCallback", link: "linkMicrosoftAccount", path: "microsoft" },
] as const)("authService $name OAuth", ({ name, url, callback, link, path }) => {
  it("encodes the redirect URI and state in the sign-in URL request", async () => {
    get.mockResolvedValueOnce({ data: "https://provider.example/auth?x=1" });
    await expect(authService[url]("https://app.example/login?a=1&b=2", "g.a b")).resolves.toBe(
      "https://provider.example/auth?x=1"
    );
    expect(get).toHaveBeenCalledWith(
      `/auth/${path}/url?redirectUri=${encodeURIComponent("https://app.example/login?a=1&b=2")}&state=g.a%20b`
    );
  });

  it("rejects a sign-in URL response that isn't a string", async () => {
    get.mockResolvedValueOnce({ data: { url: "x" } });
    await expect(authService[url]("r", "s")).rejects.toThrow(`Invalid ${name} auth URL response from server`);
    get.mockResolvedValueOnce({ data: "" });
    await expect(authService[url]("r", "s")).rejects.toThrow(`Invalid ${name} auth URL response from server`);
  });

  it.each([404, 501])("says the provider isn't configured on a %i", async (status) => {
    get.mockRejectedValueOnce(httpError(status));
    await expect(authService[url]("r", "s")).rejects.toThrow(`${name} authentication is not configured on this server`);
    post.mockRejectedValueOnce(httpError(status));
    await expect(authService[callback]("c", "r")).rejects.toThrow(
      `${name} authentication is not configured on this server`
    );
  });

  it("passes other errors through unchanged", async () => {
    const serverError = httpError(500);
    get.mockRejectedValueOnce(serverError);
    await expect(authService[url]("r", "s")).rejects.toBe(serverError);
    const refused = new Error("This sign-in was refused");
    post.mockRejectedValueOnce(refused);
    await expect(authService[callback]("c", "r")).rejects.toBe(refused);
  });

  it("exchanges the code on the callback", async () => {
    post.mockResolvedValueOnce({ data: { token: "jwt" } });
    await expect(authService[callback]("code", "https://app.example/login")).resolves.toEqual({ token: "jwt" });
    expect(post).toHaveBeenCalledWith(`/auth/${path}/callback`, { code: "code", redirectUri: "https://app.example/login" });
  });

  it("links the account and reports the outcome", async () => {
    post.mockResolvedValueOnce({ data: null });
    await expect(authService[link]("code", "r")).resolves.toEqual({
      success: true,
      message: `${name} account linked successfully`,
    });
    expect(post).toHaveBeenCalledWith(`/auth/${path}/link`, { code: "code", redirectUri: "r" });

    post.mockRejectedValueOnce(new Error("Already linked to another user"));
    await expect(authService[link]("code", "r")).resolves.toEqual({
      success: false,
      message: "Already linked to another user",
    });
    post.mockRejectedValueOnce("x");
    await expect(authService[link]("code", "r")).resolves.toEqual({
      success: false,
      message: `Failed to link ${name} account`,
    });
  });
});
