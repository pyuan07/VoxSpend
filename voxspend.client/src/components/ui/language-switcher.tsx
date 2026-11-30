import React from "react";
import { useTranslation } from "react-i18next";
import { Check, ChevronDown, Globe } from "lucide-react";
import { Button } from "./button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "./dropdown-menu";
import { NativeSelect } from "./native-select";
import { APP_LANGUAGES, setAppLanguage } from "@/lib/appLanguage";


interface LanguageSwitcherProps {
  /**
   * "menu" (default): a compact globe button for headers and toolbars.
   * "select": a full-width field for forms (pass `id` so a <Label htmlFor> names it).
   */
  variant?: "menu" | "select";
  id?: string;
}

export const LanguageSwitcher: React.FC<Readonly<LanguageSwitcherProps>> = ({ variant = "menu", id }) => {
  const { i18n, t } = useTranslation();

  const changeLanguage = (code: string) => setAppLanguage(i18n, code);

  const current = APP_LANGUAGES.find((lang) => lang.code === i18n.language) ?? APP_LANGUAGES[0];

  if (variant === "select") {
    return (
      <NativeSelect id={id} value={current.code} onChange={(e) => changeLanguage(e.target.value)}>
        {APP_LANGUAGES.map((lang) => (
          <option key={lang.code} value={lang.code}>
            {lang.nativeName}
          </option>
        ))}
      </NativeSelect>
    );
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="sm" className="h-9 gap-1.5 px-2.5" aria-label={`${t("nav.language")}: ${current.nativeName}`}>
          <Globe className="h-4 w-4" aria-hidden />
          <span className="text-sm font-medium">{current.short}</span>
          <ChevronDown className="h-3.5 w-3.5 opacity-60" aria-hidden />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-[11rem]">
        {APP_LANGUAGES.map((lang) => {
          const selected = lang.code === current.code;
          return (
            <DropdownMenuItem
              key={lang.code}
              onSelect={() => changeLanguage(lang.code)}
              lang={lang.code}
              aria-checked={selected}
              role="menuitemradio"
              className="justify-between gap-3"
            >
              <span>
                {lang.nativeName}
                {lang.nativeName !== lang.name && (
                  <span className="ml-2 text-xs text-muted-foreground">{lang.name}</span>
                )}
              </span>
              {selected && <Check className="h-4 w-4 text-primary" aria-hidden />}
            </DropdownMenuItem>
          );
        })}
      </DropdownMenuContent>
    </DropdownMenu>
  );
};
