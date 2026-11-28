import { useTranslation } from "react-i18next";
import { useRegisterSW } from "virtual:pwa-register/react";
import { RefreshCw, X } from "lucide-react";
import { Button } from "@/components/ui/button";

const UPDATE_CHECK_INTERVAL_MS = 60 * 60 * 1000;

/**
 * Registers the service worker and, when a new version has been downloaded, offers to reload
 * into it. Nothing reloads by itself, so unsaved transaction drafts are never lost.
 */
export const UpdatePrompt = () => {
  const { t } = useTranslation();
  const {
    needRefresh: [needRefresh, setNeedRefresh],
    updateServiceWorker,
  } = useRegisterSW({
    onRegisteredSW(_swUrl, registration) {
      // Long-lived tabs and installed apps also pick up new releases.
      if (registration) setInterval(() => void registration.update(), UPDATE_CHECK_INTERVAL_MS);
    },
  });

  if (!needRefresh) return null;

  return (
    <div
      role="status"
      className="fixed inset-x-4 bottom-[calc(5.5rem+env(safe-area-inset-bottom))] z-50 mx-auto flex max-w-md items-center gap-3 rounded-xl border border-border bg-card p-3 pl-4 text-sm shadow-lg lg:bottom-4 lg:left-auto lg:right-4 lg:mx-0"
    >
      <span className="min-w-0 flex-1 text-foreground">{t("pwa.updateReady")}</span>
      <Button size="sm" className="shrink-0 gap-1.5" onClick={() => void updateServiceWorker(true)}>
        <RefreshCw className="h-4 w-4" aria-hidden />
        {t("pwa.reload")}
      </Button>
      <Button
        size="sm"
        variant="ghost"
        className="h-9 w-9 shrink-0 p-0"
        onClick={() => setNeedRefresh(false)}
        aria-label={t("pwa.dismiss")}
      >
        <X className="h-4 w-4" aria-hidden />
      </Button>
    </div>
  );
};
