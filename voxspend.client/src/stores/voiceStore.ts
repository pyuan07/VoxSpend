import { create } from "zustand";
import { CreateTransactionRequest } from "../types";
import { getErrorMessage, isAiDailyLimitError } from "../lib/errors";
import i18n from "../lib/i18n";
import voiceService from "../services/api/voiceService";
import { VoiceErrorHandler } from "../utils/voiceErrorHandler";

interface VoiceState {
  // Recording state
  isRecording: boolean;
  isProcessing: boolean;
  /** While processing: "uploading" the audio, then "reading" (server transcribes and extracts). */
  processingStage: "uploading" | "reading" | null;
  recordingTime: number;
  selectedLanguage: string;
  setSelectedLanguage: (language: string) => void;
  error: string | null;
  /** The last extraction was refused because today's free AI requests are used up (no point retrying). */
  aiLimitReached: boolean;
  audioBlob: Blob | null;
  
  // Audio recording refs
  mediaRecorder: MediaRecorder | null;
  audioChunks: Blob[];
  
  // Extracted data
  extractedTransactions: CreateTransactionRequest[];
  
  // Methods
  startRecording: (deviceId?: string) => Promise<void>;
  stopRecording: () => void;
  cancelRecording: () => void;
  /** accountId: the add sheet's "Pay with" account, used for items that name none. */
  extractTransactions: (accountId?: number) => Promise<CreateTransactionRequest[]>;
  resetState: () => void;
  incrementRecordingTime: () => void;
  clearError: () => void;
}

let recordingTimerId: ReturnType<typeof setInterval> | null = null;
let recordingSessionId = 0;
let startingRecording = false;

function clearRecordingTimer(): void {
  if (recordingTimerId !== null) {
    clearInterval(recordingTimerId);
    recordingTimerId = null;
  }
}

function stopMediaTracks(stream: MediaStream | null | undefined): void {
  if (!stream) return;
  for (const track of stream.getTracks()) {
    try {
      track.stop();
    } catch {
      // Ignore track stop errors during cleanup
    }
  }
}

function cleanupRecorder(recorder: MediaRecorder | null, detachHandlers: boolean): void {
  clearRecordingTimer();
  if (!recorder) return;

  if (detachHandlers) {
    recorder.ondataavailable = null;
    recorder.onstop = null;
    recorder.onerror = null;
  }

  try {
    if (recorder.state !== "inactive") {
      recorder.stop();
    }
  } catch {
    // Ignore InvalidStateError if recorder already stopped
  }

  stopMediaTracks(recorder.stream);
}

