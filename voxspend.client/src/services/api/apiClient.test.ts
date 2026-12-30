import { beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError, type AxiosAdapter, type AxiosResponse, type InternalAxiosRequestConfig } from "axios";
import i18n from "@/lib/i18n";

vi.mock("@/config/mobile.config", () => ({ getBackendUrl: () => "/api" }));
vi.mock("@/lib/monitoring", () => ({ reportApiError: vi.fn() }));

const refreshTokens = vi.fn();
const authState: { token: string | null; isAuthenticated?: boolean; refreshTokens: () => Promise<boolean> } = {
  token: null,
  refreshTokens: () => refreshTokens(),
};
vi.mock("@/stores/authBridge", () => ({
  getAuthBridge: () => ({
    getToken: () => authState.token,
    isAuthenticated: () => authState.isAuthenticated ?? true,
    refreshTokens: () => authState.refreshTokens(),
    markAuthenticated: vi.fn(),
    logout: vi.fn(),
  }),
}));

const { default: apiClient } = await import("./apiClient");

/** `whileInFlight` runs after the request is sent and before its reply arrives. */
type Reply = { status: number; data?: unknown; whileInFlight?: () => void };
const sent: InternalAxiosRequestConfig[] = [];
// The Authorization header each request went out with (the retry reuses and changes the same config object)
const sentAuth: string[] = [];
let replies: Reply[] = [];

/** Answers requests from `replies` in order, the way axios' own adapter would (status ≥ 400 rejects). */
const adapter: AxiosAdapter = async (config) => {
  sent.push(config);
  sentAuth.push(String(config.headers["Authorization"] ?? ""));
  const reply = replies.shift() ?? { status: 200, data: { success: true, data: null } };
  reply.whileInFlight?.();
  const response = { data: reply.data, status: reply.status, statusText: "", headers: {}, config } as AxiosResponse;
  if (reply.status >= 400) {
    throw Object.assign(new Error(`Request failed with status code ${reply.status}`), {
      isAxiosError: true,
      config,
      response,
    });
  }
  return response;
};

