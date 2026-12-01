/**
 * Helpers for the voice entry box: a loudness level for the "it's listening" meter, and getting the
 * words back when a recording couldn't be turned into transactions, so the user can fix the text
 * instead of saying it all again.
 */

/** Loudness 0..1 from an AnalyserNode's time-domain bytes (128 = silence). */
export function audioLevel(samples: ArrayLike<number>): number {
  if (samples.length === 0) return 0;
  let sum = 0;
  for (let i = 0; i < samples.length; i++) {
    const v = (samples[i] - 128) / 128;
    sum += v * v;
  }
  const rms = Math.sqrt(sum / samples.length);
  // Speech sits around 0.02–0.3 RMS; stretch it so normal talking fills most of the meter.
  return Math.min(1, rms * 4);
}

/** Heights (0..1) for a small bar meter: louder in the middle, never fully flat so it looks alive. */
export function meterBars(level: number, count = 5): number[] {
  const mid = (count - 1) / 2;
  return Array.from({ length: count }, (_, i) => {
    const shape = 1 - Math.abs(i - mid) / (mid + 1);
    return Math.max(0.15, Math.min(1, level * (0.6 + shape)));
  });
}

/**
 * The recording's text, or null when there is none (no audio, nothing heard, or the request failed).
 * Never throws: this is a best-effort fallback after extraction already failed.
 */
export async function transcriptForRetry(
  audio: Blob | null,
  language: string | undefined,
  transcribe: (_audio: Blob, _provider?: string, _language?: string) => Promise<string>
): Promise<string | null> {
  if (!audio || audio.size < 100) return null;
  try {
    const text = (await transcribe(audio, undefined, language))?.trim();
    return text ? text : null;
  } catch {
    return null;
  }
}
