import { create } from "zustand";
import { CreateTransactionRequest } from "../types";
import { handleApiError } from "../services/api";
import { voiceService } from "../services/api";
import { VoiceErrorHandler } from "../utils/voiceErrorHandler";

interface VoiceState {
  // Recording state
  isRecording: boolean;
  isProcessing: boolean;
  /** While processing: "uploading" the audio, then "reading" (server transcribes and extracts). */
  processingStage: "uploading" | "reading" | null;
  recordingTime: number;
  supportedLanguages: Array<{ code: string; name: string; flag: string }>;
  selectedLanguage: string;
  setSelectedLanguage: (language: string) => void;
  error: string | null;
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
  getSupportedLanguages: () => Promise<void>;
  resetState: () => void;
  incrementRecordingTime: () => void;
  clearError: () => void;
}

export const useVoiceStore = create<VoiceState>((set, get) => ({
  // Initial state
  isRecording: false,
  isProcessing: false,
  processingStage: null,
  recordingTime: 0,
  supportedLanguages: [],
  selectedLanguage: "auto", // Default to auto-detect
  error: null,
  audioBlob: null,
  mediaRecorder: null,
  audioChunks: [],
  extractedTransactions: [],
  
  // Start recording
  startRecording: async (deviceId?: string) => {
    try {
      // Reset any previous error
      set({ error: null });

      // Request microphone access
      const constraints: MediaStreamConstraints = { 
        audio: {
          deviceId: deviceId ? { exact: deviceId } : undefined,
          echoCancellation: true,
          noiseSuppression: true,
          autoGainControl: true
        } 
      };

      const stream = await navigator.mediaDevices.getUserMedia(constraints).catch((err) => {
        console.error("Microphone access error:", err);
        throw new Error(VoiceErrorHandler.getMicrophoneError(err));
      });

      // Setup media recorder with better browser compatibility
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
        
        // Fallback - let the browser decide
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
      
      // Register error handler
      mediaRecorder.onerror = (event) => {
        console.error("MediaRecorder error:", event);
        set({ error: VoiceErrorHandler.getRecordingError() });
      };
      
      // Start recording - collect data every second to ensure we get data even on quick recordings
      mediaRecorder.start(1000);
      
      set({
        isRecording: true,
        recordingTime: 0,
        mediaRecorder,
        audioChunks
      });
      
      // Start a timer that updates every second
      const timerId = setInterval(() => {
        if (get().isRecording) {
          get().incrementRecordingTime();
        } else {
          clearInterval(timerId);
        }
      }, 1000);
      
    } catch (error) {
      console.error("startRecording error:", error);
      set({ 
        error: error instanceof Error 
          ? error.message 
          : VoiceErrorHandler.getMicrophoneError(new Error("Unknown microphone error"))
      });
      throw error; // Re-throw to allow components to handle the error
    }
  },
  
  // Stop recording
  stopRecording: () => {
    const { mediaRecorder, audioChunks, isRecording } = get();
    
    if (!mediaRecorder || !isRecording) {
      console.warn("Cannot stop recording - no active recorder found");
      return;
    }

    // Create onstop handler before stopping to ensure it's registered
    mediaRecorder.onstop = () => {
      const audioBlob = new Blob(audioChunks, { type: mediaRecorder.mimeType || 'audio/webm' });
      
      // Stop all tracks in the stream
      mediaRecorder.stream.getTracks().forEach(track => track.stop());
      
      // Set the audio blob first, then update recording state
      set({
        isRecording: false,
        audioBlob
      });
    };
    
    // Stop the media recorder after setting up the handler
    try {
      mediaRecorder.stop();
    } catch (error) {
      console.error("Error stopping MediaRecorder:", error);
      set({ 
        isRecording: false,
        error: VoiceErrorHandler.getRecordingError(error instanceof Error ? error : undefined)
      });
    }
  },
  
  // Cancel recording
  cancelRecording: () => {
    const { mediaRecorder, audioBlob } = get();
    
    if (!mediaRecorder) {
      console.warn("Cannot cancel recording - no active recorder");
      return;
    }

    try {
      // Check if recorder is in recording state
      const isRecordingActive = mediaRecorder.state === 'recording';
      
      // Stop the media recorder
      if (isRecordingActive) {
        mediaRecorder.stop();
      }
      
      // Stop all tracks in the stream
      mediaRecorder.stream.getTracks().forEach(track => track.stop());
      
      // Only reset the audio blob if we're actually canceling during recording
      set({
        isRecording: false,
        recordingTime: 0,
        // Only clear the audio blob if we're actually canceling an active recording
        // and not if we've already stopped and have a valid audio blob
        audioBlob: isRecordingActive ? null : audioBlob,
        audioChunks: isRecordingActive ? [] : get().audioChunks
      });
    } catch (error) {
      console.error("Error cancelling recording:", error);
      
      // Always reset the recording state on error, but preserve audio blob if it exists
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
    
    try {
      set({ isProcessing: true, processingStage: "uploading", error: null });
    
      // Make a copy of the blob to prevent it from being cleared during processing
      const blobCopy = audioBlob.slice(0, audioBlob.size, audioBlob.type);
      
      // Call the voice service to extract transactions
      const { selectedLanguage } = get();
      const transactions = await voiceService.extractTransactions(
        blobCopy,
        selectedLanguage,
        () => set({ processingStage: "reading" }),
        accountId
      );

      set({ 
        extractedTransactions: transactions,
        isProcessing: false,
        processingStage: null
      });
      
      return transactions;
    } catch (error) {
      const errorMessage = handleApiError(error);
      console.error("Error extracting transactions:", error);
      
      // Use localized error messages
      const userMessage = VoiceErrorHandler.getProcessingError(errorMessage);
      
      set({ 
        error: userMessage,
        isProcessing: false,
        processingStage: null
      });
      return [];
    }
  },
  
  // Get supported languages for voice recognition
  getSupportedLanguages: async () => {
    try {
      set({ error: null });
      
      const response = await voiceService.getSupportedLanguages();
      
      set({
        supportedLanguages: response.SupportedLanguages || [],
        selectedLanguage: response.DefaultLanguage || "en"
      });
    } catch (error) {
      const errorMessage = handleApiError(error);
      set({ error: errorMessage });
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
    
    // Stop any active recording
    if (mediaRecorder && get().isRecording) {
      mediaRecorder.stop();
      mediaRecorder.stream.getTracks().forEach(track => track.stop());
    }
    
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