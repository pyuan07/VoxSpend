import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError, AxiosHeaders } from "axios";
import i18n from "../lib/i18n";

const extractTransactions = vi.fn();
vi.mock("../services/api/voiceService", () => ({
  default: { extractTransactions: (...args: unknown[]) => extractTransactions(...args) },
}));

const { useVoiceStore } = await import("./voiceStore");

/** A microphone stream whose tracks record whether they were stopped. */
const fakeStream = () => {
  const tracks = [{ stop: vi.fn() }];
  return { tracks, stream: { getTracks: () => tracks } as unknown as MediaStream };
};

/** Just enough of MediaRecorder for the store: start/stop, state, and the data/stop callbacks. */
class FakeRecorder {
  static instances: FakeRecorder[] = [];
  static failOnStart = false;
  static isTypeSupported = (type: string) => type === "audio/webm";
  state: "inactive" | "recording" = "inactive";
  ondataavailable: ((event: { data: Blob }) => void) | null = null;
  onstop: (() => void) | null = null;
  onerror: ((event: unknown) => void) | null = null;
  constructor(
    public stream: MediaStream,
    public options: { mimeType?: string }
  ) {
    FakeRecorder.instances.push(this);
  }
  get mimeType() {
    return this.options.mimeType ?? "";
  }
  start() {
    if (FakeRecorder.failOnStart) throw new Error("NotSupportedError");
    this.state = "recording";
  }
  stop() {
    this.state = "inactive";
    this.onstop?.();
  }
}

const state = () => useVoiceStore.getState();
let mic: ReturnType<typeof fakeStream>;

