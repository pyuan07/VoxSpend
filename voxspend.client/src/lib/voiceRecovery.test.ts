import { describe, expect, it, vi } from "vitest";
import { audioLevel, meterBars, transcriptForRetry } from "./voiceRecovery";

describe("audioLevel", () => {
  it("is 0 for silence and for no samples", () => {
    expect(audioLevel(new Uint8Array(32).fill(128))).toBe(0);
    expect(audioLevel([])).toBe(0);
  });

  it("grows with loudness and stays within 1", () => {
    const quiet = audioLevel([128, 132, 124, 130]);
    const loud = audioLevel([128, 200, 60, 220]);
    expect(quiet).toBeGreaterThan(0);
    expect(loud).toBeGreaterThan(quiet);
    expect(audioLevel([0, 255, 0, 255])).toBe(1);
  });
});

describe("meterBars", () => {
  it("never goes flat and peaks in the middle", () => {
    const silent = meterBars(0);
    expect(silent).toHaveLength(5);
    expect(silent.every((h) => h === 0.15)).toBe(true);
    const bars = meterBars(0.6);
    expect(bars[2]).toBeGreaterThan(bars[0]);
    expect(Math.max(...meterBars(1, 7))).toBeLessThanOrEqual(1);
  });
});

describe("transcriptForRetry", () => {
  const audio = new Blob([new Uint8Array(200)]);

  it("returns the trimmed text and passes the language", async () => {
    const transcribe = vi.fn().mockResolvedValue("  lunch 12  ");
    await expect(transcriptForRetry(audio, "cn", transcribe)).resolves.toBe("lunch 12");
    expect(transcribe).toHaveBeenCalledWith(audio, undefined, "cn");
  });

  it("returns null without usable audio, for empty text, and when the request fails", async () => {
    const transcribe = vi.fn().mockResolvedValue("");
    await expect(transcriptForRetry(null, undefined, transcribe)).resolves.toBeNull();
    await expect(transcriptForRetry(new Blob(["x"]), undefined, transcribe)).resolves.toBeNull();
    expect(transcribe).not.toHaveBeenCalled();
    await expect(transcriptForRetry(audio, undefined, transcribe)).resolves.toBeNull();
    await expect(transcriptForRetry(audio, undefined, vi.fn().mockRejectedValue(new Error("x")))).resolves.toBeNull();
  });
});
