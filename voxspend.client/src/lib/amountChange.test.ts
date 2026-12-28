import { describe, expect, it } from "vitest";
import { amountChange } from "./amountChange";

describe("amountChange", () => {
  it("gives the difference as money, with its direction", () => {
    expect(amountChange(63, 5)).toEqual({ kind: "more", amount: 58 });
    expect(amountChange(-20, 10.5)).toEqual({ kind: "less", amount: 30.5 });
  });

  it("treats a difference below a cent as none", () => {
    expect(amountChange(0.3, 0.1 + 0.2)).toEqual({ kind: "same", amount: 0 });
  });
});
