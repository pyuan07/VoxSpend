import React from "react";
import { useTranslation } from "react-i18next";
import { Mic, PiggyBank, PieChart, Sparkles } from "lucide-react";

const POINTS = [
  { icon: Mic, key: "ui.hero.point1" },
  { icon: Sparkles, key: "ui.hero.point2" },
  { icon: PieChart, key: "ui.hero.point3" },
  { icon: PiggyBank, key: "ui.hero.point4" },
] as const;

/**
 * Brand panel beside every sign-in page (wide screens only): what VoxSpend does, plus a small
 * illustration of a spoken note turning into transactions. Decoration stays behind the text.
 */
const AuthHero: React.FC = () => {
  const { t } = useTranslation();

  return (
    <aside className="relative hidden overflow-hidden bg-brand-gradient lg:sticky lg:top-0 lg:flex lg:h-dvh lg:flex-col lg:justify-center">
      {/* Soft light, kept away from the text column */}
      <div aria-hidden className="pointer-events-none absolute -right-32 -top-32 h-96 w-96 rounded-full bg-white/10 blur-3xl" />
      <div aria-hidden className="pointer-events-none absolute -bottom-40 -left-20 h-[28rem] w-[28rem] rounded-full bg-fuchsia-300/10 blur-3xl" />

      <div className="relative mx-auto w-full max-w-md px-10 py-16 text-white">
        <h2 className="text-3xl font-semibold leading-tight tracking-tight xl:text-4xl">{t("ui.hero.tagline")}</h2>
        <p className="mt-4 text-base leading-relaxed text-white/85">{t("ui.hero.intro")}</p>

        {/* Illustration: one sentence in, two transactions out */}
        <figure aria-hidden className="mt-10 rounded-2xl bg-white/10 p-4 shadow-xl ring-1 ring-white/15 backdrop-blur-sm">
          <div className="flex items-center gap-3">
            <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-white text-indigo-700">
              <Mic className="h-4 w-4" />
            </span>
            <p className="rounded-2xl rounded-tl-sm bg-white/15 px-3 py-2 text-sm">“{t("ui.hero.example")}”</p>
          </div>
          <div className="mt-3 space-y-1.5 rounded-xl bg-white p-2 text-sm text-slate-900">
            {[
              { label: t("ui.hero.exampleLunch"), amount: "−12.50", tint: "bg-rose-100 text-rose-700" },
              { label: t("ui.hero.exampleCoffee"), amount: "−4.00", tint: "bg-amber-100 text-amber-800" },
            ].map((row) => (
              <div key={row.label} className="flex items-center gap-3 rounded-lg px-2 py-1.5">
                <span className={`flex h-7 w-7 items-center justify-center rounded-full text-xs font-semibold ${row.tint}`}>
                  {row.label.slice(0, 1)}
                </span>
                <span className="flex-1 font-medium">{row.label}</span>
                <span className="tabular-nums text-rose-700">{row.amount}</span>
              </div>
            ))}
          </div>
        </figure>

        <ul className="mt-10 space-y-4">
          {POINTS.map(({ icon: Icon, key }) => (
            <li key={key} className="flex items-center gap-3">
              <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-white/15">
                <Icon className="h-4 w-4" aria-hidden />
              </span>
              <span className="text-white/95">{t(key)}</span>
            </li>
          ))}
        </ul>
      </div>
    </aside>
  );
};

export default AuthHero;
