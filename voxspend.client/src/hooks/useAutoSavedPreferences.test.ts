import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useAutoSavedPreferences, type AccountPreferences } from "./useAutoSavedPreferences";

const stored: AccountPreferences = { defaultCurrency: "USD", voiceLanguage: "auto" };

const setup = (save: (p: AccountPreferences) => Promise<void>) => {
  const onSaved = vi.fn();
  const onError = vi.fn();
  // Like the page: a successful save updates the stored values
  const hook = renderHook(({ current }) => useAutoSavedPreferences(current, save, { onSaved, onError }), {
    initialProps: { current: stored },
  });
  return { ...hook, onSaved, onError };
};

describe("useAutoSavedPreferences", () => {
  it("shows the new choice at once and saves it with the other preferences", async () => {
    const save = vi.fn().mockResolvedValue(undefined);
    const { result, onSaved } = setup(save);

    let done: Promise<void>;
    act(() => {
      done = result.current.change({ defaultCurrency: "MYR" });
    });
    expect(result.current.values.defaultCurrency).toBe("MYR");

    await act(() => done);
    expect(save).toHaveBeenCalledWith({ defaultCurrency: "MYR", voiceLanguage: "auto" });
    expect(onSaved).toHaveBeenCalledTimes(1);
  });

  it("goes back to the stored value and reports the error when saving fails", async () => {
    const failure = new Error("offline");
    const { result, onSaved, onError } = setup(vi.fn().mockRejectedValue(failure));

    await act(() => result.current.change({ voiceLanguage: "en" }));

    expect(result.current.values).toEqual(stored);
    expect(onError).toHaveBeenCalledWith(failure);
    expect(onSaved).not.toHaveBeenCalled();
  });

  it("a change made while another is saving is saved after it, and keeps both", async () => {
    let finishFirst = () => {};
    const save = vi
      .fn<(p: AccountPreferences) => Promise<void>>()
      .mockImplementationOnce(() => new Promise((resolve) => (finishFirst = resolve)))
      .mockResolvedValue(undefined);
    const { result } = setup(save);

    await act(async () => void result.current.change({ defaultCurrency: "MYR" }));
    let second: Promise<void>;
    act(() => {
      second = result.current.change({ voiceLanguage: "en" });
    });
    expect(save).toHaveBeenCalledTimes(1);

    finishFirst();
    await act(() => second);
    expect(save).toHaveBeenCalledTimes(2);
    expect(save).toHaveBeenLastCalledWith({ defaultCurrency: "MYR", voiceLanguage: "en" });
  });
});
