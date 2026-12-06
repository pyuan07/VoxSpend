import { useTranslation } from "react-i18next";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { GO_TO_KEYS } from "@/hooks/useKeyboardShortcuts";

const Kbd = ({ children }: { children: string }) => (
  <kbd className="min-w-6 rounded border border-border bg-muted px-1.5 py-0.5 text-center font-sans text-xs text-foreground">{children}</kbd>
);

/** The list of keyboard shortcuts ("?"). */
export const ShortcutsDialog = ({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) => {
  const { t } = useTranslation();
  const pageNames: Record<string, string> = {
    "/dashboard": t("dashboard"),
    "/transactions": t("transactions"),
    "/calendar": t("calendar"),
    "/budgets": t("budgets.title"),
    "/reports": t("reports.title"),
    "/accounts": t("accounts"),
    "/assistant": t("assistant.nav"),
    "/profile": t("ux.settings"),
  };
  const rows: [string[], string][] = [
    [["N"], t("ux.shortcutRecord")],
    [["/"], t("ux.shortcutSearch")],
    [["?"], t("ux.shortcutHelp")],
    ...Object.entries(GO_TO_KEYS).map(([key, path]) => [["G", key.toUpperCase()], pageNames[path]] as [string[], string]),
  ];

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("ux.shortcutsTitle")}</DialogTitle>
          <DialogDescription>{t("ux.shortcutsDescription")}</DialogDescription>
        </DialogHeader>
        <dl className="divide-y divide-border">
          {rows.map(([keys, label]) => (
            <div key={keys.join("")} className="flex items-center justify-between gap-4 py-2 text-sm">
              <dt className="text-foreground">{label}</dt>
              <dd className="flex items-center gap-1">
                {keys.map((key, i) => (
                  <span key={key} className="flex items-center gap-1">
                    {i > 0 && <span className="text-xs text-muted-foreground">{t("ux.shortcutThen")}</span>}
                    <Kbd>{key}</Kbd>
                  </span>
                ))}
              </dd>
            </div>
          ))}
        </dl>
      </DialogContent>
    </Dialog>
  );
};
