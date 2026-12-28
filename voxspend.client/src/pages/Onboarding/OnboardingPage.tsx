import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { Logo } from "@/components/brand/Logo";
import { Button } from "@/components/ui/button";
import { useUserStore } from "@/stores/userStore";
import accountService from "@/services/api/accountService";
import voiceService from "@/services/api/voiceService";
import type { UserProfile } from "@/services/api/userService";
import userAiService, { type UserAiSettings } from "@/services/api/userAiService";
import { Account, AccountType, CreateTransactionRequest } from "@/types";
import { CurrencyCode, CurrencyCodeType } from "@/types/currency";
import { cn } from "@/lib/utils";
import { toBackendLanguage } from "@/lib/appLanguage";
import { onboardingCurrency } from "@/lib/guessCurrency";
import { WelcomeStep } from "./steps/WelcomeStep";
import { AccountStep } from "./steps/AccountStep";
import { VoiceStep, type MicState } from "./steps/VoiceStep";
import { AiStep } from "./steps/AiStep";
import { TryItStep } from "./steps/TryItStep";

// "Try it" comes right after the welcome: seeing a sentence turn into a transaction is the point of the app,
// so it comes before the settings. AI setup is last, and only shown when the server has no built-in AI
// (otherwise there is nothing to decide: an own key can be added in Settings any time).
const STEPS = ["welcome", "tryIt", "account", "voice", "ai"] as const;
type Step = (typeof STEPS)[number];

// v2: the steps were reordered, so an index saved under the old key would point at the wrong step
const STEP_STORAGE_KEY = "onboarding-step-v2";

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

function NextButton({
  step,
  isLast,
  busy,
  tried,
  onSkip,
  onSave,
}: Readonly<{ step: Step; isLast: boolean; busy: boolean; tried: boolean; onSkip: () => void; onSave: () => void }>) {
  const { t } = useTranslation();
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
      {busy ? t("onboarding.saving") : t(isLast ? "onboarding.finish" : "onboarding.next")}
    </Button>
  );
}

/**
 * First-run setup: currency, first account, voice language, AI (built-in or own key) and a test
 * transaction. Every step saves as soon as the user continues, so leaving halfway loses nothing.
 */
