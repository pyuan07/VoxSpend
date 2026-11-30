import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Loader2 } from "lucide-react";
import { useAuthStore } from "@/stores/useAuthStore";
import { useToast } from "@/hooks/use-toast";
import { createOAuthState } from "@/lib/oauthState";
import { Button } from "@/components/ui/button";

type Provider = "google" | "microsoft";

const PROVIDER_HOSTS: Record<Provider, string> = {
  google: "accounts.google.com",
  microsoft: "login.microsoftonline.com",
};

/**
 * "Continue with Google / Microsoft" for both the login and register pages. The provider always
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

  // Both neutral (outline) so the form's own button stays the one primary action on the page.
  const providers: { id: Provider; label: string; icon: string }[] = [
    { id: "google", label: t("ux.continueWithGoogle"), icon: "/images/google-icon.svg" },
    { id: "microsoft", label: t("ux.continueWithMicrosoft"), icon: "/images/microsoft-icon.svg" },
  ];

  return (
    <div>
      <div className="grid gap-3">
        {providers.map((provider) => (
          <Button
            key={provider.id}
            type="button"
            variant="outline"
            onClick={() => void start(provider.id)}
            disabled={busy}
            className="h-11 w-full gap-3 text-sm font-medium"
          >
            {pending === provider.id ? (
              <Loader2 className="h-5 w-5 animate-spin" aria-hidden />
            ) : (
              <img src={provider.icon} alt="" className="h-5 w-5" />
            )}
            {provider.label}
          </Button>
        ))}
      </div>

      <div className="my-6 flex items-center gap-3 text-xs uppercase tracking-wide text-muted-foreground">
        <span className="h-px flex-1 bg-border" aria-hidden />
        {t("ux.orWithEmail")}
        <span className="h-px flex-1 bg-border" aria-hidden />
      </div>
    </div>
  );
};
