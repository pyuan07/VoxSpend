import { describe, expect, it } from "vitest";
import i18n from "@/lib/i18n";
import { VoiceErrorHandler } from "./voiceErrorHandler";

describe("VoiceErrorHandler.getProcessingError", () => {
  it("says no speech was heard when the server found none", () => {
    expect(VoiceErrorHandler.getProcessingError("No speech detected in the audio.")).toBe(i18n.t("noSpeechDetected"));
  });

  it("says the recording was not understood when the AI found no transaction", () => {
    expect(
      VoiceErrorHandler.getProcessingError(new Error("Failed to extract transaction details. Could not understand the speech."))
    ).toBe(i18n.t("couldNotUnderstandRecording"));
  });

  it("falls back to a generic message", () => {
    expect(VoiceErrorHandler.getProcessingError("Error from speech recognition service: Unauthorized")).toBe(
      i18n.t("voiceProcessingFailed")
    );
  });
});
