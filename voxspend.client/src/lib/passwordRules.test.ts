import { describe, expect, it } from "vitest";
import { PASSWORD_MIN_LENGTH, PASSWORD_RULES, passwordMeetsRules } from "./passwordRules";

describe("password rules (mirror of the server's PasswordService)", () => {
  it("requires 8 characters", () => {
    expect(PASSWORD_MIN_LENGTH).toBe(8);
    expect(PASSWORD_RULES.length("Ab1!xyz")).toBe(false);
    expect(PASSWORD_RULES.length("Ab1!wxyz")).toBe(true);
  });

  it.each([
    ["upper", "abc", "aBc"],
    ["lower", "ABC", "AbC"],
    ["number", "abc", "ab3"],
    ["special", "abc1", "abc1-"],
  ] as const)("checks %s", (rule, failing, passing) => {
    expect(PASSWORD_RULES[rule](failing)).toBe(false);
    expect(PASSWORD_RULES[rule](passing)).toBe(true);
  });

  it("accepts a password only when every rule passes", () => {
    expect(passwordMeetsRules("Abcdef1!")).toBe(true);
    expect(passwordMeetsRules("abcdef1!")).toBe(false);
    expect(passwordMeetsRules("Abcdefg!")).toBe(false);
    expect(passwordMeetsRules("Abc1!")).toBe(false);
  });

  it("accepts the shape of password the e2e suite generates", () => {
    expect(passwordMeetsRules("E2e-abcDEF_123-xyz")).toBe(true);
  });
});
