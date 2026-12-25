import { useTranslation } from "react-i18next";
import { AiKeySettings } from "@/components/settings/AiKeySettings";
import { cn } from "@/lib/utils";
import type { UserAiSettings } from "@/services/api/userAiService";

interface AiStepProps {
  aiSettings: UserAiSettings | null;
  onAiSettingsChange: (settings: UserAiSettings | null) => void;
}

export function AiStep({ aiSettings, onAiSettingsChange }: Readonly<AiStepProps>) {
  const { t } = useTranslation();
  const builtInHint = (settings: UserAiSettings) => {
    if (!settings.serverAiAvailable) return t("onboarding.ai.builtInUnavailable");
    return settings.dailyLimit
      ? t("onboarding.ai.builtInLimitHint", { limit: settings.dailyLimit })
      : t("onboarding.ai.builtInHint");
  };

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.ai.title")}</h1>
        <p className="mt-2 text-muted-foreground">{t("onboarding.ai.description")}</p>
      </div>
      {aiSettings && (
        <div
          className={cn(
            "rounded-lg border p-4",
            aiSettings.serverAiAvailable ? "border-border" : "border-destructive/40 bg-destructive/5"
          )}
        >
          <div className="font-medium text-foreground">{t("onboarding.ai.builtIn")}</div>
          <p className="mt-1 text-sm text-muted-foreground">
            {builtInHint(aiSettings)}
          </p>
        </div>
      )}
      <div className="rounded-lg border border-border p-4">
        <div className="mb-3 font-medium text-foreground">{t("onboarding.ai.ownKey")}</div>
        <AiKeySettings onChange={onAiSettingsChange} showBuiltInUsage={false} />
      </div>
    </section>
  );
}
