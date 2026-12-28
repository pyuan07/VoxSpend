import { useTranslation } from "react-i18next";
import { Input } from "@/components/ui/input";
import { FormField } from "@/components/ui/form-field";
import { Label } from "@/components/ui/label";
import { CurrencySelect } from "@/components/ui/currency-select";
import { NativeSelect } from "@/components/ui/native-select";
import { AccountType } from "@/types";
import type { CurrencyCodeType } from "@/types/currency";

const ACCOUNT_TYPES = [AccountType.Checking, AccountType.Savings, AccountType.Cash, AccountType.CreditCard, AccountType.Other];

interface AccountStepProps {
  accountName: string;
  onAccountNameChange: (value: string) => void;
  accountNameError?: string;
  accountType: AccountType;
  onAccountTypeChange: (value: AccountType) => void;
  accountCurrency: CurrencyCodeType;
  onAccountCurrencyChange: (value: CurrencyCodeType) => void;
  balance: string;
  onBalanceChange: (value: string) => void;
  busy: boolean;
}

export function AccountStep({
  accountName,
  onAccountNameChange,
  accountNameError,
  accountType,
  onAccountTypeChange,
  accountCurrency,
  onAccountCurrencyChange,
  balance,
  onBalanceChange,
  busy,
}: Readonly<AccountStepProps>) {
  const { t } = useTranslation();

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.account.title")}</h1>
        <p className="mt-2 text-muted-foreground">{t("onboarding.account.description")}</p>
      </div>
      <FormField id="account-name" label={t("onboarding.account.name")} error={accountNameError}>
        <Input
          value={accountName}
          onChange={(e) => onAccountNameChange(e.target.value)}
          placeholder={t("onboarding.account.namePlaceholder")}
          maxLength={100}
          disabled={busy}
        />
      </FormField>
      <div className="grid gap-4 sm:grid-cols-2">
        <div>
          <Label htmlFor="account-type">{t("onboarding.account.type")}</Label>
          <NativeSelect
            id="account-type"
            value={accountType}
            onChange={(e) => onAccountTypeChange(Number(e.target.value) as AccountType)}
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
          <CurrencySelect
            id="account-currency"
            value={accountCurrency}
            onValueChange={onAccountCurrencyChange}
            className="mt-1"
            disabled={busy}
          />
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
          onChange={(e) => onBalanceChange(e.target.value)}
          className="mt-1"
          disabled={busy}
        />
        <p className="mt-1 text-sm text-muted-foreground">{t("onboarding.account.balanceHint")}</p>
      </div>
    </section>
  );
}
