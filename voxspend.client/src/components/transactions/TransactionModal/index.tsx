import { useCallback, useEffect, useMemo, useRef, useState, KeyboardEvent } from "react";
import { useTranslation } from "react-i18next";
import { CalendarDaysIcon, Loader2Icon, PlaneIcon, PlusIcon, SparklesIcon, XIcon } from "lucide-react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { formatDate } from "@/lib/dateLocale";
import { CreateTransactionRequest, CurrencyCode, CurrencyCodeType } from "@/types";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { ToastAction } from "@/components/ui/toast";
import { useToast } from "@/hooks/use-toast";
import { formatCurrency } from "@/lib/formatters";
import { amountSign, amountTone } from "@/lib/money";
import { cn } from "@/lib/utils";
import { useVoiceStore } from "@/stores/voiceStore";
import { useUserStore } from "@/stores/userStore";
import { useCategoryStore } from "@/stores/categoryStore";
import { useAccountStore } from "@/stores/accountStore";
import QuickEntry from "./QuickEntry";
import DraftCard from "./DraftCard";
import currencyService from "@/services/api/currencyService";
import { readPayWith, writePayWith } from "@/lib/payWith";
import { currencyName, travelHint } from "@/lib/travelHint";
import {
  TransactionDraft,
  accountCurrencyOf,
  accountTotals,
  hasCharged,
  needsConversion,
  withRate,
  blankDraft,
  datePart,
  fromExtracted,
  isValidDraft,
  needsReview,
  toRequest,
  todayLocal,
  withDate,
} from "./drafts";

interface TransactionModalProps {
  isOpen: boolean;
  onClose: () => void;
  /** Should throw if saving fails, so the drafts stay open for another try. */
  onSubmit: (_transactions: CreateTransactionRequest | CreateTransactionRequest[]) => Promise<void> | void;
  isSubmitting: boolean;
  submitError?: string;
  title?: string;
  defaultCurrency?: CurrencyCodeType;
  pendingTransactions?: CreateTransactionRequest[];
  /** "YYYY-MM-DD" new drafts default to (e.g. the day picked on the calendar); undefined = today. */
  defaultDate?: string;
}

/** Per-device memory of the "Pay with" account. */
const PAY_WITH_KEY = "voxspend.payWithAccount";
/** The travel hint's currency once dismissed (per browser session). */
const TRAVEL_HINT_KEY = "voxspend.travelHintDismissed";

const isMac = typeof navigator !== "undefined" && /Mac|iPhone|iPad/.test(navigator.platform);

/**
 * Add one or many transactions: say or type a note, the AI turns it into editable cards,
 * fix anything that looks wrong, then save them all at once.
 * Phones get a bottom sheet with the input near the thumb; desktops get a centred dialog with keyboard shortcuts.
 */
