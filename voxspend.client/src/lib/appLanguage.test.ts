import { beforeEach, describe, expect, it, vi } from "vitest";
import type { i18n as I18n } from "i18next";
import { APP_LANGUAGES, isAppLanguage, readSavedLanguage, setAppLanguage, toBackendLanguage } from "./appLanguage";

const fakeI18n = () => ({ changeLanguage: vi.fn(() => Promise.resolve()) }) as unknown as I18n & {
  changeLanguage: ReturnType<typeof vi.fn>;
};

describe("app language", () => {
  beforeEach(() => localStorage.clear());

  it("knows exactly the three interface languages", () => {
    expect(APP_LANGUAGES.map((l) => l.code)).toEqual(["en", "zh-CN", "zh-TW"]);
    expect(isAppLanguage("zh-TW")).toBe(true);
    expect(isAppLanguage("fr")).toBe(false);
    expect(isAppLanguage(42)).toBe(false);
  });

  it("switches and remembers a supported language", () => {
    const i18n = fakeI18n();
    setAppLanguage(i18n, "zh-CN");
    expect(i18n.changeLanguage).toHaveBeenCalledWith("zh-CN");
    expect(localStorage.getItem("language")).toBe("zh-CN");
    expect(readSavedLanguage()).toBe("zh-CN");
  });

  it("ignores anything else, so storage never holds an arbitrary value", () => {
    const i18n = fakeI18n();
    setAppLanguage(i18n, "<script>");
    expect(i18n.changeLanguage).not.toHaveBeenCalled();
    expect(localStorage.getItem("language")).toBeNull();
  });

  it("does not trust a tampered saved value", () => {
    localStorage.setItem("language", "javascript:alert(1)");
    expect(readSavedLanguage()).toBeUndefined();
  });

  it("still switches when storage is blocked", () => {
    const i18n = fakeI18n();
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("blocked");
    });
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new Error("blocked");
    });
    expect(() => setAppLanguage(i18n, "en")).not.toThrow();
    expect(i18n.changeLanguage).toHaveBeenCalledWith("en");
    expect(readSavedLanguage()).toBeUndefined();
  });

  it("maps each interface language to the code the API stores", () => {
    expect(toBackendLanguage("en")).toBe("en");
    expect(toBackendLanguage("zh-CN")).toBe("cn");
    expect(toBackendLanguage("zh-TW")).toBe("tw");
    expect(toBackendLanguage("fr")).toBe("en");
  });
});
