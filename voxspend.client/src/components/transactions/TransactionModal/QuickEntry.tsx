import { forwardRef, useEffect, useRef, useState, KeyboardEvent, PointerEvent, ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { ArrowUpIcon, Loader2Icon, MicIcon, SquareIcon, XIcon } from "lucide-react";
import { cn } from "@/lib/utils";
import { CreateTransactionRequest } from "@/types";
import { useVoiceStore } from "@/stores/voiceStore";
import voiceService from "@/services/api/voiceService";
import { getErrorMessage } from "@/lib/errors";
import { useUserStore } from "@/stores/userStore";
import { audioLevel, meterBars, transcriptForRetry } from "@/lib/voiceRecovery";

interface QuickEntryProps {
  onExtracted: (_transactions: CreateTransactionRequest[]) => void;
  onError: (_message: string) => void;
  /** The "Pay with" account: items that name no account (and no currency) use it. */
  accountId?: number;
}

/** Pressing the mic longer than this counts as hold-to-talk; a shorter press is a tap that toggles recording. */
const HOLD_MS = 350;

/** Matches VoiceController.MaxNoteLength on the server. */
const MAX_NOTE_LENGTH = 2000;

const formatTime = (seconds: number) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;

const roundButton = "flex h-12 w-12 shrink-0 items-center justify-center rounded-full";

/**
 * One box for both ways of adding: type a note and press Enter, or use the mic.
 * The mic works as hold-to-talk on phones and click-to-start / click-to-stop with a mouse or keyboard.
 */
const QuickEntry = forwardRef<HTMLTextAreaElement, QuickEntryProps>(({ onExtracted, onError, accountId }, textareaRef) => {
  const { t } = useTranslation();
  const {
    isRecording,
    isProcessing,
    processingStage,
    recordingTime,
    audioBlob,
    mediaRecorder,
    startRecording,
    stopRecording,
    cancelRecording,
    extractTransactions,
  } = useVoiceStore();
  const voiceLanguage = useUserStore((s) => s.profile?.voiceLanguage ?? undefined);
  const [text, setText] = useState("");
  const [isReadingText, setIsReadingText] = useState(false);
  const [isRecovering, setIsRecovering] = useState(false);
  /** Shown under the box after a recording came back as text to fix instead of transactions. */
  const [notice, setNotice] = useState<string | null>(null);
  const processWhenStopped = useRef(false);
  const innerRef = useRef<HTMLTextAreaElement | null>(null);

  const busy = isProcessing || isReadingText || isRecovering;

  let busyLabel = t("readingYourNote");
  if (isRecovering) busyLabel = t("ux.voiceRecovering");
  else if (processingStage === "uploading") busyLabel = t("ux.voiceUploading");
  else if (processingStage === "reading") busyLabel = t("ux.voiceReading");

  const setRefs = (el: HTMLTextAreaElement | null) => {
    innerRef.current = el;
    if (typeof textareaRef === "function") textareaRef(el);
    else if (textareaRef) textareaRef.current = el;
  };

  // The recorder hands over the audio asynchronously after stop(), so process it once it arrives.
  useEffect(() => {
    if (!processWhenStopped.current || isRecording || !audioBlob) return;
    processWhenStopped.current = false;
    let cancelled = false;
    const recording = audioBlob;
    void extractTransactions(accountId).then(async (transactions) => {
      if (cancelled) return;
      // A failed request has already set the store's error, which the modal shows.
      const { error, aiLimitReached } = useVoiceStore.getState();
      const failed = !!error;
      if (!failed && transactions.length > 0) {
        onExtracted(transactions);
        return;
      }
      // Out of free AI requests: transcribing for a retry would only fail again (and cost a paid call)
      if (aiLimitReached) return;
      // Nothing usable: put the words in the box so the user can fix them rather than say it all again.
      setIsRecovering(true);
      const transcript = await transcriptForRetry(recording, voiceLanguage, (a, p, l) => voiceService.transcribeAudio(a, p, l));
      if (cancelled) return;
      setIsRecovering(false);
      if (transcript) {
        setText(transcript);
        setNotice(t("ux.voiceEditTranscript"));
        requestAnimationFrame(() => {
          const el = innerRef.current;
          if (!el) return;
          growToFit(el);
          el.focus();
        });
      } else if (!failed) {
        onExtracted(transactions);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [isRecording, audioBlob, extractTransactions, onExtracted, voiceLanguage, t, accountId]);

  /** Resolves false if recording could not start (e.g. the microphone was refused; the store has the message). */
  const beginRecording = async () => {
    useVoiceStore.setState({ audioBlob: null });
    setNotice(null);
    try {
      await startRecording();
      return true;
    } catch {
      return false;
    }
  };

  const finishRecording = () => {
    processWhenStopped.current = true;
    stopRecording();
  };

  const submitText = async () => {
    const note = text.trim();
    if (!note || busy) return;
    setIsReadingText(true);
    setNotice(null);
    try {
      onExtracted(await voiceService.extractFromText(note, accountId));
      setText("");
    } catch (error) {
      onError(getErrorMessage(error, t("failedToProcess")));
    } finally {
      setIsReadingText(false);
    }
  };

  const onTextKeyDown = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey && !e.ctrlKey && !e.metaKey && !e.nativeEvent.isComposing) {
      e.preventDefault();
      void submitText();
    }
  };

  const growToFit = (el: HTMLTextAreaElement) => {
    el.style.height = "auto";
    el.style.height = `${Math.min(el.scrollHeight, 120)}px`;
  };

  let action: ReactNode;
  if (busy) {
    action = (
      <output className={roundButton} aria-label={busyLabel}>
        <Loader2Icon className="h-5 w-5 animate-spin text-primary" />
      </output>
    );
  } else if (text.trim() && !isRecording) {
    action = (
      <button
        type="button"
        onClick={() => void submitText()}
        aria-label={t("addFromText")}
        title={t("addFromText")}
        className={cn(roundButton, "bg-primary text-primary-foreground transition-transform hover:bg-primary/90 active:scale-95")}
      >
        <ArrowUpIcon className="h-5 w-5" />
      </button>
    );
  } else {
    action = <MicButton isRecording={isRecording} onStart={beginRecording} onStop={finishRecording} />;
  }

  let hint: ReactNode;
  if (busy && !isReadingText) {
    hint = (
      <p className="mt-1.5 px-1 text-xs font-medium text-primary" aria-live="polite">
        {busyLabel}
      </p>
    );
  } else if (notice) {
    hint = <output className="mt-1.5 block px-1 text-xs font-medium text-warning">{notice}</output>;
  } else {
    hint = (
      <p className="mt-1.5 px-1 text-xs text-muted-foreground">
        <span className="sm:hidden">{t("quickEntryHintTouch")}</span>
        <span className="hidden sm:inline">{t("quickEntryHintDesktop")}</span>
      </p>
    );
  }

  return (
    <div>
      <div
        className={cn(
          "flex items-end gap-2 rounded-2xl border bg-background p-1.5 pl-3 transition-shadow",
          isRecording ? "border-destructive/50 ring-2 ring-destructive/20" : "border-input focus-within:ring-2 focus-within:ring-ring"
        )}
      >
        {isRecording ? (
          <div className="flex min-h-12 min-w-0 flex-1 items-center gap-3" aria-live="polite">
            <span className="relative flex h-3 w-3 shrink-0">
              <span className="absolute inline-flex h-full w-full animate-ping rounded-full bg-destructive opacity-75" />
              <span className="relative inline-flex h-3 w-3 rounded-full bg-destructive" />
            </span>
            <span className="font-medium tabular-nums text-foreground">{formatTime(recordingTime)}</span>
            {mediaRecorder && <LevelMeter stream={mediaRecorder.stream} />}
            <span className="min-w-0 truncate text-sm text-muted-foreground">{t("listeningHint")}</span>
          </div>
        ) : (
          <textarea
            ref={setRefs}
            rows={1}
            maxLength={MAX_NOTE_LENGTH}
            value={text}
            disabled={busy}
            placeholder={busy ? busyLabel : t("quickEntryPlaceholder")}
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
            className={cn(roundButton, "text-muted-foreground hover:bg-muted")}
          >
            <XIcon className="h-5 w-5" />
          </button>
        )}

        {action}
      </div>
      {hint}
    </div>
  );
});

QuickEntry.displayName = "QuickEntry";

const BAR_KEYS = ["bar-1", "bar-2", "bar-3", "bar-4", "bar-5"] as const;

/** Five bars that move with the microphone's loudness, so the user can see it hears them. */
function LevelMeter({ stream }: Readonly<{ stream: MediaStream }>) {
  const [bars, setBars] = useState(() => meterBars(0, BAR_KEYS.length));

  useEffect(() => {
    const AudioCtx = window.AudioContext ?? (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
    if (!AudioCtx || stream.getAudioTracks().length === 0) return;
    const context = new AudioCtx();
    const analyser = context.createAnalyser();
    analyser.fftSize = 256;
    const source = context.createMediaStreamSource(stream);
    source.connect(analyser);
    const samples = new Uint8Array(analyser.fftSize);
    let frame = 0;
    let last = 0;
    const tick = (now: number) => {
      // ~20 updates a second is plenty and keeps phones cool
      if (now - last > 50) {
        last = now;
        analyser.getByteTimeDomainData(samples);
        setBars(meterBars(audioLevel(samples), BAR_KEYS.length));
      }
      frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => {
      cancelAnimationFrame(frame);
      source.disconnect();
      void context.close().catch(() => undefined);
    };
  }, [stream]);

  return (
    <span className="flex h-5 shrink-0 items-center gap-0.5" aria-hidden>
      {BAR_KEYS.map((key, i) => (
        <span
          key={key}
          className="w-1 rounded-full bg-destructive transition-[height] duration-75"
          style={{ height: `${Math.round(bars[i] * 100)}%` }}
        />
      ))}
    </span>
  );
}

interface MicButtonProps {
  isRecording: boolean;
  /** Resolves false if recording could not start. */
  onStart: () => Promise<boolean>;
  onStop: () => void;
}

/** Hold to talk (release stops), or tap / press Enter or Space to start and again to stop. */
function MicButton({ isRecording, onStart, onStop }: Readonly<MicButtonProps>) {
  const { t } = useTranslation();
  const pressStartedAt = useRef(0);
  const stopOnRelease = useRef(false);
  const isStarting = useRef(false);
  const stopAfterStart = useRef(false);

  const start = async () => {
    isStarting.current = true;
    const started = await onStart();
    isStarting.current = false;

    if (!started) {
      stopOnRelease.current = false;
      stopAfterStart.current = false;
      return;
    }

    if (stopAfterStart.current) {
      stopAfterStart.current = false;
      onStop();
    }
  };

  const onPointerDown = (e: PointerEvent<HTMLButtonElement>) => {
    e.preventDefault();
    if (isStarting.current) return;
    if (isRecording) {
      onStop();
      return;
    }
    e.currentTarget.setPointerCapture(e.pointerId);
    pressStartedAt.current = Date.now();
    stopOnRelease.current = true;
    stopAfterStart.current = false;
    void start();
  };

  const onPointerUp = () => {
    if (!stopOnRelease.current) return;
    stopOnRelease.current = false;
    if (Date.now() - pressStartedAt.current < HOLD_MS) return;
    if (isStarting.current) {
      stopAfterStart.current = true;
      return;
    }
    onStop();
  };

  const onKeyDown = (e: KeyboardEvent<HTMLButtonElement>) => {
    if (e.key !== "Enter" && e.key !== " ") return;
    e.preventDefault();
    if (e.repeat || isStarting.current) return;
    if (isRecording) onStop();
    else void start();
  };

  return (
    <button
      type="button"
      onPointerDown={onPointerDown}
      onPointerUp={onPointerUp}
      onPointerCancel={onPointerUp}
      onKeyDown={onKeyDown}
      onContextMenu={(e) => e.preventDefault()}
      aria-label={isRecording ? t("stopAndAdd") : t("startVoiceInput")}
      aria-pressed={isRecording}
      title={isRecording ? t("stopAndAdd") : t("micHint")}
      className={cn(
        roundButton,
        "touch-none select-none text-white transition-transform active:scale-95 [-webkit-touch-callout:none]",
        isRecording ? "bg-destructive hover:bg-destructive/90" : "bg-primary hover:bg-primary/90"
      )}
    >
      {isRecording ? <SquareIcon className="h-4 w-4 fill-current" /> : <MicIcon className="h-5 w-5" />}
    </button>
  );
}

export default QuickEntry;