describe("apiClient", () => {
  beforeEach(() => {
    apiClient.defaults.adapter = adapter;
    sent.length = 0;
    sentAuth.length = 0;
    replies = [];
    authState.token = null;
    refreshTokens.mockReset();
    vi.spyOn(console, "error").mockImplementation(() => {});
  });

  it("sends the access token and the client header the cookie endpoints require", async () => {
    authState.token = "abc";
    await apiClient.get("/accounts");
    expect(sentAuth[0]).toBe("Bearer abc");
    expect(sent[0].headers["X-VoxSpend-Client"]).toBe("web");
  });

  it("unwraps the ApiResponse envelope", async () => {
    replies = [{ status: 200, data: { success: true, data: [1, 2] } }];
    await expect(apiClient.get("/x")).resolves.toMatchObject({ data: [1, 2] });
  });

  it("never shows axios's own error text", async () => {
    replies = [{ status: 502, data: "Bad gateway" }];
    await expect(apiClient.get("/x")).rejects.toThrow(i18n.t("ui.common.serverProblem"));

    apiClient.defaults.adapter = () => Promise.reject(new AxiosError("Network Error", "ERR_NETWORK"));
    await expect(apiClient.get("/x")).rejects.toThrow(i18n.t("ui.common.noConnection"));
  });

  it("asks to check the values when the API's validation refuses them", async () => {
    replies = [{ status: 400, data: { title: "One or more validation errors occurred.", errors: { Notes: ["Too long"] } } }];
    await expect(apiClient.get("/x")).rejects.toThrow(i18n.t("ui.common.checkInput"));
  });

  it("keeps the message the server wrote", async () => {
    replies = [{ status: 400, data: { success: false, message: "Name is taken" } }];
    await expect(apiClient.get("/x")).rejects.toThrow("Name is taken");
  });

  it("shows the server's message in the app's language", async () => {
    await i18n.changeLanguage("zh-CN");
    replies = [{ status: 404, data: { success: false, message: "Tag not found" } }];
    await expect(apiClient.get("/x")).rejects.toThrow("找不到这个标签，可能已被删除。");
    await i18n.changeLanguage("en");
  });

  it("turns an unsuccessful envelope into an error with its message", async () => {
    replies = [{ status: 200, data: { success: false, message: "Nope" } }];
    await expect(apiClient.get("/x")).rejects.toThrow("Nope");
  });

  it("passes a 201 without an envelope through unchanged", async () => {
    replies = [{ status: 201, data: { id: 7 } }];
    await expect(apiClient.post("/x")).resolves.toMatchObject({ data: { id: 7 } });
  });

  it("surfaces the API's error message", async () => {
    replies = [{ status: 400, data: { message: "Amount must be positive" } }];
    await expect(apiClient.post("/x")).rejects.toThrow("Amount must be positive");
  });

  it("refreshes once after a 401 and retries with the new token", async () => {
    authState.token = "old";
    refreshTokens.mockImplementation(async () => {
      authState.token = "new";
      return true;
    });
    replies = [{ status: 401 }, { status: 200, data: { success: true, data: "ok" } }];

    await expect(apiClient.get("/accounts")).resolves.toMatchObject({ data: "ok" });
    expect(refreshTokens).toHaveBeenCalledTimes(1);
    expect(sentAuth).toEqual(["Bearer old", "Bearer new"]);
  });

  it("retries with a token issued meanwhile instead of rotating the cookie again", async () => {
    authState.token = "old";
    // The request goes out with "old"; a reload's own refresh finishes before the 401 comes back
    replies = [
      { status: 401, whileInFlight: () => (authState.token = "fresh") },
      { status: 200, data: { success: true, data: "ok" } },
    ];

    await expect(apiClient.get("/accounts")).resolves.toMatchObject({ data: "ok" });
    expect(refreshTokens).not.toHaveBeenCalled();
    expect(sentAuth).toEqual(["Bearer old", "Bearer fresh"]);
  });

  it("does not retry a second 401", async () => {
    authState.token = "old";
    refreshTokens.mockImplementation(async () => {
      authState.token = "new";
      return true;
    });
    replies = [{ status: 401 }, { status: 401, data: { message: "Still no" } }];

    await expect(apiClient.get("/accounts")).rejects.toThrow("Still no");
    expect(refreshTokens).toHaveBeenCalledTimes(1);
    expect(sent).toHaveLength(2);
  });

  it("gives up when the refresh fails", async () => {
    authState.token = "old";
    refreshTokens.mockResolvedValue(false);
    replies = [{ status: 401, data: { message: "Session expired" } }];

    await expect(apiClient.get("/accounts")).rejects.toThrow("Session expired");
    expect(sent).toHaveLength(1);
  });

  it("preserves AxiosError response status when server sends an error message", async () => {
    authState.token = "old";
    refreshTokens.mockResolvedValue(false);
    replies = [{ status: 401, data: { message: "Session expired" } }];

    await expect(apiClient.get("/accounts")).rejects.toMatchObject({
      message: "Session expired",
      isAxiosError: true,
      response: { status: 401 },
    });
  });

  it("does not refresh a stale 401 when already signed out with no token", async () => {
    authState.token = null;
    (authState as { isAuthenticated?: boolean }).isAuthenticated = false;
    replies = [{ status: 401, data: { message: "Unauthorized" } }];

    await expect(apiClient.get("/accounts")).rejects.toThrow("Unauthorized");
    expect(refreshTokens).not.toHaveBeenCalled();
    delete (authState as { isAuthenticated?: boolean }).isAuthenticated;
  });

  it("passes Blob responses through without ApiResponse unwrapping", async () => {
    const blob = new Blob(["a,b\n1,2"], { type: "text/csv" });
    replies = [{ status: 200, data: blob }];
    await expect(apiClient.get("/transactions/export/csv", { responseType: "blob" })).resolves.toMatchObject({
      data: blob,
    });
  });

  it.each(["/auth/login", "/auth/refresh-token", "/auth/logout", "/auth/change-password", "/auth/google/callback?code=x"])(
    "never refreshes for %s",
    async (url) => {
      replies = [{ status: 401, data: { message: "Invalid credentials" } }];
      await expect(apiClient.post(url)).rejects.toThrow("Invalid credentials");
      expect(refreshTokens).not.toHaveBeenCalled();
    }
  );
});
