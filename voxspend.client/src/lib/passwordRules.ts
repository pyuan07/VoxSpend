/**
 * Client copy of the server's password policy (VoxSpend.Core/Services/PasswordService.ValidatePassword),
 * so people see what is missing while they type instead of after submitting. Keep the two in sync.
 */
export const PASSWORD_MIN_LENGTH = 8;

export type PasswordRule = "length" | "upper" | "lower" | "number" | "special";

const SPECIAL = /[!@#$%^&*()_+\-=[\]{};':"\\|,.<>?]/;

export const PASSWORD_RULES: Record<PasswordRule, (password: string) => boolean> = {
  length: (p) => p.length >= PASSWORD_MIN_LENGTH,
  upper: (p) => /[A-Z]/.test(p),
  lower: (p) => /[a-z]/.test(p),
  number: (p) => /[0-9]/.test(p),
  special: (p) => SPECIAL.test(p),
};

export const passwordMeetsRules = (password: string): boolean =>
  Object.values(PASSWORD_RULES).every((rule) => rule(password));