const TransactionModal = ({
  isOpen,
  onClose,
  onSubmit,
  isSubmitting,
  submitError,
  title,
  defaultCurrency = CurrencyCode.USD,
  pendingTransactions = [],
  defaultDate,
}: TransactionModalProps) => {
  const { t, i18n } = useTranslation();
  const { toast } = useToast();
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const { profile, fetchProfile } = useUserStore();
  const { categories, fetchCategories } = useCategoryStore();
  const { accounts, fetchAccounts } = useAccountStore();
  // Tell "no accounts yet" apart from "still loading"
  const [accountsLoaded, setAccountsLoaded] = useState(false);
  const { error: voiceError, resetState: resetVoice, clearError: clearVoiceError } = useVoiceStore();

  const [drafts, setDrafts] = useState<TransactionDraft[]>([]);
  const [showErrors, setShowErrors] = useState(false);
  const [saving, setSaving] = useState(false);
  const [confirmDiscard, setConfirmDiscard] = useState(false);
  const entryRef = useRef<HTMLTextAreaElement>(null);
  /** "Pay with": the account new and spoken drafts use when none is named (remembered on this device). */
  const [payWithId, setPayWithId] = useState<number | undefined>(undefined);
  const rateTried = useRef(new Set<string>());
  const listRef = useRef<HTMLDivElement>(null);
  const draftCount = useRef(0);

  const currency = (profile?.defaultCurrency as CurrencyCodeType) || defaultCurrency;
  const activeAccounts = useMemo(() => accounts.filter((a) => a.isActive), [accounts]);
  const isBusy = saving || isSubmitting;

  useEffect(() => {
    if (!isOpen) return;
    setDrafts(fromExtracted(pendingTransactions));
    if (!profile) fetchProfile().catch(() => undefined);
    if (categories.length === 0) fetchCategories();
    if (accounts.length === 0) {
      setAccountsLoaded(false);
      Promise.resolve(fetchAccounts())
        .catch(() => undefined)
        .finally(() => setAccountsLoaded(true));
    } else {
      setAccountsLoaded(true);
    }
    // Only when the modal opens
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isOpen]);

  useEffect(() => {
    if (isOpen) return;
    resetVoice();
    setDrafts([]);
    setShowErrors(false);
  }, [isOpen, resetVoice]);

  useEffect(() => {
    if (!voiceError) return;
    toast({ variant: "destructive", title: t("voiceInputError"), description: voiceError });
    clearVoiceError();
  }, [voiceError, toast, t, clearVoiceError]);

  const addExtracted = useCallback(
    (transactions: CreateTransactionRequest[]) => {
      if (transactions.length === 0) {
        toast({ variant: "destructive", title: t("noTransactionsFound"), description: t("noTransactionsDetected") });
        return;
      }
      // Recording for a past day (calendar): the AI dates undated items "today", so move those to that day.
      const dated =
        defaultDate && defaultDate !== todayLocal()
          ? transactions.map((tx) =>
              datePart(tx.transactionDate) === todayLocal()
                ? { ...tx, transactionDate: withDate(tx.transactionDate, defaultDate) }
                : tx
            )
          : transactions;
      setDrafts((current) => [...current, ...fromExtracted(dated)]);
    },
    [toast, t, defaultDate]
  );

  // Reading a note and saving fail for different reasons, so the title says which one it was
  const showReadError = useCallback(
    (message: string) => toast({ variant: "destructive", title: t("ux.couldNotRead"), description: message }),
    [toast, t]
  );

  const updateDraft = useCallback(
    (changed: TransactionDraft) => setDrafts((current) => current.map((d) => (d.key === changed.key ? changed : d))),
    []
  );

  const removeDraft = useCallback(
    (key: string) => setDrafts((current) => current.filter((d) => d.key !== key)),
    []
  );

  const addBlank = () =>
    setDrafts((current) => [...current, blankDraft(categories, activeAccounts, currency, defaultDate, payWithId)]);

  // Each time the sheet opens: the "Pay with" account still remembered (lib/payWith: same day, used in
  // the last few hours), else the default account
  const payWithPicked = useRef(false);
  useEffect(() => {
    if (!isOpen) {
      payWithPicked.current = false;
      return;
    }
    if (payWithPicked.current || activeAccounts.length === 0) return;
    payWithPicked.current = true;
    let remembered: number | undefined;
    try {
      remembered = readPayWith(localStorage.getItem(PAY_WITH_KEY));
    } catch {
      remembered = undefined;
    }
    const start =
      activeAccounts.find((a) => a.id === remembered) ?? activeAccounts.find((a) => a.isDefault) ?? activeAccounts[0];
    setPayWithId(start.id);
  }, [isOpen, activeAccounts]);

  const rememberPayWith = (id: number | undefined) => {
    if (!id) return;
    try {
      localStorage.setItem(PAY_WITH_KEY, writePayWith(id));
    } catch {
      // storage blocked: the choice lasts while the sheet is open
    }
  };

  const choosePayWith = (id: number) => {
    setPayWithId(id);
    rememberPayWith(id);
  };

  // Abroad (by the device's time zone): offer an account in the local currency, or say to name it
  const [travelDismissed, setTravelDismissed] = useState<string | null>(() => {
    try {
      return sessionStorage.getItem(TRAVEL_HINT_KEY);
    } catch {
      return null;
    }
  });
  const payWithAccount = activeAccounts.find((a) => a.id === payWithId);
  const hint = useMemo(() => {
    let zone: string | undefined;
    try {
      zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    } catch {
      zone = undefined;
    }
    return travelHint(zone, profile?.defaultCurrency, payWithAccount?.currency, activeAccounts);
  }, [profile?.defaultCurrency, payWithAccount?.currency, activeAccounts]);
  const showHint = !!hint && travelDismissed !== hint.currency;
  const dismissHint = () => {
    if (!hint) return;
    setTravelDismissed(hint.currency);
    try {
      sessionStorage.setItem(TRAVEL_HINT_KEY, hint.currency);
    } catch {
      // shown again next time the sheet mounts
    }
  };

  // A draft in another currency than its account: fetch a rate so it shows (and saves) what the account is
  // charged. No rate: the card asks for the amount instead; it is never saved 1:1.
  useEffect(() => {
    for (const draft of drafts) {
      if (!needsConversion(draft, activeAccounts) || hasCharged(draft, activeAccounts)) continue;
      const accountCurrency = accountCurrencyOf(draft, activeAccounts)!;
      const attempt = `${draft.key}:${accountCurrency}:${draft.currency}`;
      if (rateTried.current.has(attempt)) continue;
      rateTried.current.add(attempt);
      currencyService
        .getExchangeRate(accountCurrency, draft.currency)
        .then((result) => {
          if (!result.isAvailable || !result.rate) return;
          setDrafts((current) =>
            current.map((d) =>
              d.key === draft.key &&
              d.currency === draft.currency &&
              accountCurrencyOf(d, activeAccounts) === accountCurrency &&
              !hasCharged(d, activeAccounts)
                ? withRate(d, result.rate as number, accountCurrency)
                : d
            )
          );
        })
        .catch(() => undefined);
    }
  }, [drafts, activeAccounts]);
  const forPastDay = !!defaultDate && defaultDate !== todayLocal();

  const requestClose = () => {
    if (isBusy) return;
    if (drafts.length > 0) {
      setConfirmDiscard(true);
      return;
    }
    onClose();
  };

  const saveAll = async () => {
    if (drafts.length === 0 || isBusy) return;
    if (drafts.some((d) => !isValidDraft(d, activeAccounts))) {
      setShowErrors(true);
      toast({ variant: "destructive", title: t("fixHighlightedItems") });
      // Take the user to the first card to fix, with its first missing field focused
      requestAnimationFrame(() => {
        const card = listRef.current?.querySelector<HTMLElement>("[data-invalid]");
        card?.scrollIntoView({ behavior: "smooth", block: "center" });
        card?.querySelector<HTMLElement>("[aria-invalid]")?.focus({ preventScroll: true });
      });
      return;
    }
    setSaving(true);
    try {
      const requests = drafts.map((d) => toRequest(d, categories, t));
      await onSubmit(requests.length === 1 ? requests[0] : requests);
      // Used just now: keep "Pay with" for the next few hours
      rememberPayWith(payWithId);
      // Say what was saved (count and net), and offer a way to it unless the list is already on screen.
      const summary = totals
        .map(([code, amount]) => `${amount >= 0 ? "+" : "−"}${formatCurrency(Math.abs(amount), code)}`)
        .join(" · ");
      toast({
        variant: "success",
        title: t("ux.savedCount", { count: requests.length }),
        description: summary || undefined,
        action:
          pathname === "/transactions" || pathname === "/dashboard" ? undefined : (
            <ToastAction altText={t("ux.view")} onClick={() => navigate("/transactions")}>
              {t("ux.view")}
            </ToastAction>
          ),
      });
      setDrafts([]);
      onClose();
    } catch (error) {
      toast({
        variant: "destructive",
        title: t("ux.couldNotSave"),
        description: error instanceof Error ? error.message : t("failedToSubmitTransactions"),
      });
    } finally {
      setSaving(false);
    }
  };

  const onKeyDown = (e: KeyboardEvent) => {
    if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) {
      e.preventDefault();
      void saveAll();
    }
  };

  // What leaves (or reaches) each account, in the account's own currency
  const totals = useMemo(() => accountTotals(drafts, activeAccounts), [drafts, activeAccounts]);

  const reviewCount = drafts.filter(needsReview).length;

  // When new drafts arrive, bring them into view: the first one the AI was unsure about, else the newest.
  useEffect(() => {
    const previous = draftCount.current;
    draftCount.current = drafts.length;
    if (drafts.length <= previous) return;
    const added = drafts.slice(previous);
    const target = added.find(needsReview) ?? added[added.length - 1];
    requestAnimationFrame(() =>
      listRef.current
        ?.querySelector<HTMLElement>(`[data-key="${target.key}"]`)
        ?.scrollIntoView({ behavior: "smooth", block: "nearest" })
    );
  }, [drafts]);

  return (
    <>
    <Dialog open={isOpen} onOpenChange={(open) => !open && requestClose()}>
      <DialogContent
        onKeyDown={onKeyDown}
        onOpenAutoFocus={(e) => {
          // Don't pop up the phone keyboard; on desktop, jump straight into the input.
          e.preventDefault();
          if (window.matchMedia("(pointer: fine)").matches) entryRef.current?.focus();
        }}
        // The shared DialogContent already makes this a bottom sheet on phones; this layout keeps
        // the drafts scrolling between a fixed header and a fixed input + save bar.
        className="flex flex-col gap-0 overflow-hidden border-border bg-card p-0 sm:p-0 sm:max-w-2xl"
      >
        <DialogHeader className="order-0 space-y-1 px-4 pb-3 pt-6 text-left sm:px-6 sm:pt-5">
          <DialogTitle className="text-lg text-foreground">{title || t("addNewTransaction")}</DialogTitle>
          <DialogDescription className="text-sm">{t("addTransactionIntro")}</DialogDescription>
          {forPastDay && (
            <p className="flex items-center gap-1.5 text-sm font-medium text-primary">
              <CalendarDaysIcon className="h-4 w-4" aria-hidden />
              {t("ux.recordForDay", { date: formatDate(`${defaultDate}T12:00:00`, { dateStyle: "medium" }) })}
            </p>
          )}
        </DialogHeader>

        <div
          className={cn(
            "order-3 border-t border-border px-4 pt-3 sm:order-1 sm:border-b sm:border-t-0 sm:px-6 sm:pt-0",
            // Without the save bar this is the bottom of the phone's sheet
            drafts.length > 0 ? "pb-2 sm:pb-4" : "safe-area-bottom"
          )}
        >
          {activeAccounts.length > 1 && payWithId !== undefined && (
            <label className="mb-2 inline-flex max-w-full items-center gap-1.5 rounded-full border border-border bg-muted/50 py-1 pl-3 pr-1 text-xs [@media(pointer:coarse)]:py-0 text-muted-foreground">
              <span className="shrink-0">{t("ux.payWith")}</span>
              <select
                value={payWithId}
                onChange={(e) => choosePayWith(Number(e.target.value))}
                className="min-w-0 truncate rounded-full border-0 bg-transparent py-0.5 pl-1 pr-7 text-xs font-medium text-foreground focus:ring-2 focus:ring-ring"
              >
                {activeAccounts.map((a) => (
                  <option key={a.id} value={a.id}>
                    {a.name} ({a.currency})
                  </option>
                ))}
              </select>
            </label>
          )}
          {showHint && hint && (
            <div className="mb-2 flex items-center gap-2 rounded-lg border border-primary/25 bg-primary/5 px-3 py-1.5 text-xs" aria-live="polite">
              <PlaneIcon className="h-3.5 w-3.5 shrink-0 text-primary" aria-hidden />
              <p className="min-w-0 flex-1 text-foreground">
                {hint.kind === "switch"
                  ? t("ux.travelSwitch", { currency: currencyName(hint.currency, i18n.language), account: hint.accountName })
                  : t("ux.travelSay", { currency: currencyName(hint.currency, i18n.language) })}
              </p>
              {hint.kind === "switch" && (
                <button
                  type="button"
                  onClick={() => choosePayWith(hint.accountId)}
                  className="min-h-0 shrink-0 rounded px-1 py-1 font-medium text-primary hover:underline"
                >
                  {t("ux.travelSwitchAction")}
                </button>
              )}
              <button
                type="button"
                onClick={dismissHint}
                aria-label={t("ux.travelDismiss")}
                className="min-h-0 shrink-0 rounded p-1 text-muted-foreground hover:text-foreground"
              >
                <XIcon className="h-3.5 w-3.5" aria-hidden />
              </button>
            </div>
          )}
          <QuickEntry ref={entryRef} onExtracted={addExtracted} onError={showReadError} accountId={payWithId} />
        </div>

        <div ref={listRef} className="order-2 min-h-[8rem] flex-1 overflow-y-auto overscroll-contain bg-muted/30 px-4 py-3 sm:px-6 sm:py-4">
          {submitError && (
            <div className="mb-3 rounded-md border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
              {submitError}
            </div>
          )}

          {drafts.length === 0 ? (
            <div className="flex h-full flex-col items-center justify-center gap-2 py-6 text-center">
              <SparklesIcon className="h-6 w-6 text-primary" />
              <p className="text-sm font-medium text-foreground">{t("noDraftsTitle")}</p>
              <p className="max-w-sm text-sm text-muted-foreground">{t("noDraftsExample")}</p>
            </div>
          ) : (
            <div className="space-y-2">
              {reviewCount > 0 && <p className="text-xs font-medium text-warning">{t("draftsNeedReview", { count: reviewCount })}</p>}
              {drafts.map((draft) => (
                <DraftCard
                  key={draft.key}
                  draft={draft}
                  categories={categories}
                  accounts={activeAccounts}
                  showErrors={showErrors}
                  onChange={updateDraft}
                  onRemove={removeDraft}
                />
              ))}
            </div>
          )}

          {accountsLoaded && activeAccounts.length === 0 ? (
            // Transactions need an account; say so instead of showing a greyed-out button.
            <p className="mt-3 text-center text-sm text-muted-foreground">
              {t("ux.noAccountsForManual")}{" "}
              <Link to="/accounts" onClick={onClose} className="font-medium text-primary underline-offset-4 hover:underline">
                {t("ux.addAccount")}
              </Link>
            </p>
          ) : (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={addBlank}
              disabled={activeAccounts.length === 0}
              className="mt-2 w-full justify-center text-muted-foreground"
            >
              <PlusIcon className="mr-1.5 h-4 w-4" />
              {t("addManually")}
            </Button>
          )}
        </div>

        {/* Nothing to save yet: no bar */}
        {drafts.length > 0 && (
        <div className="safe-area-bottom order-4 flex items-center gap-3 border-t border-border bg-card px-4 pt-3 sm:px-6 sm:pb-4">
          <div className="min-w-0 flex-1 text-sm">
            {totals.map(([code, amount]) => (
                <div
                  key={code}
                  className={cn(
                    "truncate font-semibold tabular-nums",
                    amountTone(amount)
                  )}
                >
                  {amountSign(amount)}
                  {formatCurrency(Math.abs(amount), code)}
                </div>
            ))}
          </div>
          <Button
            type="button"
            onClick={saveAll}
            disabled={isBusy}
            className="h-12 shrink-0 px-5 text-base sm:h-10 sm:text-sm"
          >
            {isBusy && <Loader2Icon className="mr-2 h-4 w-4 animate-spin" />}
            {t("saveCount", { count: drafts.length })}
            <kbd className="ml-2 hidden rounded border border-primary-foreground/30 px-1 text-[10px] font-normal opacity-80 sm:inline">
              {isMac ? "⌘" : "Ctrl"}↵
            </kbd>
          </Button>
        </div>
        )}
      </DialogContent>
    </Dialog>
    <ConfirmDialog
      open={confirmDiscard}
      onOpenChange={setConfirmDiscard}
      title={t("discardDraftsTitle")}
      description={t("discardDraftsConfirm")}
      confirmLabel={t("discard")}
      cancelLabel={t("keepEditing")}
      onConfirm={() => {
        setDrafts([]);
        onClose();
      }}
    />
    </>
  );
};

export default TransactionModal;
