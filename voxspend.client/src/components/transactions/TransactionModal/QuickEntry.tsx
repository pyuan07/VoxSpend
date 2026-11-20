import { forwardRef, useEffect, useRef, useState, KeyboardEvent, PointerEvent } from "react";
import { useTranslation } from "react-i18next";
import { ArrowUpIcon, Loader2Icon, MicIcon, SquareIcon, XIcon } from "lucide-react";
import { cn } from "@/lib/utils";
import { CreateTransactionRequest } from "@/types";
import { useVoiceStore } from "@/stores/voiceStore";
import { handleApiError, voiceService } from "@/services/api";

interface QuickEntryProps {
  onExtracted: (_transactions: CreateTransactionRequest[]) => void;
  onError: (_message: string) => void;
}

/** Pressing the mic longer than this counts as hold-to-talk; a shorter press is a tap that toggles recording. */
const HOLD_MS = 350;

const formatTime = (seconds: number) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;

/**
 * One box for both ways of adding: type a note and press Enter, or use the mic.
 * The mic works as hold-to-talk on phones and click-to-start / click-to-stop with a mouse or keyboard.
 */
const QuickEntry = forwardRef<HTMLTextAreaElement, QuickEntryProps>(({ onExtracted, onError }, textareaRef) => {
  const { t } = useTranslation();
  const { isRecording, isProcessing, recordingTime, audioBlob, startRecording, stopRecording, cancelRecording, extractTransactions } =
    useVoiceStore();
  const [text, setText] = useState("");
  const [isReadingText, setIsReadingText] = useState(false);

  const pressStartedAt = useRef(0);
  const stopOnRelease = useRef(false);
  const processWhenStopped = useRef(false);

  const busy = isProcessing || isReadingText;

  // The recorder hands over the audio asynchronously after stop(), so process it once it arrives.
  useEffect(() => {
    if (!processWhenStopped.current || isRecording || !audioBlob) return;
    processWhenStopped.current = false;
    extractTransactions().then((transactions) => {
      // A failed request has already set the store's error, which the modal shows.
      if (!useVoiceStore.getState().error) onExtracted(transactions);
    });
  }, [isRecording, audioBlob, extractTransactions, onExtracted]);

  const beginRecording = async () => {
    useVoiceStore.setState({ audioBlob: null });
    try {
      await startRecording();
    } catch {
      stopOnRelease.current = false; // microphone refused; the store has the error message
    }
  };

  const finishRecording = () => {
    processWhenStopped.current = true;
    stopRecording();
  };

  const onMicPointerDown = (e: PointerEvent<HTMLButtonElement>) => {
    e.preventDefault();
    if (busy) return;
    if (isRecording) {
      finishRecording();
      return;
    }
    e.currentTarget.setPointerCapture(e.pointerId);
    pressStartedAt.current = Date.now();
    stopOnRelease.current = true;
    beginRecording();
  };

  const onMicPointerUp = () => {
    if (!stopOnRelease.current) return;
    stopOnRelease.current = false;
    if (Date.now() - pressStartedAt.current >= HOLD_MS) finishRecording();
  };

  const onMicKeyDown = (e: KeyboardEvent<HTMLButtonElement>) => {
    if (e.key !== "Enter" && e.key !== " ") return;
    e.preventDefault();
    if (busy) return;
    if (isRecording) finishRecording();
    else beginRecording();
  };

  const submitText = async () => {
    const note = text.trim();
    if (!note || busy) return;
    setIsReadingText(true);
    try {
      onExtracted(await voiceService.extractFromText(note));
      setText("");
    } catch (error) {
      onError(handleApiError(error));
    } finally {
      setIsReadingText(false);
    }
  };

  const onTextKeyDown = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey && !e.ctrlKey && !e.metaKey && !e.nativeEvent.isComposing) {
      e.preventDefault();
      submitText();
    }
  };

  const growToFit = (el: HTMLTextAreaElement) => {
    el.style.height = "auto";
    el.style.height = `${Math.min(el.scrollHeight, 120)}px`;
  };

  return (
    <div>
      <div
        className={cn(
          "flex items-end gap-2 rounded-2xl border bg-background p-1.5 pl-3 transition-shadow",
          isRecording ? "border-destructive/50 ring-2 ring-destructive/20" : "border-input focus-within:ring-2 focus-within:ring-ring"
        )}
      >
        {isRecording ? (
          <div className="flex min-h-12 flex-1 items-center gap-3" aria-live="polite">
            <span className="relative flex h-3 w-3 shrink-0">
              <span className="absolute inline-flex h-full w-full animate-ping rounded-full bg-destructive opacity-75" />
              <span className="relative inline-flex h-3 w-3 rounded-full bg-destructive" />
            </span>
            <span className="font-medium tabular-nums text-foreground">{formatTime(recordingTime)}</span>
            <span className="truncate text-sm text-muted-foreground">{t("listeningHint")}</span>
          </div>
        ) : (
          <textarea
            ref={textareaRef}
            rows={1}
            value={text}
            disabled={busy}
            placeholder={busy ? t("readingYourNote") : t("quickEntryPlaceholder")}
            aria-label={t("quickEntryPlaceholder")}
            onChange={(e) => {
              setText(e.target.value);
              growToFit(e.target);
            }}
            onKeyDown={onTextKeyDown}
            className="min-h-12 flex-1 resize-none self-center border-0 bg-transparent px-0 py-3 text-base text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-0 disabled:opacity-70 sm:text-sm"
          />
        )}

        {isRecording && (
          <button
            type="button"
            onClick={cancelRecording}
            aria-label={t("cancelRecording")}
            title={t("cancelRecording")}
            className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full text-muted-foreground hover:bg-muted"
          >
            <XIcon className="h-5 w-5" />
          </button>
        )}

        {busy ? (
          <div className="flex h-12 w-12 shrink-0 items-center justify-center" aria-label={t("readingYourNote")}>
            <Loader2Icon className="h-5 w-5 animate-spin text-primary" />
          </div>
        ) : text.trim() && !isRecording ? (
          <button
            type="button"
            onClick={submitText}
            aria-label={t("addFromText")}
            title={t("addFromText")}
            className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-primary text-primary-foreground transition-transform hover:bg-primary/90 active:scale-95"
          >
            <ArrowUpIcon className="h-5 w-5" />
          </button>
        ) : (
          <button
            type="button"
            onPointerDown={onMicPointerDown}
            onPointerUp={onMicPointerUp}
            onPointerCancel={onMicPointerUp}
            onKeyDown={onMicKeyDown}
            onContextMenu={(e) => e.preventDefault()}
            aria-label={isRecording ? t("stopAndAdd") : t("startVoiceInput")}
            aria-pressed={isRecording}
            title={isRecording ? t("stopAndAdd") : t("micHint")}
            className={cn(
              "flex h-12 w-12 shrink-0 touch-none select-none items-center justify-center rounded-full text-white transition-transform active:scale-95 [-webkit-touch-callout:none]",
              isRecording ? "bg-destructive hover:bg-destructive/90" : "bg-primary hover:bg-primary/90"
            )}
          >
            {isRecording ? <SquareIcon className="h-4 w-4 fill-current" /> : <MicIcon className="h-5 w-5" />}
          </button>
        )}
      </div>
      <p className="mt-1.5 px-1 text-xs text-muted-foreground">
        <span className="sm:hidden">{t("quickEntryHintTouch")}</span>
        <span className="hidden sm:inline">{t("quickEntryHintDesktop")}</span>
      </p>
    </div>
  );
});

QuickEntry.displayName = "QuickEntry";

export default QuickEntry;
