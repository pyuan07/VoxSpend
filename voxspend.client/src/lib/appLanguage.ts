import type { i18n as I18n } from "i18next";

/** The app's interface languages. Anything else is never stored or applied. */
export const APP_LANGUAGES = [
  { code: "en", name: "English", nativeName: "English", short: "EN" },
  { code: "zh-CN", name: "Chinese (Simplified)", nativeName: "简体中文", short: "简" },
  { code: "zh-TW", name: "Chinese (Traditional)", nativeName: "繁體中文", short: "繁" },
] as const;

export type AppLanguageCode = (typeof APP_LANGUAGES)[number]["code"];

const STORAGE_KEY = "language";

export const isAppLanguage = (code: unknown): code is AppLanguageCode =>
  typeof code === "string" && APP_LANGUAGES.some((lang) => lang.code === code);

/** The saved language, if it is one the app supports (storage can hold anything, or be blocked). */
export function readSavedLanguage(): AppLanguageCode | undefined {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    return isAppLanguage(saved) ? saved : undefined;
  } catch {
    return undefined;
  }
}

export type BackendLanguage = "en" | "cn" | "tw";

/** The code the API stores for an interface language (User.DefaultLanguage): en, cn or tw. */
export function toBackendLanguage(code: string): BackendLanguage {
  if (code === "zh-CN") return "cn";
  if (code === "zh-TW") return "tw";
  return "en";
}

/** Switch the interface language and remember it. Unknown codes are ignored. */
export function setAppLanguage(i18n: I18n, code: string): void {
  if (!isAppLanguage(code)) return;
  void i18n.changeLanguage(code);
  try {
    localStorage.setItem(STORAGE_KEY, code);
  } catch {
    // Storage can be blocked; the language still changes for this visit.
  }
}
