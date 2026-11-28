import { useTranslation } from "react-i18next";
import { cn } from "@/lib/utils";
import { VOICE_LANGUAGES, VoiceLanguage } from "@/lib/voiceLanguages";

interface VoiceLanguagePickerProps {
  value: string | null | undefined;
  onChange: (value: VoiceLanguage) => void;
  disabled?: boolean;
}

/** Large radio cards for the voice recognition language, with an example sentence each. */
export function VoiceLanguagePicker({ value, onChange, disabled }: VoiceLanguagePickerProps) {
  const { t } = useTranslation();

  return (
    <div role="radiogroup" aria-label={t("onboarding.voice.settingsLabel")} className="grid gap-3 sm:grid-cols-3">
      {VOICE_LANGUAGES.map((code) => {
        const selected = value === code;
        return (
          <button
            key={code}
            type="button"
            role="radio"
            aria-checked={selected}
            disabled={disabled}
            onClick={() => onChange(code)}
            className={cn(
              "rounded-lg border p-4 text-left transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-primary",
              selected ? "border-primary bg-primary/10" : "border-border hover:bg-muted",
              disabled && "opacity-60"
            )}
          >
            <div className="font-medium text-foreground">{t(`onboarding.voice.languages.${code}`)}</div>
            <div className="mt-1 text-sm text-muted-foreground">{t(`onboarding.voice.examples.${code}`)}</div>
          </button>
        );
      })}
    </div>
  );
}
