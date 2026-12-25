import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { KeyRound, Loader2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import userAiService, { UserAiSettings, aiProviderName, builtInRequestsLeft } from "@/services/api/userAiService";
import { NativeSelect } from "@/components/ui/native-select";

interface AiKeySettingsProps {
  /** Called after the settings load or change, e.g. so onboarding knows whether AI is usable */
  onChange?: (settings: UserAiSettings) => void;
  /** Show how many free built-in AI requests are left today (onboarding says it in its own words) */
  showBuiltInUsage?: boolean;
}


/**
 * Lists the user's own AI keys and adds new ones. Keys are write-only: after saving, only the
 * last characters come back from the API.
 */
export function AiKeySettings({ onChange, showBuiltInUsage = true }: Readonly<AiKeySettingsProps>) {
  const { t } = useTranslation();
  const [settings, setSettings] = useState<UserAiSettings | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [provider, setProvider] = useState("openrouter");
  const [apiKey, setApiKey] = useState("");
  const [model, setModel] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [removing, setRemoving] = useState<string | null>(null);
  const onChangeRef = useRef(onChange);
  onChangeRef.current = onChange;

  const errorText = useCallback(
    (err: unknown) => (err instanceof Error && err.message ? err.message : t("onboarding.errorFallback")),
    [t]
  );

  const load = useCallback(async () => {
    try {
      const next = await userAiService.getSettings();
      setSettings(next);
      setLoadError(null);
      onChangeRef.current?.(next);
    } catch (err) {
      setLoadError(errorText(err));
    }
  }, [errorText]);

  useEffect(() => {
    void load();
  }, [load]);

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccess(null);
    if (!apiKey.trim()) {
      setError(t("onboarding.ai.keyRequired"));
      return;
    }
    setSaving(true);
    try {
      await userAiService.saveKey(provider, {
        apiKey: apiKey.trim(),
        modelName: model.trim() || undefined,
        makeDefault: true,
      });
      setApiKey("");
      setModel("");
      setSuccess(t("onboarding.ai.saved", { provider: aiProviderName(provider) }));
      await load();
    } catch (err) {
      setError(errorText(err));
    } finally {
      setSaving(false);
    }
  };

  const makeDefault = async (name: string) => {
    setError(null);
    setSuccess(null);
    try {
      await userAiService.setDefault(name);
      await load();
    } catch (err) {
      setError(errorText(err));
    }
  };

  const remove = async () => {
    if (!removing) return;
    setError(null);
    setSuccess(null);
    try {
      await userAiService.deleteKey(removing);
      await load();
    } catch (err) {
      setError(errorText(err));
    }
  };

  if (loadError) {
    return <p className="text-sm text-destructive">{loadError}</p>;
  }

  if (!settings) {
    return (
      <div className="flex items-center gap-2 text-sm text-muted-foreground">
        <Loader2 className="h-4 w-4 animate-spin" /> {t("onboarding.loading")}
      </div>
    );
  }

  const requestsLeft = showBuiltInUsage ? builtInRequestsLeft(settings) : null;

  return (
    <div className="space-y-6">
      {requestsLeft !== null && (
        <p className="rounded-md border border-border bg-muted/40 p-3 text-sm text-muted-foreground">
          {t("onboarding.ai.builtInLeft", { left: requestsLeft, limit: settings.dailyLimit })}
        </p>
      )}
      {settings.keys.length > 0 && (
        <div>
          <h3 className="text-sm font-medium text-foreground mb-2">{t("onboarding.ai.savedKeys")}</h3>
          <ul className="divide-y divide-border rounded-md border border-border">
            {settings.keys.map((key) => (
              <li key={key.provider} className="flex flex-wrap items-center gap-3 p-3">
                <KeyRound className="h-4 w-4 text-muted-foreground" aria-hidden />
                <div className="min-w-0 flex-1">
                  <div className="font-medium text-foreground">{aiProviderName(key.provider)}</div>
                  <div className="text-xs text-muted-foreground">
                    ••••{key.keyHint} · {key.effectiveModel}
                  </div>
                </div>
                {key.isDefault ? (
                  <span className="rounded bg-primary/10 px-2 py-0.5 text-xs font-medium text-primary">
                    {t("onboarding.ai.default")}
                  </span>
                ) : (
                  <Button type="button" variant="outline" size="sm" onClick={() => makeDefault(key.provider)}>
                    {t("onboarding.ai.makeDefault")}
                  </Button>
                )}
                <Button type="button" variant="ghost" size="sm" onClick={() => setRemoving(key.provider)}>
                  {t("onboarding.ai.remove")}
                </Button>
              </li>
            ))}
          </ul>
        </div>
      )}

      {settings.userKeysEnabled ? (
        <form onSubmit={save} className="space-y-4" autoComplete="off">
          <p className="text-sm text-muted-foreground">{t("onboarding.ai.ownKeyHint")}</p>
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label htmlFor="ai-provider">{t("onboarding.ai.provider")}</Label>
              <NativeSelect
                id="ai-provider"
                value={provider}
                onChange={(e) => setProvider(e.target.value)}
                className="mt-1"
                disabled={saving}
              >
                {settings.providers.map(({ name }) => (
                  <option key={name} value={name}>
                    {aiProviderName(name)}
                  </option>
                ))}
              </NativeSelect>
            </div>
            <div>
              <Label htmlFor="ai-model">{t("onboarding.ai.model")}</Label>
              <Input
                id="ai-model"
                value={model}
                onChange={(e) => setModel(e.target.value)}
                placeholder={t("onboarding.ai.modelPlaceholder", {
                  model: settings.providers.find((p) => p.name === provider)?.defaultModel ?? "—",
                })}
                disabled={saving}
                className="mt-1"
              />
            </div>
          </div>
          <div>
            <Label htmlFor="ai-key">{t("onboarding.ai.apiKey")}</Label>
            <Input
              id="ai-key"
              type="password"
              value={apiKey}
              onChange={(e) => setApiKey(e.target.value)}
              placeholder={t("onboarding.ai.apiKeyPlaceholder")}
              autoComplete="off"
              spellCheck={false}
              disabled={saving}
              className="mt-1 font-mono"
            />
          </div>
          {error && <p className="text-sm text-destructive">{error}</p>}
          {success && <p className="text-sm text-success">{success}</p>}
          <Button type="submit" disabled={saving}>
            {saving && <Loader2 className="animate-spin" />}
            {saving ? t("onboarding.ai.checking") : t("onboarding.ai.save")}
          </Button>
        </form>
      ) : (
        <p className="text-sm text-muted-foreground">{t("onboarding.ai.userKeysDisabled")}</p>
      )}

      <ConfirmDialog
        open={removing !== null}
        onOpenChange={(open) => !open && setRemoving(null)}
        title={t("onboarding.ai.removeConfirm", { provider: removing ? aiProviderName(removing) : "" })}
        description={t("onboarding.ai.ownKeyHint")}
        confirmLabel={t("onboarding.ai.remove")}
        variant="destructive"
        onConfirm={remove}
      />
    </div>
  );
}
