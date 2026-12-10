import { CurrencyCode, getCommonCurrencies } from "@/types/currency";

// Time zones of the countries whose currency the sign-up form offers. The time zone is a better
// hint than the language: many users in Malaysia or Singapore run their browser in en-US.
const ZONE_CURRENCY: Record<string, CurrencyCode> = {
  "Asia/Kuala_Lumpur": CurrencyCode.MYR,
  "Asia/Kuching": CurrencyCode.MYR,
  "Asia/Singapore": CurrencyCode.SGD,
  "Asia/Tokyo": CurrencyCode.JPY,
  "Asia/Taipei": CurrencyCode.TWD,
  "Asia/Shanghai": CurrencyCode.CNY,
  "Asia/Urumqi": CurrencyCode.CNY,
};

const REGION_CURRENCY: Record<string, CurrencyCode> = {
  MY: CurrencyCode.MYR,
  SG: CurrencyCode.SGD,
  JP: CurrencyCode.JPY,
  TW: CurrencyCode.TWD,
  CN: CurrencyCode.CNY,
  US: CurrencyCode.USD,
};

/**
 * A sensible default currency for a new account, from the browser's time zone and then the
 * region of its preferred languages. Always one of the sign-up form's options; USD if unsure.
 */
export const guessCurrency = (): CurrencyCode => {
  const offered = new Set(getCommonCurrencies());
  const pick = (code?: CurrencyCode) => (code && offered.has(code) ? code : undefined);

  try {
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const fromZone = pick(ZONE_CURRENCY[zone]);
    if (fromZone) return fromZone;
  } catch {
    // Intl without time zone support: fall through to the languages.
  }

  const languages = typeof navigator !== "undefined" ? navigator.languages ?? [navigator.language] : [];
  for (const tag of languages) {
    try {
      const region = new Intl.Locale(tag).maximize().region;
      const fromRegion = pick(region ? REGION_CURRENCY[region] : undefined);
      if (fromRegion) return fromRegion;
    } catch {
      // Malformed language tag: try the next one.
    }
  }
  return CurrencyCode.USD;
};

/**
 * The currency the onboarding welcome step starts on. Google and Microsoft sign-ups are created with
 * USD (they skip the sign-up form), so a stored USD is treated as "not chosen yet" and the device's
 * guess wins; any other stored currency was picked by the user and is kept.
 */
export const onboardingCurrency = (stored: string | null | undefined, guess: CurrencyCode = guessCurrency()): CurrencyCode =>
  stored && stored !== CurrencyCode.USD ? (stored as CurrencyCode) : guess;
