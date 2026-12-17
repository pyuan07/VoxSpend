export type LocaleIndex = 0 | 1 | 2;
export type LocaleRow = [en: string, zhCN: string, zhTW: string];
export interface LocaleTable {
  [key: string]: LocaleRow | LocaleTable;
}

export const pickLocale = (table: LocaleTable, locale: LocaleIndex): Record<string, unknown> =>
  Object.fromEntries(
    Object.entries(table).map(([key, value]) => [
      key,
      Array.isArray(value) ? value[locale] : pickLocale(value, locale),
    ])
  );
