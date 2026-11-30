import { describe, expect, it } from "vitest";
import { readableTextColor } from "./utils";

const DARK = "#111827";
const WHITE = "#ffffff";

describe("readableTextColor", () => {
  it.each([
    ["#F59E0B", DARK], // amber
    ["#84CC16", DARK], // lime
    ["#0EA5E9", DARK], // sky
    ["#ffffff", DARK],
    ["#6366F1", WHITE], // indigo
    ["#EF4444", DARK], // red-500: dark text reads better (4.6:1 vs 3.8:1)
    ["#DC2626", WHITE], // red-600
    ["#000000", WHITE],
  ])("picks the more readable text colour on %s", (background, expected) => {
    expect(readableTextColor(background)).toBe(expected);
  });

  it("accepts 3-digit colours and missing #", () => {
    expect(readableTextColor("#fff")).toBe(DARK);
    expect(readableTextColor("000")).toBe(WHITE);
  });

  it("falls back to white for anything that isn't a hex colour", () => {
    expect(readableTextColor(undefined)).toBe(WHITE);
    expect(readableTextColor(null)).toBe(WHITE);
    expect(readableTextColor("rgb(0,0,0)")).toBe(WHITE);
    expect(readableTextColor("#12345")).toBe(WHITE);
  });
});
