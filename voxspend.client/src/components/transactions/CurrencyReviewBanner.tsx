import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { AlertTriangle, Loader2 } from "lucide-react";
import TransactionService, { CurrencyMismatch } from "@/services/api/transactionService";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { useToast } from "@/hooks/use-toast";
import { formatCurrency } from "@/lib/formatters";
import { formatDate } from "@/lib/dateLocale";
import { getErrorMessage } from "@/lib/errors";
import { CurrencyCodeType } from "@/types";

const DISMISS_KEY = "voxspend.currencyReviewDismissed";

/**
 * One-time card for foreign-currency transactions saved before conversion existed, which took their amount
 * from the account 1:1 (20 USD as RM20). The user reviews and fixes them; nothing changes silently,
 * because they may already have corrected the balance by hand.
 */
export const CurrencyReviewBanner = ({ refreshKey, onFixed }: { refreshKey?: number; onFixed: () => void }) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [items, setItems] = useState<CurrencyMismatch[]>([]);
  const [open, setOpen] = useState(false);
  const [selected, setSelected] = useState<Set<number>>(new Set());
  const [busy, setBusy] = useState(false);
  const [dismissed, setDismissed] = useState(() => {
    try {
      return sessionStorage.getItem(DISMISS_KEY) === "1";
    } catch {
      return false;
    }
  });

  const load = useCallback(async () => {
    try {
      const found = await TransactionService.getCurrencyReview();
      setItems(found);
      setSelected(new Set(found.filter((f) => f.suggestedAccountAmount != null).map((f) => f.id)));
    } catch {
      setItems([]);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load, refreshKey]);

  if (items.length === 0 || dismissed) return null;

  const toggle = (id: number) =>
    setSelected((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });

  const fix = async () => {
    setBusy(true);
    try {
      const fixed = await TransactionService.fixCurrencyReview([...selected]);
      toast({ variant: "success", title: t("ux.reviewFixed", { count: fixed }) });
      setOpen(false);
      await load();
      onFixed();
    } catch (error) {
      toast({ variant: "destructive", title: t("error"), description: getErrorMessage(error, "") || undefined });
    } finally {
      setBusy(false);
    }
  };

  const later = () => {
    setDismissed(true);
    try {
      sessionStorage.setItem(DISMISS_KEY, "1");
    } catch {
      // only for this view then
    }
  };

  return (
    <>
      <div className="mb-5 flex flex-col gap-3 rounded-xl border border-warning-surface/50 bg-warning-surface/15 p-4 sm:flex-row sm:items-center" aria-live="polite">
        <AlertTriangle className="h-5 w-5 shrink-0 text-warning" aria-hidden />
        <div className="min-w-0 flex-1">
          <p className="text-sm font-medium text-foreground">{t("ux.reviewTitle", { count: items.length })}</p>
          <p className="text-xs text-muted-foreground">{t("ux.reviewHint")}</p>
        </div>
        <div className="flex gap-2">
          <Button variant="ghost" size="sm" onClick={later}>
            {t("ux.reviewLater")}
          </Button>
          <Button size="sm" onClick={() => setOpen(true)}>
            {t("ux.reviewOpen")}
          </Button>
        </div>
      </div>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>{t("ux.reviewTitle", { count: items.length })}</DialogTitle>
            <DialogDescription>{t("ux.reviewHint")}</DialogDescription>
          </DialogHeader>
          <ul className="divide-y divide-border rounded-lg border border-border">
            {items.map((item) => {
              const canFix = item.suggestedAccountAmount != null;
              return (
                <li key={item.id}>
                  <label className="flex cursor-pointer items-center gap-3 px-3 py-2.5 text-sm">
                    <Checkbox
                      checked={selected.has(item.id)}
                      disabled={!canFix}
                      onCheckedChange={() => toggle(item.id)}
                      aria-label={item.description}
                    />
                    <span className="min-w-0 flex-1">
                      <span className="block truncate font-medium text-foreground">{item.description}</span>
                      <span className="text-xs text-muted-foreground">
                        {formatDate(item.transactionDate, { month: "short", day: "numeric", year: "numeric" })} · {item.accountName}
                      </span>
                    </span>
                    <span className="grid shrink-0 grid-cols-3 gap-3 text-right text-xs tabular-nums">
                      <span>
                        <span className="block text-muted-foreground">{t("ux.reviewPaid")}</span>
                        {formatCurrency(item.amount, item.currency as CurrencyCodeType)}
                      </span>
                      <span>
                        <span className="block text-muted-foreground">{t("ux.reviewApplied")}</span>
                        <span className="text-destructive">{formatCurrency(item.appliedAmount, item.accountCurrency as CurrencyCodeType)}</span>
                      </span>
                      <span>
                        <span className="block text-muted-foreground">{t("ux.reviewSuggested")}</span>
                        {canFix
                          ? formatCurrency(item.suggestedAccountAmount as number, item.accountCurrency as CurrencyCodeType)
                          : t("ux.reviewNoRate")}
                      </span>
                    </span>
                  </label>
                </li>
              );
            })}
          </ul>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)} disabled={busy}>
              {t("cancel")}
            </Button>
            <Button onClick={() => void fix()} disabled={busy || selected.size === 0}>
              {busy && <Loader2 className="animate-spin" aria-hidden />}
              {t("ux.reviewFix", { count: selected.size })}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
};
