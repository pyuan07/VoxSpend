import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Search, X } from "lucide-react";
import { Input } from "@/components/ui/input";
import { useFocusShortcut } from "@/hooks/useFocusShortcut";

interface TransactionSearchProps {
  value: string;
  onSearch: (term: string) => void;
}

/**
 * Always-visible search for the transaction list. Each change refetches, so it waits until typing
 * pauses instead of searching on every keystroke.
 */
export const TransactionSearch = ({ value, onSearch }: TransactionSearchProps) => {
  const { t } = useTranslation();
  const [text, setText] = useState(value);
  const inputRef = useRef<HTMLInputElement>(null);
  useFocusShortcut(inputRef);
  const latestOnSearch = useRef(onSearch);
  latestOnSearch.current = onSearch;

  // Follow outside changes (e.g. "Clear filters")
  useEffect(() => setText(value), [value]);

  useEffect(() => {
    if (text === value) return;
    const timer = setTimeout(() => latestOnSearch.current(text), 350);
    return () => clearTimeout(timer);
  }, [text, value]);

  return (
    <div className="relative">
      <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
      <Input
        ref={inputRef}
        type="search"
        value={text}
        onChange={(e) => setText(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === "Escape" && text) {
            e.preventDefault();
            setText("");
          }
        }}
        placeholder={t("searchTransactions")}
        aria-label={t("searchTransactions")}
        // Hide the browser's own clear button; ours is larger and the same everywhere
        className="h-10 pl-9 pr-10 [&::-webkit-search-cancel-button]:appearance-none"
      />
      {/* Keyboard hint for desktops; the clear button takes its place once there is text */}
      {!text && (
        <kbd
          className="pointer-events-none absolute right-3 top-1/2 hidden -translate-y-1/2 rounded border border-border bg-muted px-1.5 text-[11px] text-muted-foreground lg:block"
          title={t("ux.searchShortcut")}
        >
          /
        </kbd>
      )}
      {text && (
        <button
          type="button"
          onClick={() => setText("")}
          aria-label={t("ux.clearSearch")}
          className="absolute right-0 top-0 flex h-10 w-10 min-h-0 items-center justify-center rounded-md text-muted-foreground hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <X className="h-4 w-4" aria-hidden />
        </button>
      )}
    </div>
  );
};
