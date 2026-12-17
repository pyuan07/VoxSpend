import { describe, expect, it } from "vitest";
import { AxiosError, AxiosHeaders, type AxiosResponse, type InternalAxiosRequestConfig } from "axios";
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

    it("falls back when an axios request got no response", () => {
      expect(getErrorMessage(new AxiosError("Network Error", "ERR_NETWORK"), "Fallback")).toBe("Fallback");
    });

    it("keeps the server message of an axios error with a response", () => {
      const response = { status: 400, statusText: "", headers: {}, config: { headers: new AxiosHeaders() }, data: {} };
      const error = new AxiosError("Budget exists", "ERR_BAD_REQUEST", undefined, undefined, response);
      expect(getErrorMessage(error, "Fallback")).toBe("Budget exists");
      expect(getErrorStatus(error)).toBe(400);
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
