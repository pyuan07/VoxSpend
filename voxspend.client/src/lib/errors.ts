import axios from "axios";

/**
 * Returns `error.message` when the thrown value has a non-empty string message, otherwise `fallback`.
 */
export function getErrorMessage(error: unknown, fallback: string): string {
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
  return axios.isAxiosError(error) ? error.response?.status : undefined;
}
