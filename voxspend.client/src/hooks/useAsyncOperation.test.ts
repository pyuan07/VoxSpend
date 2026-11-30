import { describe, expect, it } from "vitest";
import { act, renderHook } from "@testing-library/react";
import { useAsyncOperation } from "./useAsyncOperation";

const deferred = <T,>() => {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((r) => (resolve = r));
  return { promise, resolve };
};

describe("useAsyncOperation", () => {
  it("keeps only the latest result when calls overlap (e.g. stepping quickly through months)", async () => {
    const { result } = renderHook(() => useAsyncOperation<string>());
    const slow = deferred<string>();
    const fast = deferred<string>();

    let first!: Promise<string>;
    let second!: Promise<string>;
    act(() => {
      first = result.current.execute(() => slow.promise);
      second = result.current.execute(() => fast.promise);
    });

    await act(async () => {
      fast.resolve("November");
      await second;
    });
    expect(result.current.data).toBe("November");
    expect(result.current.loading).toBe(false);

    await act(async () => {
      slow.resolve("October");
      await first;
    });
    expect(result.current.data).toBe("November");
  });

  it("reports the error of the latest call and rethrows it", async () => {
    const { result } = renderHook(() => useAsyncOperation<string>());
    await act(async () => {
      await expect(result.current.execute(() => Promise.reject(new Error("Boom")))).rejects.toThrow("Boom");
    });
    expect(result.current.error).toBe("Boom");
    expect(result.current.loading).toBe(false);
  });

  it("ignores the error of a call that has been superseded", async () => {
    const { result } = renderHook(() => useAsyncOperation<string>());
    const failing = deferred<string>();
    let first!: Promise<string>;
    act(() => {
      first = result.current.execute(() => failing.promise.then(() => Promise.reject(new Error("stale"))));
    });
    await act(async () => {
      await result.current.execute(() => Promise.resolve("fresh"));
    });
    await act(async () => {
      failing.resolve("");
      await first.catch(() => undefined);
    });
    expect(result.current.error).toBeNull();
    expect(result.current.data).toBe("fresh");
  });
});
