import { afterEach, describe, expect, it, vi } from "vitest";
import { CurrencyCode } from "@/types/currency";
import { guessCurrency } from "./guessCurrency";

const RealDateTimeFormat = Intl.DateTimeFormat;

function stubZone(timeZone: string | (() => never)) {
  vi.spyOn(Intl, "DateTimeFormat").mockImplementation((() => ({
    resolvedOptions: () => {
      if (typeof timeZone === "function") return timeZone();
      return { ...new RealDateTimeFormat().resolvedOptions(), timeZone };
    },
  })) as unknown as typeof Intl.DateTimeFormat);
}

function stubLanguages(languages: string[]) {
  vi.spyOn(navigator, "languages", "get").mockReturnValue(languages);
}

describe("guessCurrency", () => {
  afterEach(() => vi.restoreAllMocks());

  it("uses the time zone first, even with an en-US browser", () => {
    stubZone("Asia/Kuala_Lumpur");
    stubLanguages(["en-US"]);
    expect(guessCurrency()).toBe(CurrencyCode.MYR);
  });

  it.each([
    ["Asia/Singapore", CurrencyCode.SGD],
    ["Asia/Tokyo", CurrencyCode.JPY],
    ["Asia/Taipei", CurrencyCode.TWD],
    ["Asia/Shanghai", CurrencyCode.CNY],
  ])("maps %s to %s", (zone, currency) => {
    stubZone(zone);
    expect(guessCurrency()).toBe(currency);
  });

  it("falls back to the region of the preferred languages", () => {
    stubZone("Europe/London");
    stubLanguages(["fr-FR", "zh-TW"]);
    expect(guessCurrency()).toBe(CurrencyCode.TWD);
  });

  it("skips malformed language tags", () => {
    stubZone("Europe/London");
    stubLanguages(["not a tag!!", "ja"]);
    expect(guessCurrency()).toBe(CurrencyCode.JPY);
  });

  it("survives Intl without time zone support", () => {
    stubZone(() => {
      throw new Error("no tz");
    });
    stubLanguages(["en-SG"]);
    expect(guessCurrency()).toBe(CurrencyCode.SGD);
  });

  it("defaults to USD when nothing matches", () => {
    stubZone("Europe/Berlin");
    stubLanguages(["de-DE"]);
    expect(guessCurrency()).toBe(CurrencyCode.USD);
  });
});
