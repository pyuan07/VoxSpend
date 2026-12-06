/**
 * "You seem to be somewhere that uses JPY": when the device's time zone belongs to a country whose
 * currency is not the user's report currency, the add sheet offers to switch "Pay with" to an account
 * in that currency (or says to name the currency). Only a suggestion; nothing switches by itself.
 */

// Time zones of common destinations → their currency. Unknown zones give no hint.
const ZONE_CURRENCY: Record<string, string> = {
  "Asia/Kuala_Lumpur": "MYR", "Asia/Kuching": "MYR",
  "Asia/Singapore": "SGD",
  "Asia/Tokyo": "JPY",
  "Asia/Seoul": "KRW",
  "Asia/Taipei": "TWD",
  "Asia/Shanghai": "CNY", "Asia/Chongqing": "CNY", "Asia/Urumqi": "CNY",
  "Asia/Hong_Kong": "HKD",
  "Asia/Macau": "MOP",
  "Asia/Bangkok": "THB",
  "Asia/Jakarta": "IDR", "Asia/Makassar": "IDR", "Asia/Jayapura": "IDR",
  "Asia/Manila": "PHP",
  "Asia/Ho_Chi_Minh": "VND", "Asia/Saigon": "VND",
  "Asia/Kolkata": "INR", "Asia/Calcutta": "INR",
  "Asia/Dubai": "AED",
  "Australia/Sydney": "AUD", "Australia/Melbourne": "AUD", "Australia/Brisbane": "AUD", "Australia/Perth": "AUD",
  "Australia/Adelaide": "AUD",
  "Pacific/Auckland": "NZD",
  "Europe/London": "GBP",
  "Europe/Zurich": "CHF",
  "Europe/Paris": "EUR", "Europe/Berlin": "EUR", "Europe/Madrid": "EUR", "Europe/Rome": "EUR",
  "Europe/Amsterdam": "EUR", "Europe/Vienna": "EUR", "Europe/Brussels": "EUR", "Europe/Lisbon": "EUR",
  "Europe/Dublin": "EUR", "Europe/Helsinki": "EUR", "Europe/Athens": "EUR",
  "America/New_York": "USD", "America/Chicago": "USD", "America/Denver": "USD", "America/Los_Angeles": "USD",
  "America/Phoenix": "USD", "America/Anchorage": "USD", "Pacific/Honolulu": "USD",
  "America/Toronto": "CAD", "America/Vancouver": "CAD",
};

export const currencyForZone = (zone: string | undefined): string | undefined => (zone ? ZONE_CURRENCY[zone] : undefined);

export type TravelHint =
  | { kind: "switch"; currency: string; accountId: number; accountName: string }
  | { kind: "say"; currency: string };

interface HintAccount {
  id: number;
  name: string;
  currency: string;
  isDefault?: boolean;
}

/**
 * The hint to show, or null: none when the zone is unknown, is the report currency's, or the
 * "Pay with" account already uses that currency. With an account in that currency → offer it
 * (the default one first); without → suggest saying the currency ("2000 日元").
 */
export function travelHint(
  zone: string | undefined,
  reportCurrency: string | undefined,
  payWithCurrency: string | undefined,
  accounts: HintAccount[]
): TravelHint | null {
  const local = currencyForZone(zone);
  if (!local || local === reportCurrency || local === payWithCurrency) return null;
  const inLocal = accounts.filter((a) => a.currency === local);
  const best = inLocal.find((a) => a.isDefault) ?? inLocal[0];
  return best
    ? { kind: "switch", currency: local, accountId: best.id, accountName: best.name }
    : { kind: "say", currency: local };
}

/** Localised currency name ("日元", "Japanese yen"); the code when the browser can't name it. */
export function currencyName(code: string, locale: string): string {
  try {
    return new Intl.DisplayNames([locale], { type: "currency" }).of(code) ?? code;
  } catch {
    return code;
  }
}
