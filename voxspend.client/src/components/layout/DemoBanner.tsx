import { useTranslation } from "react-i18next";
import { FlaskConical } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useAuthStore } from "@/stores/useAuthStore";
import { useUserStore } from "@/stores/userStore";

/** Tells a demo visitor that the records are made up and temporary, with a way to a real account. */
export const DemoBanner = () => {
  const { t } = useTranslation();
  const isDemo = useUserStore((state) => state.profile?.isDemo === true);
  const logout = useAuthStore((state) => state.logout);
  if (!isDemo) return null;

  const createAccount = async () => {
    await logout(false);
    window.location.assign("/register");
  };

  return (
    <div className="mb-4 flex flex-wrap items-center justify-between gap-x-4 gap-y-1 rounded-xl border border-primary/30 bg-primary/5 px-4 py-2 text-sm">
      <p className="flex min-w-0 flex-1 basis-56 items-center gap-2 text-foreground">
        <FlaskConical className="h-4 w-4 shrink-0 text-primary" aria-hidden />
        {t("ux.demo.banner")}
      </p>
      <Button variant="link" size="sm" className="h-auto px-0 py-1" onClick={() => void createAccount()}>
        {t("ux.demo.createAccount")}
      </Button>
    </div>
  );
};
