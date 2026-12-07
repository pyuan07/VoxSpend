import { describe, expect, it } from "vitest";
import { renderHook } from "@testing-library/react";
import "@/lib/i18n";
import { isNavActive, useNavGroups } from "./navigation";

describe("navigation", () => {
  it("groups every place into Track, Plan and Organise, once each", () => {
    const { result } = renderHook(() => useNavGroups());
    expect(result.current.map((g) => g.id)).toEqual(["track", "plan", "organise"]);
    const hrefs = result.current.flatMap((g) => g.items.map((i) => i.href));
    expect(hrefs).toEqual([
      "/dashboard",
      "/transactions",
      "/calendar",
      "/recurring",
      "/budgets",
      "/reports",
      "/accounts",
      "/categories",
      "/tags",
      "/assistant",
    ]);
    expect(result.current.every((g) => g.label && !g.label.startsWith("ux."))).toBe(true);
  });

  it("marks a section active for its page and pages nested under it only", () => {
    expect(isNavActive("/recurring", "/recurring")).toBe(true);
    expect(isNavActive("/recurring/42", "/recurring")).toBe(true);
    expect(isNavActive("/recurringx", "/recurring")).toBe(false);
    expect(isNavActive("/dashboard", "/transactions")).toBe(false);
  });
});
