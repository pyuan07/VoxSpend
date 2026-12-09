import { cn } from "@/lib/utils";
import { iconTileStyle } from "@/lib/categoryManagement";
import { renderIcon } from "@/lib/iconRenderer";

interface CategoryIconTileProps {
  icon: string;
  color?: string | null;
  type: number;
  className?: string;
}

/** A category's icon in its colour on a soft tint of it (rows, previews). */
export const CategoryIconTile = ({ icon, color, type, className }: Readonly<CategoryIconTileProps>) => (
  <span
    className={cn(
      "flex h-10 w-10 shrink-0 items-center justify-center rounded-lg bg-muted text-muted-foreground",
      className
    )}
    style={iconTileStyle(color)}
    aria-hidden
  >
    {renderIcon(icon, type, "h-5 w-5")}
  </span>
);
