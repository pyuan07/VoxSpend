import { describe, expect, it } from "vitest";
import i18n from "./i18n";

const LOCALES = ["en", "zh-CN", "zh-TW"] as const;

/** Every key path in a nested resource object, e.g. "ux.password.title". */
const keysOf = (value: unknown, prefix = ""): string[] =>
  value && typeof value === "object"
    ? Object.entries(value as Record<string, unknown>).flatMap(([key, child]) =>
        keysOf(child, prefix ? `${prefix}.${key}` : key)
      )
    : [prefix];

const bundle = (lng: string) => i18n.getResourceBundle(lng, "translation") as Record<string, unknown>;

/** Key path -> string, for every leaf of a resource bundle. */
const stringsOf = (lng: string): Map<string, unknown> => {
  const root = bundle(lng);
  return new Map(keysOf(root).map((key) => [key, key.split(".").reduce<unknown>((node, part) => (node as Record<string, unknown>)[part], root)]));
};

// i18next always passes `count` to plural keys, so a plural form may leave it out ("Last month").
const isPluralKey = (key: string) => /_(zero|one|two|few|many|other)$/.test(key);

const placeholders = (key: string, text: unknown) =>
  [...String(text).matchAll(/\{\{\s*(\w+)[^}]*\}\}/g)]
    .map((m) => m[1])
    .filter((name) => !(name === "count" && isPluralKey(key)))
    .sort()
    .join();

describe("translations", () => {
  it("every language has the same keys (nothing shows up as a raw key in one language)", () => {
    const english = new Set(keysOf(bundle("en")));
    for (const lng of LOCALES.slice(1)) {
      const other = new Set(keysOf(bundle(lng)));
      expect([...english].filter((k) => !other.has(k)), `missing in ${lng}`).toEqual([]);
      expect([...other].filter((k) => !english.has(k)), `only in ${lng}`).toEqual([]);
    }
  });

  it.each(LOCALES)("every %s string is non-empty text", (lng) => {
    const bad = [...stringsOf(lng)].filter(([, value]) => typeof value !== "string" || value.trim() === "");
    expect(bad.map(([key]) => key)).toEqual([]);
  });

  it.each(LOCALES.slice(1))("%s uses the same {{placeholders}} as English", (lng) => {
    const english = stringsOf("en");
    const other = stringsOf(lng);
    const mismatched = [...english].filter(([key, text]) => placeholders(key, text) !== placeholders(key, other.get(key)));
    expect(mismatched.map(([key]) => key)).toEqual([]);
  });

  it.each(LOCALES)("has the strings added for this PR in %s", (lng) => {
    const t = i18n.getFixedT(lng);
    for (const key of [
      "ux.password.title",
      "ux.undo",
      "ux.loadMore",
      "ux.capturePrompt",
      "ux.navGroups.organise",
      "ux.colors.#F59E0B",
      "signInAgainAfterChange",
      "transactionDeleted",
      "ui.hero.example",
      "categoriesPage.title",
      "categoriesPage.form.descriptionHint",
      "categoriesPage.deleteDialog.inUse",
    ]) {
      expect(t(key), `${lng}: ${key}`).not.toBe(key);
    }
    expect(t("ux.showingCount", { shown: 20, total: 47 })).toMatch(/20.*47/);
  });

  it("has every key the code asks for by name (a missing one shows its English fallback in all languages)", () => {
    const sources = import.meta.glob<string>(["../**/*.{ts,tsx}", "!../**/*.test.{ts,tsx}"], {
      query: "?raw",
      import: "default",
      eager: true,
    });
    const defined = new Set(keysOf(bundle("en")));
    const missing = Object.entries(sources).flatMap(([file, code]) =>
      [...code.matchAll(/\bt\(\s*(["'])([\w.]+)\1/g)]
        .map((match) => match[2])
        .filter((key) => ![key, `${key}_one`, `${key}_other`].some((k) => defined.has(k)))
        .map((key) => `${key} (${file})`)
    );
    expect(missing).toEqual([]);
  });
});