export const useVoiceStore = create<VoiceState>((set, get) => ({
  // Initial state
  isRecording: false,
  isProcessing: false,
  processingStage: null,
  recordingTime: 0,
  selectedLanguage: "auto", // Default to auto-detect
  error: null,
  aiLimitReached: false,
  audioBlob: null,
  mediaRecorder: null,
  audioChunks: [],
  extractedTransactions: [],
  
  // Start recording
  startRecording: async (deviceId?: string) => {
    if (get().isRecording || startingRecording) {
      return;
    }

    startingRecording = true;
    const sessionAtStart = ++recordingSessionId;
    let stream: MediaStream | null = null;

    try {
      set({ error: null });

      if (
        typeof navigator === "undefined" ||
        !navigator.mediaDevices?.getUserMedia ||
        typeof MediaRecorder === "undefined"
      ) {
        throw new Error(VoiceErrorHandler.getMicrophoneError(new Error("Audio recording is not supported in this browser")));
      }

      const constraints: MediaStreamConstraints = { 
        audio: {
          deviceId: deviceId ? { exact: deviceId } : undefined,
          echoCancellation: true,
          noiseSuppression: true,
          autoGainControl: true
        } 
      };

      stream = await navigator.mediaDevices.getUserMedia(constraints).catch((err) => {
        console.error("Microphone access error:", err);
        throw new Error(VoiceErrorHandler.getMicrophoneError(err));
      });

      // Modal closed or recording cancelled while awaiting microphone permission
      if (sessionAtStart !== recordingSessionId) {
        stopMediaTracks(stream);
        return;
      }

      const getSupportedMimeType = () => {
        const types = [
          'audio/webm; codecs=opus',
          'audio/webm',
          'audio/ogg; codecs=opus',
          'audio/mp4; codecs=mp4a.40.2',
          'audio/mpeg',
          'audio/wav'
        ];
        
        for (const type of types) {
          if (MediaRecorder.isTypeSupported(type)) {
            return type;
          }
        }
        
        console.warn('No preferred MIME types supported, using browser default');
        return '';
      };
      
      const mimeType = getSupportedMimeType();
      const mediaRecorder = new MediaRecorder(stream, mimeType ? { mimeType } : {});
      const audioChunks: Blob[] = [];
      
      mediaRecorder.ondataavailable = (event) => {
        if (event.data.size > 0) {
          audioChunks.push(event.data);
        }
      };
      
      mediaRecorder.onerror = (event) => {
        console.error("MediaRecorder error:", event);
        cleanupRecorder(mediaRecorder, true);
        set({
          isRecording: false,
          recordingTime: 0,
          mediaRecorder: null,
          error: VoiceErrorHandler.getRecordingError(),
        });
      };
      
      mediaRecorder.start(1000);
      clearRecordingTimer();
      
      set({
        isRecording: true,
        recordingTime: 0,
        mediaRecorder,
        audioChunks
      });
      
      recordingTimerId = setInterval(() => {
        if (get().isRecording && sessionAtStart === recordingSessionId) {
          get().incrementRecordingTime();
        } else {
          clearRecordingTimer();
        }
      }, 1000);
      
    } catch (error) {
      console.error("startRecording error:", error);
      stopMediaTracks(stream);
      set({ 
        isRecording: false,
        error: error instanceof Error 
          ? error.message 
          : VoiceErrorHandler.getMicrophoneError(new Error("Unknown microphone error"))
      });
      throw error;
    } finally {
      startingRecording = false;
    }
  },
  
  // Stop recording
  stopRecording: () => {
    const { mediaRecorder, audioChunks, isRecording } = get();
    
    if (!mediaRecorder || !isRecording) {
      console.warn("Cannot stop recording - no active recorder found");
      return;
    }

    clearRecordingTimer();
    const stopSession = recordingSessionId;

    mediaRecorder.onstop = () => {
      stopMediaTracks(mediaRecorder.stream);
      if (stopSession !== recordingSessionId) {
        return;
      }

      const audioBlob = new Blob(audioChunks, { type: mediaRecorder.mimeType || 'audio/webm' });
      set({
        isRecording: false,
        audioBlob
      });
    };
    
    try {
      mediaRecorder.stop();
    } catch (error) {
      console.error("Error stopping MediaRecorder:", error);
      cleanupRecorder(mediaRecorder, true);
      set({ 
        isRecording: false,
        error: VoiceErrorHandler.getRecordingError(error instanceof Error ? error : undefined)
      });
    }
  },
  
  // Cancel recording
  cancelRecording: () => {
    const { mediaRecorder, audioBlob } = get();
    clearRecordingTimer();

    if (!mediaRecorder) {
      console.warn("Cannot cancel recording - no active recorder");
      return;
    }

    try {
      const isRecordingActive = mediaRecorder.state === 'recording';
      if (isRecordingActive) {
        recordingSessionId += 1;
        cleanupRecorder(mediaRecorder, true);
      } else {
        stopMediaTracks(mediaRecorder.stream);
      }
      
      set({
        isRecording: false,
        recordingTime: 0,
        audioBlob: isRecordingActive ? null : audioBlob,
        audioChunks: isRecordingActive ? [] : get().audioChunks
      });
    } catch (error) {
      console.error("Error cancelling recording:", error);
      set({
        isRecording: false,
        recordingTime: 0
      });
    }
  },
  
  // Extract transactions from recorded audio
  extractTransactions: async (accountId?: number) => {
    const { audioBlob } = get();
    
    if (!audioBlob) {
      console.error("No audio blob available for processing", new Error().stack);
      set({ error: VoiceErrorHandler.getAudioValidationError(null) });
      return [];
    }
    
    if (audioBlob.size < 100) {
      console.error("Audio blob is too small to process", audioBlob.size);
      set({ error: VoiceErrorHandler.getAudioValidationError(audioBlob) });
      return [];
    }

    const extractSession = recordingSessionId;
    
    try {
      set({ isProcessing: true, processingStage: "uploading", error: null, aiLimitReached: false });
    
      const blobCopy = audioBlob.slice(0, audioBlob.size, audioBlob.type);
      const { selectedLanguage } = get();
      const transactions = await voiceService.extractTransactions(
        blobCopy,
        selectedLanguage,
        () => {
          if (extractSession === recordingSessionId) {
            set({ processingStage: "reading" });
          }
        },
        accountId
      );

      if (extractSession !== recordingSessionId) {
        return [];
      }

      set({ 
        extractedTransactions: transactions,
        isProcessing: false,
        processingStage: null
      });
      
      return transactions;
    } catch (error) {
      if (extractSession !== recordingSessionId) {
        return [];
      }

      const errorMessage = getErrorMessage(error, i18n.t("failedToProcess"));
      console.error("Error extracting transactions:", error);
      
      const aiLimitReached = isAiDailyLimitError(error);
      const userMessage = aiLimitReached ? errorMessage : VoiceErrorHandler.getProcessingError(errorMessage);
      
      set({ 
        error: userMessage,
        aiLimitReached,
        isProcessing: false,
        processingStage: null
      });
      return [];
    }
  },
  
  // Set selected language
  setSelectedLanguage: (language: string) => {
    set({ selectedLanguage: language });
  },
  
  // Increment recording time counter
  incrementRecordingTime: () => {
    set(state => ({ recordingTime: state.recordingTime + 1 }));
  },
  
  // Clear error message
  clearError: () => {
    set({ error: null });
  },
  
  // Reset state (useful when closing modals, etc.)
  resetState: () => {
    const { mediaRecorder } = get();
    recordingSessionId += 1;
    cleanupRecorder(mediaRecorder, true);
    
    set({
      isRecording: false,
      isProcessing: false,
      processingStage: null,
      recordingTime: 0,
      error: null,
      audioBlob: null,
      mediaRecorder: null,
      audioChunks: [],
      extractedTransactions: []
    });
  }
}));