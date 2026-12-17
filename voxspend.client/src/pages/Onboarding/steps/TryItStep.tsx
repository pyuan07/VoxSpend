import { useTranslation } from "react-i18next";
import { Loader2, Mic } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { formatCurrency } from "@/lib/formatters";
import type { CreateTransactionRequest } from "@/types";
import type { CurrencyCodeType } from "@/types/currency";

interface TryItStepProps {
  tryText: string;
  onTryTextChange: (value: string) => void;
  tryResult: CreateTransactionRequest[] | null;
  selectedCurrency: CurrencyCodeType;
  busy: boolean;
  onRunTry: () => void;
}

export function TryItStep({
  tryText,
  onTryTextChange,
  tryResult,
  selectedCurrency,
  busy,
  onRunTry,
}: Readonly<TryItStepProps>) {
  const { t } = useTranslation();

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-foreground">{t("onboarding.tryIt.title")}</h1>
        <p className="mt-2 text-muted-foreground">{t("onboarding.tryIt.description")}</p>
      </div>
      <form
        className="flex flex-col gap-2 sm:flex-row"
        onSubmit={(e) => {
          e.preventDefault();
          onRunTry();
        }}
      >
        <Label htmlFor="try-text" className="sr-only">
          {t("onboarding.tryIt.title")}
        </Label>
        <Input
          id="try-text"
          value={tryText}
          onChange={(e) => onTryTextChange(e.target.value)}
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
  );
}
