import { describe, expect, it } from "vitest";
import { AxiosError, AxiosHeaders, type AxiosResponse, type InternalAxiosRequestConfig } from "axios";
import { getErrorMessage, getErrorStatus, isAiDailyLimitError } from "./errors";
import i18n from "./i18n";

describe("errors", () => {
  describe("getErrorMessage", () => {
    it("returns non-empty string messages from Error or plain objects", () => {
      expect(getErrorMessage(new Error("Boom"), "Fallback")).toBe("Boom");
      expect(getErrorMessage({ message: "Custom message" }, "Fallback")).toBe("Custom message");
    });

    it("falls back when message is empty, non-string, or object is null/primitive", () => {
      expect(getErrorMessage({ message: "" }, "Fallback")).toBe("Fallback");
      expect(getErrorMessage({ message: 123 }, "Fallback")).toBe("Fallback");
      expect(getErrorMessage(null, "Fallback")).toBe("Fallback");
      expect(getErrorMessage("raw string", "Fallback")).toBe("Fallback");
    });

    it("falls back when an axios request got no response", () => {
      expect(getErrorMessage(new AxiosError("Network Error", "ERR_NETWORK"), "Fallback")).toBe("Fallback");
    });

    it("keeps the server message of an axios error with a response", () => {
      const response = { status: 400, statusText: "", headers: {}, config: { headers: new AxiosHeaders() }, data: {} };
      const error = new AxiosError("Budget exists", "ERR_BAD_REQUEST", undefined, undefined, response);
      expect(getErrorMessage(error, "Fallback")).toBe("Budget exists");
      expect(getErrorStatus(error)).toBe(400);
    });

    it("explains the daily AI limit in the user's language instead of the server text", () => {
      const limited = (errorCode: string) => new AxiosError("server text", "ERR_BAD_REQUEST", undefined, undefined,
        { status: 429, statusText: "", headers: {}, config: { headers: new AxiosHeaders() }, data: { errorCode } });

      expect(isAiDailyLimitError(limited("AI_DAILY_LIMIT"))).toBe(true);
      expect(getErrorMessage(limited("AI_DAILY_LIMIT"), "Fallback")).toBe(i18n.t("aiDailyLimitReached"));
      expect(i18n.t("aiDailyLimitReached")).toContain("00:00");
      expect(isAiDailyLimitError(limited("RATE_LIMITED"))).toBe(false);
      expect(isAiDailyLimitError(new Error("AI_DAILY_LIMIT"))).toBe(false);
    });
  });

  describe("getErrorStatus", () => {
    it("extracts status from AxiosError responses", () => {
      const err = {
        isAxiosError: true,
        response: { status: 422, data: null, statusText: "", headers: {}, config: {} as InternalAxiosRequestConfig } as AxiosResponse,
      };
      expect(getErrorStatus(err)).toBe(422);
    });

    it("extracts numeric status from plain error objects and ignores invalid values", () => {
      expect(getErrorStatus({ status: 429 })).toBe(429);
      expect(getErrorStatus({ status: "429" })).toBeUndefined();
      expect(getErrorStatus(null)).toBeUndefined();
      expect(getErrorStatus(new Error("no status"))).toBeUndefined();
    });
  });
});
