import { useTranslation } from "react-i18next";
import { Mic } from "lucide-react";
import { useQuickAddStore } from "@/stores/quickAddStore";

/**
 * The dashboard's main action: a wide "say or type what you spent" bar that opens the add sheet.
 * Recording is what the app is for, so it gets the most prominent spot on the home page.
 */
export const CaptureBar = () => {
  const { t } = useTranslation();
  const open = useQuickAddStore((state) => state.open);

  return (
    <button
      type="button"
      onClick={open}
      className="group mb-6 flex w-full items-center gap-3 rounded-2xl border border-input bg-card p-2 pl-4 text-left shadow-sm transition-colors hover:border-primary/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
      <span className="min-w-0 flex-1">
        <span className="block truncate text-base text-muted-foreground">{t("ux.capturePrompt")}</span>
        <span className="hidden text-xs text-muted-foreground/80 sm:block">
          {t("ux.captureHint")}{" "}
          <kbd className="rounded border border-border bg-muted px-1 font-sans text-[11px]">N</kbd>
        </span>
      </span>
      <span
        aria-hidden
        className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full bg-primary text-primary-foreground shadow transition-transform group-hover:scale-105"
      >
        <Mic className="h-5 w-5" />
      </span>
    </button>
  );
};
