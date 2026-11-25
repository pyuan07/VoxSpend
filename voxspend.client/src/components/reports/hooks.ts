import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";

export interface ChartColors {
  income: string;
  expense: string;
  foreground: string;
  mutedForeground: string;
  border: string;
  card: string;
}

/** Reads an HSL design token ("142 71% 45%") as a canvas-friendly hsla() colour. */
const readToken = (name: string, alpha = 1): string => {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  if (!value) return "transparent";
  return `hsla(${value.split(/\s+/).join(", ")}, ${alpha})`;
};

const readColors = (): ChartColors => ({
  income: readToken("--income", 0.85),
  expense: readToken("--expense", 0.85),
  foreground: readToken("--foreground"),
  mutedForeground: readToken("--muted-foreground"),
  border: readToken("--border"),
  card: readToken("--card"),
});

/**
 * Canvas charts can't use CSS variables directly, so resolve the theme tokens and
 * re-resolve whenever the `dark` class on <html> changes.
 */
export const useChartColors = (): ChartColors => {
  const [colors, setColors] = useState(readColors);

  useEffect(() => {
    const observer = new MutationObserver(() => setColors(readColors()));
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ["class"] });
    return () => observer.disconnect();
  }, []);

  return colors;
};

/** Translates seeded category names (same key scheme as the transaction list), falling back to the stored name. */
export const useCategoryName = () => {
  const { t } = useTranslation();
  return useCallback(
    (name: string) => {
      if (!name) return "";
      const key = name.toLowerCase().replace(/&/g, "and").replace(/[^a-z0-9]/g, "");
      return t(`categoryNames.${key}`, { defaultValue: name });
    },
    [t]
  );
};

export const FALLBACK_CATEGORY_COLOR = "#94a3b8";
