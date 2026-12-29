import { useState } from "react";
import { Check } from "lucide-react";
import { useTranslation } from "react-i18next";
import { cn, readableTextColor } from "@/lib/utils";
import { SWATCH_COLORS } from "@/lib/categoryManagement";

interface ColorSwatchesProps {
  value: string;
  onChange: (color: string) => void;
  /** Id of the visible label. */
  labelledBy: string;
}

/** The colour choices shared by accounts, categories and tags. */
export const ColorSwatches = ({ value, onChange, labelledBy }: Readonly<ColorSwatchesProps>) => {
  const { t } = useTranslation();
  const current = value.toUpperCase();
  // A colour picked before these choices existed stays selectable, also after another one is tapped
  const [custom, setCustom] = useState<string | null>(null);
  if (current !== custom && !SWATCH_COLORS.includes(current)) setCustom(current);
  const colors = custom ? [custom, ...SWATCH_COLORS] : SWATCH_COLORS;
  return (
    <div className="grid grid-cols-6 justify-items-center gap-2" role="group" aria-labelledby={labelledBy}>
      {colors.map((color) => {
        const selected = color === current;
        const name = t(`ux.colors.${color}`, color);
        return (
          <button
            key={color}
            type="button"
            onClick={() => onChange(color)}
            // min-h-0: the touch-device 44px button minimum would stretch the circle into an oval
            className={cn(
              "flex h-11 min-h-0 w-11 items-center justify-center rounded-full border-2 transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2",
              selected ? "scale-110 border-foreground" : "border-transparent hover:scale-105"
            )}
            style={{ backgroundColor: color, color: readableTextColor(color) }}
            title={name}
            aria-label={name}
            aria-pressed={selected}
          >
            {selected && <Check className="h-5 w-5" aria-hidden />}
          </button>
        );
      })}
    </div>
  );
};
