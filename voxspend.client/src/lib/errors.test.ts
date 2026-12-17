import { AxiosError, AxiosHeaders } from "axios";
import { describe, expect, it } from "vitest";
import { getErrorMessage, getErrorStatus } from "./errors";

describe("getErrorMessage", () => {
  it("returns the error's message", () => {
    expect(getErrorMessage(new Error("Name taken"), "fallback")).toBe("Name taken");
  });

  it("uses the fallback for values without a message", () => {
    expect(getErrorMessage("oops", "fallback")).toBe("fallback");
    expect(getErrorMessage(new Error(""), "fallback")).toBe("fallback");
  });

  it("uses the fallback when an axios request got no response", () => {
    expect(getErrorMessage(new AxiosError("Network Error", "ERR_NETWORK"), "fallback")).toBe("fallback");
  });

  it("keeps the (server) message of an axios error with a response", () => {
    const response = { status: 400, statusText: "", headers: {}, config: { headers: new AxiosHeaders() }, data: {} };
    const error = new AxiosError("Budget exists", "ERR_BAD_REQUEST", undefined, undefined, response);
    expect(getErrorMessage(error, "fallback")).toBe("Budget exists");
    expect(getErrorStatus(error)).toBe(400);
  });
});