describe("voice store", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    FakeRecorder.instances = [];
    FakeRecorder.failOnStart = false;
    mic = fakeStream();
    vi.stubGlobal("MediaRecorder", FakeRecorder);
    vi.stubGlobal("navigator", { mediaDevices: { getUserMedia: vi.fn().mockResolvedValue(mic.stream) } });
    extractTransactions.mockReset();
    vi.spyOn(console, "error").mockImplementation(() => {});
    vi.spyOn(console, "warn").mockImplementation(() => {});
    useVoiceStore.getState().resetState();
    useVoiceStore.setState({ selectedLanguage: "auto" });
  });

  afterEach(() => {
    useVoiceStore.getState().resetState();
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it("records with a supported format and counts the seconds", async () => {
    await state().startRecording("mic-2");

    const recorder = FakeRecorder.instances[0];
    expect(recorder.options).toEqual({ mimeType: "audio/webm" });
    expect(navigator.mediaDevices.getUserMedia).toHaveBeenCalledWith(
      expect.objectContaining({ audio: expect.objectContaining({ deviceId: { exact: "mic-2" } }) })
    );
    expect(state().isRecording).toBe(true);

    vi.advanceTimersByTime(3000);
    expect(state().recordingTime).toBe(3);
  });

  it("turns stopped audio into a blob and releases the microphone", async () => {
    await state().startRecording();
    const recorder = FakeRecorder.instances[0];
    recorder.ondataavailable?.({ data: new Blob(["a".repeat(200)]) });
    recorder.ondataavailable?.({ data: new Blob([]) }); // empty chunks are skipped

    state().stopRecording();

    expect(state().isRecording).toBe(false);
    expect(state().audioBlob?.size).toBe(200);
    expect(state().audioBlob?.type).toBe("audio/webm");
    expect(mic.tracks[0].stop).toHaveBeenCalled();
  });

  it("explains a refused microphone", async () => {
    vi.mocked(navigator.mediaDevices.getUserMedia).mockRejectedValue(
      Object.assign(new Error("denied"), { name: "NotAllowedError" })
    );

    await expect(state().startRecording()).rejects.toThrow();
    expect(state().isRecording).toBe(false);
    expect(state().error).toBeTruthy();
  });

  it("releases the microphone when the recorder fails to start", async () => {
    FakeRecorder.failOnStart = true;

    await expect(state().startRecording()).rejects.toThrow("NotSupportedError");
    expect(mic.tracks[0].stop).toHaveBeenCalled();
    expect(state().isRecording).toBe(false);
  });

  it("discards the audio when cancelled while recording", async () => {
    await state().startRecording();
    FakeRecorder.instances[0].ondataavailable?.({ data: new Blob(["x".repeat(200)]) });

    state().cancelRecording();

    expect(state()).toMatchObject({ isRecording: false, recordingTime: 0, audioBlob: null, audioChunks: [] });
    expect(mic.tracks[0].stop).toHaveBeenCalled();
  });

  it("keeps a finished recording when cancel comes after stop", async () => {
    await state().startRecording();
    FakeRecorder.instances[0].ondataavailable?.({ data: new Blob(["x".repeat(200)]) });
    state().stopRecording();

    state().cancelRecording();

    expect(state().audioBlob?.size).toBe(200);
  });

  describe("extractTransactions", () => {
    const audio = new Blob(["x".repeat(500)], { type: "audio/webm" });

    it("sends the audio with the language and Pay with account, and reports its progress", async () => {
      useVoiceStore.setState({ audioBlob: audio, selectedLanguage: "tw" });
      const stages: (string | null)[] = [];
      const unsubscribe = useVoiceStore.subscribe((s) => stages.push(s.processingStage));
      extractTransactions.mockImplementation(async (_blob, _lang, onUploaded: () => void) => {
        onUploaded();
        return [{ description: "Lunch", amount: 12 }];
      });

      const result = await state().extractTransactions(7);
      unsubscribe();

      expect(result).toEqual([{ description: "Lunch", amount: 12 }]);
      expect(extractTransactions).toHaveBeenCalledWith(expect.any(Blob), "tw", expect.any(Function), 7);
      expect(stages).toEqual(expect.arrayContaining(["uploading", "reading", null]));
      expect(state()).toMatchObject({ isProcessing: false, processingStage: null });
    });

    it("refuses missing or near-empty audio without calling the server", async () => {
      await expect(state().extractTransactions()).resolves.toEqual([]);
      expect(state().error).toBeTruthy();

      useVoiceStore.setState({ audioBlob: new Blob(["tiny"]), error: null });
      await expect(state().extractTransactions()).resolves.toEqual([]);
      expect(state().error).toBeTruthy();
      expect(extractTransactions).not.toHaveBeenCalled();
    });

    it("shows an error and stops processing when the server fails", async () => {
      useVoiceStore.setState({ audioBlob: audio });
      extractTransactions.mockRejectedValue(new Error("AI provider unavailable"));

      await expect(state().extractTransactions()).resolves.toEqual([]);
      expect(state()).toMatchObject({ isProcessing: false, processingStage: null });
      expect(state().error).toBeTruthy();
      expect(state().aiLimitReached).toBe(false);
    });

    it("says today's free AI requests are used up when the server refuses with AI_DAILY_LIMIT", async () => {
      useVoiceStore.setState({ audioBlob: audio });
      const response = {
        status: 429, statusText: "", headers: {}, config: { headers: new AxiosHeaders() },
        data: { success: false, message: "limit", errorCode: "AI_DAILY_LIMIT" },
      };
      extractTransactions.mockRejectedValue(new AxiosError("limit", "ERR_BAD_REQUEST", undefined, undefined, response));

      await expect(state().extractTransactions()).resolves.toEqual([]);
      expect(state()).toMatchObject({ aiLimitReached: true, error: i18n.t("aiDailyLimitReached") });
    });
  });

  it("resets everything and stops an active recording", async () => {
    await state().startRecording();
    useVoiceStore.setState({ error: "x", extractedTransactions: [{} as never] });

    state().resetState();

    expect(state()).toMatchObject({
      isRecording: false,
      mediaRecorder: null,
      audioBlob: null,
      error: null,
      extractedTransactions: [],
    });
    expect(mic.tracks[0].stop).toHaveBeenCalled();
  });

  it("stops the recording timer cleanly when resetState is called", async () => {
    await state().startRecording();
    vi.advanceTimersByTime(2000);
    expect(state().recordingTime).toBe(2);

    state().resetState();
    vi.advanceTimersByTime(5000);
    expect(state().recordingTime).toBe(0);
  });

  it("ignores concurrent startRecording calls while starting", async () => {
    let resolveMic!: (stream: MediaStream) => void;
    vi.mocked(navigator.mediaDevices.getUserMedia).mockReturnValueOnce(new Promise((r) => (resolveMic = r)));

    const first = state().startRecording();
    const second = state().startRecording();
    resolveMic(mic.stream);
    await Promise.all([first, second]);

    expect(FakeRecorder.instances).toHaveLength(1);
  });

  it("fails gracefully when browser recording APIs are unavailable", async () => {
    vi.stubGlobal("navigator", {});

    await expect(state().startRecording()).rejects.toThrow();
    expect(state().error).toBeTruthy();
  });

  it("discards stale extractTransactions results if resetState runs in flight", async () => {
    const audio = new Blob(["x".repeat(500)], { type: "audio/webm" });
    useVoiceStore.setState({ audioBlob: audio });

    let resolveExtract!: (txs: unknown[]) => void;
    extractTransactions.mockReturnValueOnce(new Promise((r) => (resolveExtract = r)));

    const pending = state().extractTransactions();
    state().resetState();
    resolveExtract([{ description: "Stale", amount: 99 }]);

    await expect(pending).resolves.toEqual([]);
    expect(state().extractedTransactions).toEqual([]);
    expect(state().isProcessing).toBe(false);
  });
});
