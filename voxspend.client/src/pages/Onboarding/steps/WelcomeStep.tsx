import { useTranslation } from "react-i18next";
import { Label } from "@/components/ui/label";
import { CurrencySelect } from "@/components/ui/currency-select";
import { LanguageSwitcher } from "@/components/ui/language-switcher";
import type { CurrencyCodeType } from "@/types/currency";

interface WelcomeStepProps {
  currency: CurrencyCodeType;
  onCurrencyChange: (value: CurrencyCodeType) => void;
  busy: boolean;
}

export function WelcomeStep({ currency, onCurrencyChange, busy }: Readonly<WelcomeStepProps>) {
  const { t } = useTranslation();

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.welcome.title")}</h1>
        <p className="mt-2 text-muted-foreground">{t("onboarding.welcome.description")}</p>
      </div>
      <div>
        <Label htmlFor="onboarding-currency">{t("onboarding.welcome.currency")}</Label>
        <CurrencySelect id="onboarding-currency" value={currency} onValueChange={onCurrencyChange} className="mt-1" disabled={busy} />
        <p className="mt-1 text-sm text-muted-foreground">{t("onboarding.welcome.currencyHint")}</p>
      </div>
      <div>
        <Label htmlFor="onboarding-language">{t("onboarding.welcome.appLanguage")}</Label>
        <div className="mt-1">
          <LanguageSwitcher variant="select" id="onboarding-language" />
        </div>
      </div>
    </section>
  );
}
