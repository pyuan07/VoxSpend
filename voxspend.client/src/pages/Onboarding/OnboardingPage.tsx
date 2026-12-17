import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2, Loader2, Mic } from "lucide-react";
import { Logo } from "@/components/brand/Logo";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { CurrencySelect } from "@/components/ui/currency-select";
import { LanguageSwitcher } from "@/components/ui/language-switcher";
import { VoiceLanguagePicker } from "@/components/settings/VoiceLanguagePicker";
import { AiKeySettings } from "@/components/settings/AiKeySettings";
import { useUserStore } from "@/stores/userStore";
import accountService from "@/services/api/accountService";
import voiceService from "@/services/api/voiceService";
import type { UserProfile } from "@/services/api/userService";
import { UserAiSettings } from "@/services/api/userAiService";
import { Account, AccountType, CreateTransactionRequest } from "@/types";
import { CurrencyCode, CurrencyCodeType } from "@/types/currency";
import { cn } from "@/lib/utils";
import { formatCurrency } from "@/lib/formatters";
import { NativeSelect } from "@/components/ui/native-select";
import { toBackendLanguage } from "@/lib/appLanguage";
import { onboardingCurrency } from "@/lib/guessCurrency";
import type { VoiceLanguage } from "@/lib/voiceLanguages";

// "Try it" comes right after the welcome: seeing a sentence turn into a transaction is the point of the app,
// so it comes before the settings. AI setup is last (most people keep the built-in AI).
const STEPS = ["welcome", "tryIt", "account", "voice", "ai"] as const;
type Step = (typeof STEPS)[number];

// v2: the steps were reordered, so an index saved under the old key would point at the wrong step
const STEP_STORAGE_KEY = "onboarding-step-v2";
const ACCOUNT_TYPES = [AccountType.Checking, AccountType.Savings, AccountType.Cash, AccountType.CreditCard, AccountType.Other];


/** Per-viewer convenience: reopen onboarding on the step the user left. Storage may be unavailable. */
const readStoredStep = (): number => {
  try {
    const value = Number(localStorage.getItem(STEP_STORAGE_KEY));
    return Number.isInteger(value) && value >= 0 && value < STEPS.length ? value : 0;
  } catch {
    return 0;
  }
};
const storeStep = (index: number | null) => {
  try {
    if (index === null) localStorage.removeItem(STEP_STORAGE_KEY);
    else localStorage.setItem(STEP_STORAGE_KEY, String(index));
  } catch {
    // ignore
  }
};

type MicState = "idle" | "checking" | "ok" | "denied" | "unsupported";

/**
 * Saves the onboarding account: updates the "Default Account" registration created, or creates one.
 * It becomes the default account either way.
 */
async function saveFirstAccount(
  existing: Account | null,
  input: { name: string; type: AccountType; balance: string; currency: CurrencyCodeType }
): Promise<Account> {
  const amount = Number(input.balance);
  const fields = {
    name: input.name,
    description: existing?.description,
    type: input.type,
    balance: Number.isFinite(amount) ? amount : 0,
    currency: input.currency,
    icon: existing?.icon || "wallet",
    color: existing?.color || "#6366f1",
    isDefault: true,
  };
  return existing
    ? accountService.updateAccount(existing.id, { ...fields, isActive: true })
    : accountService.createAccount(fields);
}

/** The footer's forward button: finish on the last step, next/skip on the try-it step, else save and continue. */
function NextButton({
  step,
  busy,
  tried,
  onFinish,
  onSkip,
  onSave,
}: Readonly<{ step: Step; busy: boolean; tried: boolean; onFinish: () => void; onSkip: () => void; onSave: () => void }>) {
  const { t } = useTranslation();
  if (step === "ai") {
    // Last step: finish whether the user keeps the built-in AI or adds a key later
    return (
      <Button onClick={onFinish} disabled={busy}>
        {t("onboarding.finish")}
      </Button>
    );
  }
  if (step === "tryIt") {
    return (
      <Button onClick={onSkip} disabled={busy} variant={tried ? "default" : "outline"}>
        {tried ? t("onboarding.next") : t("onboarding.skip")}
      </Button>
    );
  }
  return (
    <Button onClick={onSave} disabled={busy}>
      {busy && <Loader2 className="animate-spin" />}
      {busy ? t("onboarding.saving") : t("onboarding.next")}
    </Button>
  );
}

function defaultVoiceLanguageForUi(lang: string): VoiceLanguage {
  const lower = lang.toLowerCase();
  if (lower.startsWith("zh-tw") || lower.startsWith("zh-hk") || lower === "tw") return "tw";
  if (lower.startsWith("zh") || lower === "cn") return "cn";
  return "en";
}

