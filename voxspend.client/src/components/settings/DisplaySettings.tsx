import { useTranslation } from "react-i18next";
import { Moon, Sun } from "lucide-react";
import { useTheme } from "@/contexts/ThemeContext";
import { APP_LANGUAGES, setAppLanguage } from "@/lib/appLanguage";
import { cn } from "@/lib/utils";

const segment = (selected: boolean) =>
  cn(
    "flex min-h-10 items-center justify-center gap-1.5 rounded-md px-3 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
    selected ? "bg-background text-foreground shadow-sm" : "text-muted-foreground hover:text-foreground"
  );

/**
 * Theme and interface language, applied at once on this device (no Save button).
 * The one place for these on phones; desktops also have quick toggles in the header.
 */
export const DisplaySettings = () => {
  const { t, i18n } = useTranslation();
  const { theme, setTheme } = useTheme();

  return (
    <div className="space-y-5">
      <div className="space-y-2">
        <p id="appearance-label" className="text-sm font-medium text-foreground">
          {t("ux.appearance")}
        </p>
        <div role="radiogroup" aria-labelledby="appearance-label" className="grid grid-cols-2 gap-1 rounded-lg bg-muted p-1">
          {(["light", "dark"] as const).map((value) => (
            <button
              key={value}
              type="button"
              role="radio"
              aria-checked={theme === value}
              onClick={() => setTheme(value)}
              className={segment(theme === value)}
            >
              {value === "light" ? <Sun className="h-4 w-4" aria-hidden /> : <Moon className="h-4 w-4" aria-hidden />}
              {t(`ux.theme.${value}`)}
            </button>
          ))}
        </div>
      </div>

      <div className="space-y-2">
        <p id="interface-language-label" className="text-sm font-medium text-foreground">
          {t("nav.language")}
        </p>
        <div role="radiogroup" aria-labelledby="interface-language-label" className="grid grid-cols-3 gap-1 rounded-lg bg-muted p-1">
          {APP_LANGUAGES.map((lang) => (
            <button
              key={lang.code}
              type="button"
              role="radio"
              aria-checked={i18n.language === lang.code}
              onClick={() => setAppLanguage(i18n, lang.code)}
              className={segment(i18n.language === lang.code)}
            >
              {lang.nativeName}
            </button>
          ))}
        </div>
      </div>
    </div>
  );
};
