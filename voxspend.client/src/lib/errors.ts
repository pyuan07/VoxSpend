import axios from "axios";

/**
 * Returns `error.message` when the thrown value has a non-empty string message, otherwise `fallback`
 * (also for an axios request that got no response).
 */
export function getErrorMessage(error: unknown, fallback: string): string {
  // No response (offline, server down, timeout): axios's own text ("Network Error") isn't for users.
  if (axios.isAxiosError(error) && !error.response) {
    return fallback;
  }
  if (typeof error === "object" && error !== null && "message" in error) {
    const { message } = error as { message: unknown };
    if (typeof message === "string" && message) {
      return message;
    }
  }
  return fallback;
}

/** Returns the HTTP status of an Axios error response, if any. */
export function getErrorStatus(error: unknown): number | undefined {
  if (axios.isAxiosError(error)) {
    return error.response?.status;
  }
  if (typeof error === "object" && error !== null && "status" in error) {
    const { status } = error as { status: unknown };
    if (typeof status === "number") return status;
  }
  return undefined;
}
