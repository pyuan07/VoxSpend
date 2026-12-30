import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { Logo } from "@/components/brand/Logo";
import { LanguageSwitcher } from "@/components/ui/language-switcher";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { LEGAL_UPDATED, legalSections, type LegalDocument } from "@/lib/locales/legalStrings";
import type { LocaleRow } from "@/lib/locales/types";

const CONTACT_URL = "https://github.com/pyuan07/VoxSpend/issues";

/** Terms of Service or Privacy Policy; public, so it can be read before signing up. */
const LegalPage = ({ document }: { document: LegalDocument }) => {
  const { t, i18n } = useTranslation();
  const text = ([en, zhCN, zhTW]: LocaleRow) => ({ "zh-CN": zhCN, "zh-TW": zhTW })[i18n.language] ?? en;
  const other = document === "terms" ? "privacy" : "terms";
  const titles = { terms: t("termsOfService"), privacy: t("privacyPolicy") };

  return (
    <div className="min-h-dvh bg-card">
      <header className="safe-area-top mx-auto flex max-w-3xl items-center justify-between gap-4 px-4 py-3 sm:px-8 sm:py-5">
        <Link
          to="/"
          aria-label={t("ui.legal.back")}
          className="flex rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <Logo markClassName="h-8 w-8" />
        </Link>
        <div className="flex items-center gap-1">
          <LanguageSwitcher />
          <ThemeToggle />
        </div>
      </header>

      <main className="mx-auto max-w-3xl px-4 pb-16 pt-4 sm:px-8">
        <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">{titles[document]}</h1>
        <p className="mt-2 text-sm text-muted-foreground">{t("ui.legal.updated", { date: LEGAL_UPDATED })}</p>

        {legalSections[document].map(({ heading, body }) => (
          <section key={heading[0]} className="mt-8">
            <h2 className="text-lg font-semibold text-foreground">{text(heading)}</h2>
            {body.map((paragraph) => (
              <p key={paragraph[0]} className="mt-3 leading-relaxed text-muted-foreground">
                {text(paragraph)}
              </p>
            ))}
          </section>
        ))}

        <nav className="mt-8 flex flex-wrap gap-x-6 gap-y-2 border-t border-border pt-6 text-sm">
          <a href={CONTACT_URL} target="_blank" rel="noopener noreferrer" className="py-1 font-medium text-primary hover:underline">
            {t("ui.legal.contact")}
          </a>
          <Link to={`/${other}`} className="py-1 font-medium text-primary hover:underline">
            {titles[other]}
          </Link>
        </nav>
      </main>
    </div>
  );
};

export default LegalPage;
