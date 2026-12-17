import { describe, expect, it } from "vitest";
import type { AxiosResponse, InternalAxiosRequestConfig } from "axios";
import { getErrorMessage, getErrorStatus } from "./errors";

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
