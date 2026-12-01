import { describe, expect, it } from "vitest";
import { SWIPE_ACTIONS_WIDTH as W, dragOffset, isHorizontalSwipe, shouldOpen } from "./swipe";

describe("swipe", () => {
  it("drags between closed and open, rubber-banding past open", () => {
    expect(dragOffset(0, 30)).toBe(0);
    expect(dragOffset(0, -50)).toBe(-50);
    expect(dragOffset(-W, 40)).toBe(-W + 40);
    expect(dragOffset(0, -W - 40)).toBe(-W - 10);
  });

  it("snaps open past half-way or on a quick left flick", () => {
    expect(shouldOpen(-W / 2 - 1, 0)).toBe(true);
    expect(shouldOpen(-W / 2 + 1, 0)).toBe(false);
    expect(shouldOpen(-10, -1)).toBe(true);
    expect(shouldOpen(-W, 1)).toBe(false);
  });

  it("waits for the slop, then tells a swipe from a scroll", () => {
    expect(isHorizontalSwipe(3, 2)).toBeNull();
    expect(isHorizontalSwipe(-20, 5)).toBe(true);
    expect(isHorizontalSwipe(4, 20)).toBe(false);
  });
});
