import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import { assistantStrings } from './assistantStrings';
import { onboardingStrings } from './onboardingStrings';
import { categoryStrings } from './categoryStrings';
import { readSavedLanguage } from './appLanguage';
import { pickLocale, type LocaleTable } from './locales/types';
import { recurringStrings } from './locales/recurringStrings';
import { budgetStrings } from './locales/budgetStrings';
import { reportsStrings } from './locales/reportsStrings';
import { uiStrings } from './locales/uiStrings';
import { uxStrings } from './locales/uxStrings';
import {
  calendarStrings,
  dashboardStrings,
  missingStrings,
  navStrings,
  pwaStrings,
  quickAddStrings,
  socialStrings,
} from './locales/featureStrings';
import { coreStrings } from './locales/coreStrings';

export type { LocaleTable } from './locales/types';

// The whole translation, one row per key; feature tables are composed below.
const translationTable: LocaleTable = {
  ...coreStrings,
  recurring: recurringStrings,
  ...quickAddStrings,
  assistant: assistantStrings,
  onboarding: onboardingStrings,
  categoriesPage: categoryStrings,
  nav: navStrings,
  pwa: pwaStrings,
  social: socialStrings,
  ui: uiStrings,
  calendarPage: calendarStrings,
  ux: uxStrings,
  ...missingStrings,
  dashboardSummary: dashboardStrings,
  reports: reportsStrings,
  ...budgetStrings,
};

// Translation resources
const resources = {
  en: { translation: pickLocale(translationTable, 0) },
  'zh-CN': { translation: pickLocale(translationTable, 1) },
  'zh-TW': { translation: pickLocale(translationTable, 2) },
};

// Resources are bundled, so init settles synchronously; nothing to wait for.
void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'en',
    lng: readSavedLanguage() ?? 'en',

    interpolation: {
      escapeValue: false,
    },

    detection: {
      order: ['localStorage', 'navigator', 'htmlTag'],
      caches: ['localStorage'],
    },
  });

export default i18n;
