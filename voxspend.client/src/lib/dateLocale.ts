import { useMemo } from "react";
import { useTranslation } from "react-i18next";
import type { Locale } from "date-fns";
import { enUS, zhCN, zhTW } from "date-fns/locale";
import i18n from "./i18n";

/**
 * Dates follow the app's language setting (not the browser's), so a user who picked
 * 简体中文 sees 2026年11月28日 everywhere, in formatted text and in date pickers alike.
 */
export const intlLocaleFor = (language: string): string =>
  language === "zh-TW" ? "zh-TW" : language.startsWith("zh") ? "zh-CN" : "en-US";

export const dateFnsLocaleFor = (language: string): Locale =>
  language === "zh-TW" ? zhTW : language.startsWith("zh") ? zhCN : enUS;

/** Formats a date with Intl in the app's current language. */
export const formatDate = (
  date: Date | string | number,
  options: Intl.DateTimeFormatOptions,
  language: string = i18n.language
): string => new Intl.DateTimeFormat(intlLocaleFor(language), options).format(new Date(date));

/** Same as formatDate, re-rendering when the language changes; also returns the date-fns locale. */
export const useDateFormat = () => {
  const { i18n: instance } = useTranslation();
  const language = instance.language;
  return useMemo(
    () => ({
      locale: dateFnsLocaleFor(language),
      formatDate: (date: Date | string | number, options: Intl.DateTimeFormatOptions) =>
        formatDate(date, options, language),
    }),
    [language]
  );
};
