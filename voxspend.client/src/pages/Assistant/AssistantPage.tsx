import { FormEvent, KeyboardEvent, useState } from "react";
import { useTranslation } from "react-i18next";
import { Send, Sparkles } from "lucide-react";
import MainLayout from "@/components/layout/MainLayout";
import { PageHeader } from "@/components/ui/page-header";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { AssistantResult } from "@/components/assistant/AssistantResult";
import { AssistantAnswer, askAssistant } from "@/services/api/assistantService";

/** Same limit as the server (Assistant MaxQuestionLength). */
const MAX_QUESTION_LENGTH = 500;
/** Show the character count from 80% of the limit. */
const COUNTER_FROM = MAX_QUESTION_LENGTH * 0.8;
const EXAMPLES = ["example1", "example2", "example3", "example4"] as const;

const AssistantPage = () => {
  const { t } = useTranslation();
  const [question, setQuestion] = useState("");
  const [asked, setAsked] = useState("");
  const [result, setResult] = useState<AssistantAnswer | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const tooLong = question.length > MAX_QUESTION_LENGTH;

  const ask = async (text: string) => {
    const trimmed = text.trim();
    if (!trimmed || loading || trimmed.length > MAX_QUESTION_LENGTH) return;

    setAsked(trimmed);
    setLoading(true);
    setError(null);
    setResult(null);
    try {
      setResult(await askAssistant(trimmed));
    } catch (err) {
      setError(err instanceof Error && err.message ? err.message : t("assistant.errorFallback"));
    } finally {
      setLoading(false);
    }
  };

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    void ask(question);
  };

  // Enter asks, Shift+Enter adds a line; ignore Enter while an IME (e.g. Chinese input) is composing
  const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      void ask(question);
    }
  };

  const askExample = (example: string) => {
    setQuestion(example);
    void ask(example);
  };

  const showEmptyState = !loading && !error && !result;

  return (
    <MainLayout>
      <div className="max-w-3xl">
        <PageHeader title={t("assistant.title")} description={t("assistant.description")} />

        <form onSubmit={handleSubmit} className="space-y-2">
          <Textarea
            value={question}
            onChange={(event) => setQuestion(event.target.value)}
            onKeyDown={handleKeyDown}
            placeholder={t("assistant.placeholder")}
            aria-label={t("assistant.title")}
            aria-invalid={tooLong}
            rows={2}
            className="resize-none text-base"
            disabled={loading}
          />
          <div className="flex items-center justify-between gap-3">
            {/* The count only appears near the limit; before that it is just noise */}
            <p className={`text-xs ${tooLong ? "text-destructive" : "text-muted-foreground"}`} aria-live="polite">
              {tooLong
                ? t("assistant.tooLong", { max: MAX_QUESTION_LENGTH })
                : question.length >= COUNTER_FROM && `${question.length}/${MAX_QUESTION_LENGTH}`}
            </p>
            <Button type="submit" disabled={loading || !question.trim() || tooLong} className="gap-2">
              <Send className="h-4 w-4" />
              {t("assistant.ask")}
            </Button>
          </div>
        </form>

        <section className="mt-6" aria-live="polite" aria-busy={loading}>
          {loading && <LoadingState message={t("assistant.thinking")} />}

          {error && (
            <ErrorState title={t("assistant.errorTitle")} message={error} onRetry={() => void ask(asked)} />
          )}

          {result && <AssistantResult question={asked} result={result} />}

          {showEmptyState && (
            <div className="rounded-lg border border-dashed border-border p-4 sm:p-6">
              <div className="mb-3 flex items-center gap-2 text-sm font-medium text-foreground">
                <Sparkles className="h-4 w-4 text-primary" />
                {t("assistant.examplesTitle")}
              </div>
              <div className="flex flex-wrap gap-2">
                {EXAMPLES.map((key) => (
                  <Button
                    key={key}
                    type="button"
                    variant="outline"
                    size="sm"
                    className="h-auto whitespace-normal py-2 text-left"
                    onClick={() => askExample(t(`assistant.${key}`))}
                  >
                    {t(`assistant.${key}`)}
                  </Button>
                ))}
              </div>
            </div>
          )}
        </section>
      </div>
    </MainLayout>
  );
};

export default AssistantPage;
