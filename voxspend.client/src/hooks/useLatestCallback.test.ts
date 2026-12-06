import { renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { useLatestCallback } from "./useLatestCallback";

describe("useLatestCallback", () => {
  it("keeps the same function identity across renders", () => {
    const { result, rerender } = renderHook(({ n }) => useLatestCallback(() => n), { initialProps: { n: 1 } });
    const first = result.current;
    rerender({ n: 2 });
    expect(result.current).toBe(first);
  });

  it("always calls the latest function", () => {
    const { result, rerender } = renderHook(({ n }) => useLatestCallback((x: number) => x + n), {
      initialProps: { n: 1 },
    });
    expect(result.current(10)).toBe(11);
    rerender({ n: 5 });
    expect(result.current(10)).toBe(15);
  });
});
