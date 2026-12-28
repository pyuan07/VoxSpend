import { describe, expect, it } from "vitest";
import { currencyChoices, getCommonCurrencies } from "./currency";

describe("currencyChoices", () => {
  it("adds the stored currency when it isn't one of the common ones", () => {
    expect(currencyChoices("EUR")).toEqual(["EUR", ...getCommonCurrencies()]);
  });

  it.each(["USD", undefined, "NOPE"])("offers just the common ones for %s", (current) => {
    expect(currencyChoices(current)).toEqual(getCommonCurrencies());
  });
});
