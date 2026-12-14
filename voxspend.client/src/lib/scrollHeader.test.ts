import { describe, expect, it } from "vitest";
import { headerHiddenAfterScroll } from "./scrollHeader";

describe("headerHiddenAfterScroll", () => {
  it("hides while scrolling down and shows on scrolling up", () => {
    expect(headerHiddenAfterScroll(200, 260, false)).toBe(true);
    expect(headerHiddenAfterScroll(260, 200, true)).toBe(false);
  });

  it("keeps its state for small moves", () => {
    expect(headerHiddenAfterScroll(200, 205, true)).toBe(true);
    expect(headerHiddenAfterScroll(200, 195, false)).toBe(false);
  });

  it("is always shown near the top", () => {
    expect(headerHiddenAfterScroll(0, 40, false)).toBe(false);
    expect(headerHiddenAfterScroll(300, 10, true)).toBe(false);
  });

  it("takes custom limits", () => {
    expect(headerHiddenAfterScroll(100, 103, false, { threshold: 2, revealWithin: 0 })).toBe(true);
  });
});
