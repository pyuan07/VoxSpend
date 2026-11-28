import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { useAuthStore } from "@/stores/useAuthStore";
import { useToast } from "@/hooks/use-toast";
import { createOAuthState } from "@/lib/oauthState";

type Provider = "google" | "microsoft";

const PROVIDER_HOSTS: Record<Provider, string> = {
  google: "accounts.google.com",
  microsoft: "login.microsoftonline.com",
};

/**
 * "Sign in with Google / Microsoft" for both the login and register pages. The provider always
 * redirects back to /login, which finishes the sign-in; a first sign-in creates the account.
 */
export const SocialSignInButtons = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const getGoogleAuthUrl = useAuthStore((state) => state.getGoogleAuthUrl);
  const getMicrosoftAuthUrl = useAuthStore((state) => state.getMicrosoftAuthUrl);
  const [pending, setPending] = useState<Provider | null>(null);

  const start = async (provider: Provider) => {
    setPending(provider);
    try {
      const redirectUri = `${window.location.origin}/login`;
      const getUrl = provider === "google" ? getGoogleAuthUrl : getMicrosoftAuthUrl;
      const url = await getUrl(redirectUri, createOAuthState(provider));
      // Only ever leave the app for the provider's own sign-in page.
      if (!url || new URL(url).hostname !== PROVIDER_HOSTS[provider]) {
        throw new Error("Unexpected sign-in URL");
      }
      window.location.href = url;
    } catch (error) {
      console.error(`Failed to start ${provider} sign-in:`, error);
      toast({ title: t("error"), description: t("social.startFailed"), variant: "destructive" });
      setPending(null);
    }
  };

  const busy = pending !== null;

  return (
    <div className="mb-6 flex flex-col gap-3">
      <button
        type="button"
        onClick={() => void start("google")}
        disabled={busy}
        className="flex min-h-11 items-center justify-center rounded-md border border-border bg-background px-4 py-2 text-foreground transition-colors hover:bg-muted disabled:opacity-60"
      >
        {pending === "google" ? (
          <Loader2 className="mr-2 h-5 w-5 animate-spin" aria-hidden />
        ) : (
          <img src="/images/google-icon.svg" alt="" className="mr-2 h-5 w-5" />
        )}
        {t("signInWithGoogle")}
      </button>
      <button
        type="button"
        onClick={() => void start("microsoft")}
        disabled={busy}
        className="flex min-h-11 items-center justify-center rounded-md bg-[#0078d4] px-4 py-2 text-white transition-colors hover:bg-[#106ebe] disabled:opacity-60"
      >
        {pending === "microsoft" ? (
          <Loader2 className="mr-2 h-5 w-5 animate-spin" aria-hidden />
        ) : (
          <img src="/images/microsoft-icon.svg" alt="" className="mr-2 h-5 w-5" />
        )}
        {t("signInWithMicrosoft")}
      </button>
    </div>
  );
};
