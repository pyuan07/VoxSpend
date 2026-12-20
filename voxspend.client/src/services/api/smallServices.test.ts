import { beforeEach, describe, expect, it, vi } from "vitest";

const get = vi.fn();
const post = vi.fn();
const put = vi.fn();
const del = vi.fn();
vi.mock("./apiClient", () => ({
  default: {
    get: (...args: unknown[]) => get(...args),
    post: (...args: unknown[]) => post(...args),
    put: (...args: unknown[]) => put(...args),
    delete: (...args: unknown[]) => del(...args),
  },
}));

const { budgetService } = await import("./budgetService");
const { default: userAiService, aiProviderName, builtInRequestsLeft } = await import("./userAiService");
const { default: recurring } = await import("./recurringTransactionService");

beforeEach(() => {
  [get, post, put, del].forEach((fn) => {
    fn.mockReset();
    fn.mockResolvedValue({ data: { id: 1 } });
  });
});

describe("budgetService", () => {
  it("lists budgets, defaulting to none", async () => {
    get.mockResolvedValueOnce({ data: null });
    await expect(budgetService.getBudgets()).resolves.toEqual([]);
    expect(get).toHaveBeenCalledWith("/budgets");
  });

  it("asks for a month's status in the browser's time zone", async () => {
    await budgetService.getStatus(2026, 3);
    expect(get).toHaveBeenCalledWith("/budgets/status", {
      params: { year: 2026, month: 3, timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone },
    });
  });

  it("leaves the time zone out when Intl can't tell", async () => {
    vi.spyOn(Intl, "DateTimeFormat").mockImplementation(() => {
      throw new Error("no Intl");
    });
    await budgetService.getStatus(2026, 3);
    expect(get).toHaveBeenCalledWith("/budgets/status", { params: { year: 2026, month: 3, timeZone: undefined } });
  });

  it("creates, updates and deletes", async () => {
    const body = { categoryId: 2, amount: 300 };
    await budgetService.createBudget(body);
    expect(post).toHaveBeenCalledWith("/budgets", body);
    await budgetService.updateBudget(9, body);
    expect(put).toHaveBeenCalledWith("/budgets/9", body);
    await budgetService.deleteBudget(9);
    expect(del).toHaveBeenCalledWith("/budgets/9");
  });
});

describe("userAiService", () => {
  it("names known providers and leaves others as they are", () => {
    expect(aiProviderName("anthropic")).toBe("Anthropic (Claude)");
    expect(aiProviderName("mystery")).toBe("mystery");
  });

  it("encodes the provider in every key URL", async () => {
    await userAiService.getSettings();
    expect(get).toHaveBeenCalledWith("/user/ai");
    await userAiService.saveKey("open/ai", { apiKey: "k" });
    expect(put).toHaveBeenCalledWith("/user/ai/keys/open%2Fai", { apiKey: "k" });
    await userAiService.deleteKey("open/ai");
    expect(del).toHaveBeenCalledWith("/user/ai/keys/open%2Fai");
    await userAiService.setDefault("gemini");
    expect(post).toHaveBeenCalledWith("/user/ai/keys/gemini/default");
  });

  describe("builtInRequestsLeft", () => {
    const settings = {
      userKeysEnabled: true,
      serverAiAvailable: true,
      providers: [],
      keys: [],
      dailyLimit: 5,
      usedToday: 2,
    };
    const key = { provider: "openai", keyHint: "1234", modelName: null, effectiveModel: "m", isDefault: true, updatedAt: "" };

    it("counts down from the daily limit and stops at zero", () => {
      expect(builtInRequestsLeft(settings)).toBe(3);
      expect(builtInRequestsLeft({ ...settings, usedToday: 7 })).toBe(0);
    });

    it("is null when there is no limit, no built-in AI, or the user has their own key", () => {
      expect(builtInRequestsLeft({ ...settings, dailyLimit: null })).toBeNull();
      expect(builtInRequestsLeft({ ...settings, serverAiAvailable: false })).toBeNull();
      expect(builtInRequestsLeft({ ...settings, keys: [key] })).toBeNull();
    });
  });
});

describe("recurringTransactionService", () => {
  it("lists rules and pending approvals with the backend's paging names", async () => {
    await recurring.getRecurringTransactions();
    expect(get).toHaveBeenCalledWith("/recurring-transactions", { params: { pageNumber: 1, pageSize: 100 } });
    await recurring.getPendingApprovals();
    expect(get).toHaveBeenCalledWith("/recurring-transactions/pending-approval", {
      params: { pageNumber: 1, pageSize: 100 },
    });
  });

  it("calls the rule and execution endpoints", async () => {
    await recurring.createRecurringTransaction({ amount: 1 } as never);
    expect(post).toHaveBeenCalledWith("/recurring-transactions", { amount: 1 });
    await recurring.updateRecurringTransaction(4, { amount: 2 } as never);
    expect(put).toHaveBeenCalledWith("/recurring-transactions/4", { amount: 2 });
    await recurring.deleteRecurringTransaction(4);
    expect(del).toHaveBeenCalledWith("/recurring-transactions/4");
    await recurring.pauseRecurringTransaction(4);
    expect(post).toHaveBeenCalledWith("/recurring-transactions/4/pause");
    await recurring.resumeRecurringTransaction(4);
    expect(post).toHaveBeenCalledWith("/recurring-transactions/4/resume");
    await recurring.approveExecution(8);
    expect(post).toHaveBeenCalledWith("/recurring-transactions/executions/8/approve", {});
    await recurring.rejectExecution(8, { reason: "dup" } as never);
    expect(post).toHaveBeenCalledWith("/recurring-transactions/executions/8/reject", { reason: "dup" });
  });
});
