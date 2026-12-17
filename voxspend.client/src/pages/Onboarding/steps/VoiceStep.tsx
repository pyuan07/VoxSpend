import { useTranslation } from "react-i18next";
import { CheckCircle2, Loader2, Mic } from "lucide-react";
import { Button } from "@/components/ui/button";
import { VoiceLanguagePicker } from "@/components/settings/VoiceLanguagePicker";

export type MicState = "idle" | "checking" | "ok" | "denied" | "unsupported";

interface VoiceStepProps {
  voiceLanguage: string | null;
  onVoiceLanguageChange: (value: string) => void;
  mic: MicState;
  onCheckMicrophone: () => void;
  busy: boolean;
}

export function VoiceStep({
  voiceLanguage,
  onVoiceLanguageChange,
  mic,
  onCheckMicrophone,
  busy,
}: Readonly<VoiceStepProps>) {
  const { t } = useTranslation();

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.voice.title")}</h1>
        <p className="mt-2 text-muted-foreground">{t("onboarding.voice.description")}</p>
      </div>
      <VoiceLanguagePicker value={voiceLanguage} onChange={onVoiceLanguageChange} disabled={busy} />
      <div className="rounded-lg border border-border p-4">
        <div className="mb-2 font-medium text-foreground">{t("onboarding.voice.micTitle")}</div>
        {mic === "ok" ? (
          <p className="flex items-center gap-2 text-sm text-success">
            <CheckCircle2 className="h-4 w-4" /> {t("onboarding.voice.micOk")}
          </p>
        ) : (
          <>
            <Button type="button" variant="outline" onClick={onCheckMicrophone} disabled={mic === "checking"}>
              {mic === "checking" ? <Loader2 className="animate-spin" /> : <Mic />}
              {t("onboarding.voice.micTest")}
            </Button>
            {mic === "denied" && <p className="mt-2 text-sm text-destructive">{t("onboarding.voice.micDenied")}</p>}
            {mic === "unsupported" && (
              <p className="mt-2 text-sm text-muted-foreground">{t("onboarding.voice.micUnsupported")}</p>
            )}
          </>
        )}
      </div>
    </section>
  );
}
