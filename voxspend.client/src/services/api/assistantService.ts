import apiClient from "./apiClient";

export type AssistantColumnKind = "text" | "money" | "number" | "date" | "percent";

export interface AssistantColumn {
  key: string;
  kind: AssistantColumnKind;
}

export type AssistantCell = string | number | null;

/** The result of the last query the assistant ran. Money columns are in `currency` (the user's default). */
export interface AssistantTable {
  tool: string;
  currency: string;
  columns: AssistantColumn[];
  rows: Record<string, AssistantCell>[];
}

export interface AssistantChart {
  type: "bar";
  labelKey: string;
  valueKey: string;
}

export interface AssistantAnswer {
  answer: string;
  data?: AssistantTable | null;
  chart?: AssistantChart | null;
}

/** Ask a question about your own records. The server only lets the AI run fixed, read-only queries. */
export const askAssistant = async (question: string): Promise<AssistantAnswer> => {
  const response = await apiClient.post(
    "/assistant/ask",
    { question, timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone },
    { timeout: 90000 }
  );
  return response.data as AssistantAnswer;
};
