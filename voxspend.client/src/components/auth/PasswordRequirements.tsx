import { useTranslation } from "react-i18next";
import { Check, Circle } from "lucide-react";
import { PASSWORD_RULES, PasswordRule } from "@/lib/passwordRules";
import { cn } from "@/lib/utils";

interface PasswordRequirementsProps {
  /** The password being typed. */
  password: string;
  /** Id so the password input can point at this list with aria-describedby. */
  id?: string;
  className?: string;
}

/** Live checklist of the server's password rules; each item shows a tick and a word, not only colour. */
export const PasswordRequirements = ({ password, id, className }: PasswordRequirementsProps) => {
  const { t } = useTranslation();
  return (
    <div id={id} className={cn("text-sm", className)}>
      <p className="mb-1 text-muted-foreground">{t("ux.password.title")}</p>
      <ul className="grid gap-0.5 sm:grid-cols-2">
        {(Object.keys(PASSWORD_RULES) as PasswordRule[]).map((rule) => {
          const met = PASSWORD_RULES[rule](password);
          return (
            <li key={rule} className={cn("flex items-center gap-1.5", met ? "text-success" : "text-muted-foreground")}>
              {met ? <Check className="h-3.5 w-3.5 shrink-0" aria-hidden /> : <Circle className="h-3 w-3 shrink-0" aria-hidden />}
              <span>
                {t(`ux.password.${rule}`)}
                <span className="sr-only"> ({met ? t("ux.password.met") : t("ux.password.notMet")})</span>
              </span>
            </li>
          );
        })}
      </ul>
    </div>
  );
};
