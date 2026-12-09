import { describe, expect, it } from "vitest";
import { enUS, zhCN, zhTW } from "date-fns/locale";
import { dateFnsLocaleFor, formatDate, intlLocaleFor } from "./dateLocale";

describe("dateLocale", () => {
  it("maps app languages to Intl locales", () => {
    expect(intlLocaleFor("zh-TW")).toBe("zh-TW");
    expect(intlLocaleFor("zh-CN")).toBe("zh-CN");
    expect(intlLocaleFor("zh")).toBe("zh-CN");
    expect(intlLocaleFor("en")).toBe("en-US");
    expect(intlLocaleFor("fr")).toBe("en-US");
  });

  it("maps app languages to date-fns locales", () => {
    expect(dateFnsLocaleFor("zh-TW")).toBe(zhTW);
    expect(dateFnsLocaleFor("zh-CN")).toBe(zhCN);
    expect(dateFnsLocaleFor("en")).toBe(enUS);
  });

  it("formats in the given language", () => {
    const day = new Date(2026, 10, 28);
    const opts: Intl.DateTimeFormatOptions = { year: "numeric", month: "long", day: "numeric" };
    expect(formatDate(day, opts, "en")).toBe("November 28, 2026");
    expect(formatDate(day, opts, "zh-CN")).toBe("2026年11月28日");
    expect(formatDate(day.getTime(), opts, "zh-TW")).toBe("2026年11月28日");
  });
});
