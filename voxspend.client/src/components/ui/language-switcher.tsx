import React from "react";
import { useTranslation } from "react-i18next";
import { Check, ChevronDown, Globe } from "lucide-react";
import { Button } from "./button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "./dropdown-menu";
import { NativeSelect } from "./native-select";

const languages = [
  { code: "en", name: "English", nativeName: "English", short: "EN" },
  { code: "zh-CN", name: "Chinese (Simplified)", nativeName: "简体中文", short: "简" },
  { code: "zh-TW", name: "Chinese (Traditional)", nativeName: "繁體中文", short: "繁" },
];

interface LanguageSwitcherProps {
  /**
   * "menu" (default): a compact globe button for headers and toolbars.
   * "select": a full-width field for forms (pass `id` so a <Label htmlFor> names it).
   */
  variant?: "menu" | "select";
  id?: string;
}

export const LanguageSwitcher: React.FC<LanguageSwitcherProps> = ({ variant = "menu", id }) => {
  const { i18n, t } = useTranslation();

  const changeLanguage = (code: string) => {
    void i18n.changeLanguage(code);
    try {
      localStorage.setItem("language", code);
    } catch {
      // Storage can be blocked; the language still changes for this visit.
    }
  };

  const current = languages.find((lang) => lang.code === i18n.language) ?? languages[0];

  if (variant === "select") {
    return (
      <NativeSelect id={id} value={current.code} onChange={(e) => changeLanguage(e.target.value)}>
        {languages.map((lang) => (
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
        {languages.map((lang) => {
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
