import type { TFunction } from "i18next";

/** Translation key of a seeded category name: "Bills & Utilities" → "billsandutilities". */
export const categoryKey = (name: string): string =>
  name.toLowerCase().replace(/&/g, "and").replace(/[^a-z0-9]/g, "");

/** Translated name of a seeded category, falling back to the stored name (user-made categories). */
export const categoryDisplayName = (t: TFunction, name?: string | null): string =>
  name ? t(`categoryNames.${categoryKey(name)}`, { defaultValue: name }) : "";
