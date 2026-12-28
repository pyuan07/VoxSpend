import { useEffect, useRef, useState, PointerEvent, ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { Pencil, Trash2 } from "lucide-react";
import { SWIPE_ACTIONS_WIDTH, dragOffset, isHorizontalSwipe, shouldOpen } from "@/lib/swipe";
import { Transaction } from "@/types";
import { amountSign, amountTextClass, isTransferType } from "@/lib/transactionTone";
import { renderIcon } from "@/lib/iconRenderer";
import { categoryDisplayName } from "@/lib/categoryName";
import { formatCrossCurrencyDisplay } from "@/lib/currencyDisplay";
import { formatDate } from "@/lib/dateLocale";
import { TagList } from "@/components/ui/tag-badge";
import { cn } from "@/lib/utils";

interface TransactionRowProps {
  transaction: Transaction;
  onClick: (transaction: Transaction) => void;
  /** Show the date in the second line (lists that aren't already grouped by day). */
  showDate?: boolean;
  /** Just saved: tinted for a moment so the user sees where it landed. */
  highlight?: boolean;
  /** With these, a touch swipe to the left reveals Edit / Delete buttons (phones and the app). */
  onEdit?: (transaction: Transaction) => void;
  onDelete?: (transaction: Transaction) => void;
}

/**
 * One transaction as a compact, tappable list row: category icon, description, category and
 * tags, and the signed amount. Put rows in a `<ul className="divide-y">` inside a card.
 */
export const TransactionRow = ({
  transaction,
  onClick,
  showDate = false,
  highlight = false,
  onEdit,
  onDelete,
}: TransactionRowProps) => {
  const { t } = useTranslation();
  const isTransfer = isTransferType(transaction.type);

  const display = formatCrossCurrencyDisplay(
    transaction.amount,
    transaction.currency,
    transaction.originalAmount,
    transaction.originalCurrency,
    transaction.exchangeRate,
    { compact: true, showAccountInfo: false }
  );

  const meta = [
    isTransfer ? t("transfer") : categoryDisplayName(t, transaction.categoryName),
    showDate ? formatDate(transaction.transactionDate, { month: "short", day: "numeric" }) : null,
  ]
    .filter(Boolean)
    .join(" · ");

  const hasActions = !isTransfer && !!(onEdit || onDelete);
  const row = (
      <button
        type="button"
        onClick={() => onClick(transaction)}
        className={cn(
          "flex w-full items-center gap-3 px-4 py-3 text-left transition-colors duration-700 hover:bg-muted/50",
          highlight && "bg-primary/10",
          " focus-visible:bg-muted/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring"
        )}
      >
        <span
          className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-white"
          style={{ backgroundColor: transaction.categoryColor || "#9ca3af" }}
          aria-hidden
        >
          {renderIcon(transaction.categoryIcon, transaction.type, "h-4 w-4 text-white")}
        </span>

        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium text-foreground">{transaction.description}</span>
          <span className="mt-0.5 flex min-w-0 items-center gap-2">
            <span className="truncate text-xs text-muted-foreground">{meta}</span>
            {transaction.tags && transaction.tags.length > 0 && (
              <TagList tags={transaction.tags} maxVisible={2} size="sm" showIcon={false} className="flex-nowrap" />
            )}
          </span>
          {transaction.notes && (
            <span className="mt-0.5 block truncate text-xs text-muted-foreground">{transaction.notes}</span>
          )}
        </span>

        {/* With quick actions, the amount makes room for them while the pointer is over the row */}
        <span
          className={cn(
            "shrink-0 text-right transition-opacity",
            hasActions && "[@media(hover:hover)]:group-focus-within/row:opacity-0 [@media(hover:hover)]:group-hover/row:opacity-0"
          )}
        >
          <span
            className={cn("block whitespace-nowrap text-sm font-semibold tabular-nums", amountTextClass(transaction.type))}
          >
            {amountSign(transaction.type)}
            {display.primary}
          </span>
          {display.secondary && (
            <span className="block whitespace-nowrap text-xs text-muted-foreground">{display.secondary}</span>
          )}
        </span>
      </button>
  );

  // Transfers are handled as a pair from their detail sheet, so they get no swipe actions.
  if (isTransfer || (!onEdit && !onDelete)) return <li>{row}</li>;

  return (
    <SwipeActions
      actions={[
        onEdit && { label: t("edit"), icon: <Pencil className="h-5 w-5" aria-hidden />, tone: "bg-primary", run: () => onEdit(transaction) },
        onDelete && { label: t("delete"), icon: <Trash2 className="h-5 w-5" aria-hidden />, tone: "bg-destructive", run: () => onDelete(transaction) },
      ]}
    >
      {row}
    </SwipeActions>
  );
};

interface SwipeAction {
  label: string;
  icon: ReactNode;
  tone: string;
  run: () => void;
}

/**
 * A list row that slides left under a finger to show its actions. Mouse and keyboard users don't get the
 * swipe (they use the detail sheet), so the buttons stay out of the tab order until the row is open.
 */
function SwipeActions({ actions, children }: Readonly<{ actions: (SwipeAction | undefined | false)[]; children: ReactNode }>) {
  const items = actions.filter(Boolean) as SwipeAction[];
  const width = (SWIPE_ACTIONS_WIDTH / 2) * items.length;
  const [offset, setOffset] = useState(0);
  const [dragging, setDragging] = useState(false);
  const ref = useRef<HTMLLIElement>(null);
  const gesture = useRef<{ x: number; y: number; t: number; start: number; horizontal: boolean | null } | null>(null);
  const swallowClick = useRef(false);
  const open = offset !== 0;

  // Close when the user touches anywhere else
  useEffect(() => {
    if (!open || dragging) return;
    const close = (e: Event) => {
      if (!ref.current?.contains(e.target as Node)) setOffset(0);
    };
    document.addEventListener("pointerdown", close);
    return () => document.removeEventListener("pointerdown", close);
  }, [open, dragging]);

  const onPointerDown = (e: PointerEvent) => {
    if (e.pointerType === "mouse") return;
    gesture.current = { x: e.clientX, y: e.clientY, t: e.timeStamp, start: offset, horizontal: null };
  };

  const onPointerMove = (e: PointerEvent) => {
    const g = gesture.current;
    if (!g) return;
    const dx = e.clientX - g.x;
    if (g.horizontal === null) {
      g.horizontal = isHorizontalSwipe(dx, e.clientY - g.y);
      if (g.horizontal) {
        setDragging(true);
        (e.currentTarget as HTMLElement).setPointerCapture?.(e.pointerId);
      }
    }
    if (g.horizontal) setOffset(dragOffset(g.start, dx, width));
  };

  const onPointerUp = (e: PointerEvent) => {
    const g = gesture.current;
    gesture.current = null;
    if (!g?.horizontal) return;
    const dx = e.clientX - g.x;
    const velocity = dx / Math.max(1, e.timeStamp - g.t);
    setDragging(false);
    setOffset(shouldOpen(dragOffset(g.start, dx, width), velocity, width) ? -width : 0);
    swallowClick.current = true;
  };

  return (
    <li ref={ref} className="group/row relative overflow-hidden">
      {/* Hidden while closed (after the slide back), or their red shows through at the card's rounded corners */}
      <div
        className={cn(
          "absolute inset-y-0 right-0 flex transition-[visibility]",
          open || dragging ? "visible" : "invisible delay-200"
        )}
        style={{ width }}
        aria-hidden={!open}
      >
        {items.map((action) => (
          <button
            key={action.label}
            type="button"
            tabIndex={open ? 0 : -1}
            onClick={() => {
              setOffset(0);
              action.run();
            }}
            className={cn("flex flex-1 flex-col items-center justify-center gap-1 text-xs font-medium text-white", action.tone)}
          >
            {action.icon}
            {action.label}
          </button>
        ))}
      </div>
      <div
        className={cn("relative touch-pan-y bg-card", !dragging && "transition-transform duration-200 ease-out")}
        style={{ transform: `translateX(${offset}px)` }}
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={onPointerUp}
        onClickCapture={(e) => {
          // A swipe ends with a click on the row: don't open the detail for it, and a tap on an open row closes it.
          if (swallowClick.current || open) {
            e.preventDefault();
            e.stopPropagation();
            swallowClick.current = false;
            if (open && !dragging) setOffset(0);
          }
        }}
      >
        {children}
      </div>
      {/* Mouse and keyboard: the same actions appear on hover or focus, over the amount */}
      <div className="pointer-events-none absolute inset-y-0 right-0 hidden items-center gap-1 pr-3 opacity-0 transition-opacity group-focus-within/row:pointer-events-auto group-focus-within/row:opacity-100 group-hover/row:pointer-events-auto group-hover/row:opacity-100 [@media(hover:hover)]:flex">
        {items.map((action) => (
          <button
            key={action.label}
            type="button"
            onClick={action.run}
            title={action.label}
            aria-label={action.label}
            className={cn(
              "flex h-8 w-8 items-center justify-center rounded-md text-muted-foreground transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
              action.tone === "bg-destructive" ? "hover:bg-destructive/10 hover:text-destructive" : "hover:bg-primary/10 hover:text-primary"
            )}
          >
            {action.icon}
          </button>
        ))}
      </div>
    </li>
  );
}