export default function OnboardingPage() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { profile, fetchProfile, updatePreferences, completeOnboarding } = useUserStore();

  const [storedStepIndex, setStepIndex] = useState(readStoredStep);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [currency, setCurrency] = useState<CurrencyCodeType | null>(null);
  const selectedCurrency: CurrencyCodeType = currency ?? CurrencyCode.USD;
  const [account, setAccount] = useState<Account | null>(null);
  /** null until the user types one: the name then follows the account type ("Cash", "Bank account") */
  const [typedAccountName, setTypedAccountName] = useState<string | null>(null);
  const [accountNameError, setAccountNameError] = useState<string>();
  const [accountType, setAccountType] = useState<AccountType>(AccountType.Checking);
  const [accountCurrency, setAccountCurrency] = useState<CurrencyCodeType>(CurrencyCode.USD);
  const [balance, setBalance] = useState("0");
  const [voiceLanguage, setVoiceLanguage] = useState<string | null>(null);
  const [mic, setMic] = useState<MicState>("idle");
  const [aiSettings, setAiSettings] = useState<UserAiSettings | null>(null);
  /** False until the server said whether it has a built-in AI (or the request failed) */
  const [aiChecked, setAiChecked] = useState(false);
  const aiRequest = useRef<Promise<UserAiSettings | null>>(Promise.resolve(null));
  const [tryText, setTryText] = useState("");
  const [tryResult, setTryResult] = useState<CreateTransactionRequest[] | null>(null);

  const accountName = typedAccountName ?? t(`onboarding.account.types.${accountType}`);
  const steps: readonly Step[] = aiSettings?.serverAiAvailable === false ? STEPS : STEPS.filter((s) => s !== "ai");
  // A step saved when there was one more to show
  const stepIndex = Math.min(storedStepIndex, steps.length - 1);
  const step = steps[stepIndex];
  const isLast = stepIndex === steps.length - 1;

  const errorText = useCallback(
    (err: unknown) => (err instanceof Error && err.message ? err.message : t("onboarding.errorFallback")),
    [t]
  );

  useEffect(() => {
    if (!profile) {
      fetchProfile().catch((err) => setError(errorText(err)));
    }
  }, [profile, fetchProfile, errorText]);

  useEffect(() => {
    if (profile) {
      setCurrency((prev) => prev ?? (onboardingCurrency(profile.defaultCurrency) as CurrencyCodeType));
      setVoiceLanguage((prev) => prev ?? profile.voiceLanguage ?? toBackendLanguage(i18n.language));
    }
  }, [profile, i18n.language]);

  useEffect(() => {
    accountService
      .getAccounts()
      .then((accounts) => {
        const first = accounts.find((a) => a.isDefault) ?? accounts[0] ?? null;
        setAccount(first);
        if (first) {
          if (first.name !== "Default Account") setTypedAccountName(first.name);
          setAccountType(first.type);
          const isUntouchedDefault =
            first.name === "Default Account" && !first.currencyLocked && Number(first.balance ?? 0) === 0;
          setAccountCurrency((isUntouchedDefault ? onboardingCurrency(first.currency) : first.currency) as CurrencyCodeType);
          setBalance(String(first.balance ?? 0));
        }
      })
      .catch((err) => setError(errorText(err)));
  }, [errorText]);

  useEffect(() => {
    // A failed request is treated as available: the step would have nothing to offer without its settings
    aiRequest.current = userAiService.getSettings().catch(() => null);
    void aiRequest.current.then((settings) => {
      setAiSettings(settings);
      setAiChecked(true);
    });
  }, []);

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
      setAccountNameError(t("onboarding.account.nameRequired"));
      return false;
    }
    setAccount(await saveFirstAccount(account, { name, type: accountType, balance, currency: accountCurrency }));
    return true;
  };

  const saveStep = async (current: UserProfile): Promise<boolean> => {
    switch (step) {
      case "welcome":
        await updatePreferences({ defaultCurrency: selectedCurrency, defaultLanguage: toBackendLanguage(i18n.language) });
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
          voiceLanguage: voiceLanguage ?? toBackendLanguage(i18n.language),
        });
        return true;
      default:
        return true;
    }
  };

  const saveAndContinue = async () => {
    if (!profile) return;
    setBusy(true);
    setError(null);
    try {
      const saved = await saveStep(profile);
      if (!saved) return;
      // Only finish once it is known that no AI step follows
      const aiStepFollows = step === "voice" && (await aiRequest.current)?.serverAiAvailable === false;
      if (isLast && !aiStepFollows) await finish();
      else goTo(stepIndex + 1);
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

  // Reloaded on the AI step: wait to learn whether it is shown, instead of flashing the step before it
  const waitingForAiStep = !aiChecked && storedStepIndex >= steps.length;

  if (!profile || waitingForAiStep) {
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

        <div className="mb-2 text-sm text-muted-foreground">
          {t("onboarding.stepOf", { current: stepIndex + 1, total: steps.length })}
        </div>
        <div className="mb-8 flex gap-1.5" aria-hidden>
          {steps.map((s, i) => (
            <div key={s} className={cn("h-1.5 flex-1 rounded-full", i <= stepIndex ? "bg-primary" : "bg-muted")} />
          ))}
        </div>

        <main className="rounded-xl border border-border bg-card p-6 shadow sm:p-8">
          {step === "welcome" && (
            <WelcomeStep currency={selectedCurrency} onCurrencyChange={setCurrency} busy={busy} />
          )}

          {step === "account" && (
            <AccountStep
              accountName={accountName}
              onAccountNameChange={(name) => {
                setTypedAccountName(name);
                setAccountNameError(undefined);
              }}
              accountNameError={accountNameError}
              accountType={accountType}
              onAccountTypeChange={setAccountType}
              accountCurrency={accountCurrency}
              onAccountCurrencyChange={setAccountCurrency}
              balance={balance}
              onBalanceChange={setBalance}
              busy={busy}
            />
          )}

          {step === "voice" && (
            <VoiceStep
              voiceLanguage={voiceLanguage}
              onVoiceLanguageChange={setVoiceLanguage}
              mic={mic}
              onCheckMicrophone={checkMicrophone}
              busy={busy}
            />
          )}

          {step === "ai" && <AiStep aiSettings={aiSettings} onAiSettingsChange={setAiSettings} />}

          {step === "tryIt" && (
            <TryItStep
              tryText={tryText}
              onTryTextChange={setTryText}
              tryResult={tryResult}
              selectedCurrency={selectedCurrency}
              busy={busy}
              onRunTry={() => void runTry()}
            />
          )}

          {error && (
            <p role="alert" className="mt-6 text-sm text-destructive">
              {error}
            </p>
          )}

          <footer className="mt-8 flex flex-wrap items-center justify-between gap-3">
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
                isLast={isLast && aiChecked}
                busy={busy}
                tried={!!tryResult?.length}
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