/**
 * First-run setup: currency, first account, voice language, AI (built-in or own key) and a test
 * transaction. Every step saves as soon as the user continues, so leaving halfway loses nothing.
 */
export default function OnboardingPage() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { profile, fetchProfile, updatePreferences, completeOnboarding } = useUserStore();

  const [stepIndex, setStepIndex] = useState(readStoredStep);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Step state
  const [currency, setCurrency] = useState<CurrencyCodeType | null>(null);
  const selectedCurrency: CurrencyCodeType = currency ?? CurrencyCode.USD;
  const [account, setAccount] = useState<Account | null>(null);
  const [accountName, setAccountName] = useState("");
  const [accountType, setAccountType] = useState<AccountType>(AccountType.Checking);
  const [accountCurrency, setAccountCurrency] = useState<CurrencyCodeType>(CurrencyCode.USD);
  const [balance, setBalance] = useState("0");
  const [voiceLanguage, setVoiceLanguage] = useState<string | null>(null);
  const [mic, setMic] = useState<MicState>("idle");
  const [aiSettings, setAiSettings] = useState<UserAiSettings | null>(null);
  const [tryText, setTryText] = useState("");
  const [tryResult, setTryResult] = useState<CreateTransactionRequest[] | null>(null);

  const step: Step = STEPS[stepIndex];

  const errorText = useCallback(
    (err: unknown) => (err instanceof Error && err.message ? err.message : t("onboarding.errorFallback")),
    [t]
  );

  // Load the profile and the default account to prefill the steps
  useEffect(() => {
    if (!profile) {
      fetchProfile().catch((err) => setError(errorText(err)));
    }
  }, [profile, fetchProfile, errorText]);

  useEffect(() => {
    if (profile) {
      setCurrency((prev) => prev ?? (onboardingCurrency(profile.defaultCurrency) as CurrencyCodeType));
      setVoiceLanguage((prev) => prev ?? profile.voiceLanguage ?? defaultVoiceLanguageForUi(i18n.language));
    }
  }, [profile, i18n.language]);

  useEffect(() => {
    accountService
      .getAccounts()
      .then((accounts) => {
        const first = accounts.find((a) => a.isDefault) ?? accounts[0] ?? null;
        setAccount(first);
        if (first) {
          setAccountName(first.name === "Default Account" ? "" : first.name);
          setAccountType(first.type);
          const isUntouchedDefault =
            first.name === "Default Account" && !first.currencyLocked && Number(first.balance ?? 0) === 0;
          setAccountCurrency((isUntouchedDefault ? onboardingCurrency(first.currency) : first.currency) as CurrencyCodeType);
          setBalance(String(first.balance ?? 0));
        }
      })
      .catch((err) => setError(errorText(err)));
  }, [errorText]);

  const goTo = (index: number) => {
    setError(null);
    setStepIndex(index);
    storeStep(index);
    window.scrollTo({ top: 0 });
  };

  const finish = async () => {
    setBusy(true);
    setError(null);
    try {
      await completeOnboarding();
      storeStep(null);
      navigate("/dashboard", { replace: true });
    } catch (err) {
      setError(errorText(err));
    } finally {
      setBusy(false);
    }
  };

  const saveAccountStep = async (): Promise<boolean> => {
    const name = accountName.trim();
    if (!name) {
      setError(t("onboarding.account.nameRequired"));
      return false;
    }
    setAccount(await saveFirstAccount(account, { name, type: accountType, balance, currency: accountCurrency }));
    return true;
  };

  /** Saves what the current step collected; false when the user still has to fix something. */
  const saveStep = async (current: UserProfile): Promise<boolean> => {
    switch (step) {
      case "welcome":
        await updatePreferences({ defaultCurrency: selectedCurrency, defaultLanguage: toBackendLanguage(i18n.language) });
        // A new untouched registration account still holds USD from OAuth sign-up; update it now so "Try it" and skipping use the chosen currency
        if (account && !account.currencyLocked && Number(balance) === 0) {
          setAccountCurrency(selectedCurrency);
          if (account.name === "Default Account" && account.currency !== selectedCurrency) {
            setAccount(
              await saveFirstAccount(account, {
                name: account.name,
                type: accountType,
                balance,
                currency: selectedCurrency,
              })
            );
          }
        }
        return true;
      case "account":
        return saveAccountStep();
      case "voice":
        await updatePreferences({
          defaultCurrency: current.defaultCurrency,
          defaultLanguage: current.defaultLanguage || toBackendLanguage(i18n.language),
          voiceLanguage: voiceLanguage ?? defaultVoiceLanguageForUi(i18n.language),
        });
        return true;
      default:
        return true;
    }
  };

  /** Saves the current step, then moves on */
  const saveAndContinue = async () => {
    if (!profile) return;
    setBusy(true);
    setError(null);
    try {
      const saved = await saveStep(profile);
      if (saved && stepIndex < STEPS.length - 1) goTo(stepIndex + 1);
    } catch (err) {
      setError(errorText(err));
    } finally {
      setBusy(false);
    }
  };

  const checkMicrophone = async () => {
    if (!navigator.mediaDevices?.getUserMedia) {
      setMic("unsupported");
      return;
    }
    setMic("checking");
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      stream.getTracks().forEach((track) => track.stop());
      setMic("ok");
    } catch {
      setMic("denied");
    }
  };

  const runTry = async () => {
    if (!tryText.trim()) return;
    setBusy(true);
    setError(null);
    setTryResult(null);
    try {
      setTryResult(await voiceService.extractFromText(tryText.trim()));
    } catch (err) {
      setError(errorText(err));
    } finally {
      setBusy(false);
    }
  };


  if (!profile) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-background text-muted-foreground">
        {error ?? (
          <span className="flex items-center gap-2">
            <Loader2 className="h-4 w-4 animate-spin" /> {t("onboarding.loading")}
          </span>
        )}
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-background px-4 py-8 sm:py-12">
      <div className="mx-auto w-full max-w-2xl">
        <header className="mb-6 flex items-center justify-between gap-4">
          <Logo markClassName="h-8 w-8" />
          <Button variant="ghost" size="sm" onClick={finish} disabled={busy}>
            {t("onboarding.skipAll")}
          </Button>
        </header>

        {/* Progress */}
        <div className="mb-2 text-sm text-muted-foreground">
          {t("onboarding.stepOf", { current: stepIndex + 1, total: STEPS.length })}
        </div>
        <div className="mb-8 flex gap-1.5" aria-hidden>
          {STEPS.map((s, i) => (
            <div key={s} className={cn("h-1.5 flex-1 rounded-full", i <= stepIndex ? "bg-primary" : "bg-muted")} />
          ))}
        </div>

        <main className="rounded-xl border border-border bg-card p-6 shadow sm:p-8">
          {step === "welcome" && (
            <section className="space-y-6">
              <div>
                <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.welcome.title")}</h1>
                <p className="mt-2 text-muted-foreground">{t("onboarding.welcome.description")}</p>
              </div>
              <div>
                <Label htmlFor="onboarding-currency">{t("onboarding.welcome.currency")}</Label>
                <CurrencySelect id="onboarding-currency" value={selectedCurrency} onValueChange={setCurrency} className="mt-1" disabled={busy} />
                <p className="mt-1 text-sm text-muted-foreground">{t("onboarding.welcome.currencyHint")}</p>
              </div>
              <div>
                <Label htmlFor="onboarding-language">{t("onboarding.welcome.appLanguage")}</Label>
                <div className="mt-1">
                  <LanguageSwitcher variant="select" id="onboarding-language" />
                </div>
              </div>
            </section>
          )}

          {step === "account" && (
            <section className="space-y-6">
              <div>
                <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.account.title")}</h1>
                <p className="mt-2 text-muted-foreground">{t("onboarding.account.description")}</p>
              </div>
              <div>
                <Label htmlFor="account-name">{t("onboarding.account.name")}</Label>
                <Input
                  id="account-name"
                  value={accountName}
                  onChange={(e) => setAccountName(e.target.value)}
                  placeholder={t("onboarding.account.namePlaceholder")}
                  maxLength={100}
                  className="mt-1"
                  disabled={busy}
                />
              </div>
              <div className="grid gap-4 sm:grid-cols-2">
                <div>
                  <Label htmlFor="account-type">{t("onboarding.account.type")}</Label>
                  <NativeSelect
                    id="account-type"
                    value={accountType}
                    onChange={(e) => setAccountType(Number(e.target.value) as AccountType)}
                    className="mt-1"
                    disabled={busy}
                  >
                    {ACCOUNT_TYPES.map((type) => (
                      <option key={type} value={type}>
                        {t(`onboarding.account.types.${type}`)}
                      </option>
                    ))}
                  </NativeSelect>
                </div>
                <div>
                  <Label htmlFor="account-currency">{t("onboarding.account.currency")}</Label>
                  <CurrencySelect id="account-currency" value={accountCurrency} onValueChange={setAccountCurrency} className="mt-1" disabled={busy} />
                </div>
              </div>
              <div>
                <Label htmlFor="account-balance">{t("onboarding.account.balance")}</Label>
                <Input
                  id="account-balance"
                  type="number"
                  inputMode="decimal"
                  step="0.01"
                  value={balance}
                  onChange={(e) => setBalance(e.target.value)}
                  className="mt-1"
                  disabled={busy}
                />
                <p className="mt-1 text-sm text-muted-foreground">{t("onboarding.account.balanceHint")}</p>
              </div>
            </section>
          )}

          {step === "voice" && (
            <section className="space-y-6">
              <div>
                <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.voice.title")}</h1>
                <p className="mt-2 text-muted-foreground">{t("onboarding.voice.description")}</p>
              </div>
              <VoiceLanguagePicker value={voiceLanguage} onChange={setVoiceLanguage} disabled={busy} />
              <div className="rounded-lg border border-border p-4">
                <div className="mb-2 font-medium text-foreground">{t("onboarding.voice.micTitle")}</div>
                {mic === "ok" ? (
                  <p className="flex items-center gap-2 text-sm text-success">
                    <CheckCircle2 className="h-4 w-4" /> {t("onboarding.voice.micOk")}
                  </p>
                ) : (
                  <>
                    <Button type="button" variant="outline" onClick={checkMicrophone} disabled={mic === "checking"}>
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
          )}

          {step === "ai" && (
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
                    {aiSettings.serverAiAvailable ? t("onboarding.ai.builtInHint") : t("onboarding.ai.builtInUnavailable")}
                  </p>
                </div>
              )}
              <div className="rounded-lg border border-border p-4">
                <div className="mb-3 font-medium text-foreground">{t("onboarding.ai.ownKey")}</div>
                <AiKeySettings onChange={setAiSettings} />
              </div>
            </section>
          )}

          {step === "tryIt" && (
            <section className="space-y-6">
              <div>
                <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.tryIt.title")}</h1>
                <p className="mt-2 text-muted-foreground">{t("onboarding.tryIt.description")}</p>
              </div>
              <form
                className="flex flex-col gap-2 sm:flex-row"
                onSubmit={(e) => {
                  e.preventDefault();
                  void runTry();
                }}
              >
                <Label htmlFor="try-text" className="sr-only">
                  {t("onboarding.tryIt.title")}
                </Label>
                <Input
                  id="try-text"
                  value={tryText}
                  onChange={(e) => setTryText(e.target.value)}
                  placeholder={t("onboarding.tryIt.placeholder")}
                  maxLength={500}
                  disabled={busy}
                />
                <Button type="submit" disabled={busy || !tryText.trim()}>
                  {busy && <Loader2 className="animate-spin" />}
                  {busy ? t("onboarding.tryIt.running") : t("onboarding.tryIt.run")}
                </Button>
              </form>
              {tryResult && (
                <div className="rounded-lg border border-border p-4">
                  {tryResult.length === 0 ? (
                    <p className="text-sm text-muted-foreground">{t("onboarding.tryIt.noResult")}</p>
                  ) : (
                    <>
                      <div className="mb-2 text-sm font-medium text-foreground">{t("onboarding.tryIt.result")}</div>
                      <ul className="space-y-1">
                        {tryResult.map((tx, i) => (
                          <li key={i} className="flex justify-between gap-4 text-sm">
                            <span className="text-foreground">{tx.description}</span>
                            <span className="tabular-nums text-muted-foreground">
                              {formatCurrency(tx.amount, (tx.currency || selectedCurrency) as CurrencyCodeType)}
                            </span>
                          </li>
                        ))}
                      </ul>
                    </>
                  )}
                </div>
              )}
              <p className="flex items-center gap-2 text-sm text-muted-foreground">
                <Mic className="h-4 w-4" /> {t("onboarding.tryIt.voiceTip")}
              </p>
            </section>
          )}

          {error && (
            <p role="alert" className="mt-6 text-sm text-destructive">
              {error}
            </p>
          )}

          <footer className="mt-8 flex flex-wrap items-center justify-between gap-3">
            {/* Nothing to go back to on the first step: hidden (also from screen readers) but keeps its space */}
            <Button
              variant="ghost"
              onClick={() => goTo(stepIndex - 1)}
              disabled={busy || stepIndex === 0}
              className={cn(stepIndex === 0 && "invisible")}
            >
              {t("onboarding.back")}
            </Button>
            <div className="flex flex-wrap gap-2">
              <NextButton
                step={step}
                busy={busy}
                tried={!!tryResult?.length}
                onFinish={finish}
                onSkip={() => goTo(stepIndex + 1)}
                onSave={saveAndContinue}
              />
            </div>
          </footer>
        </main>
      </div>
    </div>
  );
}
