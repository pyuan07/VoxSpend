import apiClient from "./apiClient";

/** A saved key as the API returns it: never the key itself, only its last characters. */
export interface UserAiKey {
  provider: string;
  keyHint: string;
  modelName: string | null;
  effectiveModel: string;
  isDefault: boolean;
  updatedAt: string;
}

export interface UserAiSettings {
  /** False when the server has no ApiKeyEncryption key: users can't save their own keys */
  userKeysEnabled: boolean;
  /** True when requests without a user key can use the server's AI */
  serverAiAvailable: boolean;
  providers: { name: string; defaultModel: string }[];
  keys: UserAiKey[];
  /** Free requests a day on the built-in AI (UTC day); null when it isn't limited */
  dailyLimit: number | null;
  /** Requests on the built-in AI so far today */
  usedToday: number;
}

export interface SaveUserAiKeyRequest {
  apiKey: string;
  modelName?: string;
  makeDefault?: boolean;
}

/** Display names for the provider ids the API uses */
export const AI_PROVIDER_NAMES: Record<string, string> = {
  openrouter: "OpenRouter",
  openai: "OpenAI",
  anthropic: "Anthropic (Claude)",
  gemini: "Google Gemini",
};

export const aiProviderName = (provider: string) => AI_PROVIDER_NAMES[provider] ?? provider;

/**
 * Free built-in AI requests the user has left today, or null when that doesn't apply: the built-in AI
 * isn't available or isn't limited, or the user has their own key (never limited).
 */
export function builtInRequestsLeft(settings: UserAiSettings): number | null {
  if (!settings.serverAiAvailable || !settings.dailyLimit || settings.keys.length > 0) return null;
  return Math.max(0, settings.dailyLimit - settings.usedToday);
}

const userAiService = {
  getSettings: async (): Promise<UserAiSettings> => {
    const response = await apiClient.get<UserAiSettings>("/user/ai");
    return response.data;
  },

  /** The server checks the key with one tiny request before saving it */
  saveKey: async (provider: string, request: SaveUserAiKeyRequest): Promise<UserAiKey> => {
    const response = await apiClient.put<UserAiKey>(`/user/ai/keys/${encodeURIComponent(provider)}`, request);
    return response.data;
  },

  deleteKey: async (provider: string): Promise<void> => {
    await apiClient.delete(`/user/ai/keys/${encodeURIComponent(provider)}`);
  },

  setDefault: async (provider: string): Promise<void> => {
    await apiClient.post(`/user/ai/keys/${encodeURIComponent(provider)}/default`);
  },
};

export default userAiService;
