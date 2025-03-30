import { create } from "zustand";
import { CreateTransactionRequest } from "../types";
import { handleApiError } from "../services/api";
import { voiceService } from "../services/api";

interface VoiceState {
  // Recording state
  isRecording: boolean;
  isProcessing: boolean;
  recordingTime: number;
  supportedLanguages: Array<{ code: string; name: string; flag: string }>;
  selectedLanguage: string;
  error: string | null;
  audioBlob: Blob | null;
  
  // Audio recording refs
  mediaRecorder: MediaRecorder | null;
  audioChunks: Blob[];
  
  // Extracted data
  extractedTransactions: CreateTransactionRequest[];
  
  // Methods
  startRecording: () => Promise<void>;
  stopRecording: () => void;
  cancelRecording: () => void;
  extractTransactions: () => Promise<CreateTransactionRequest[]>;
  getSupportedLanguages: () => Promise<void>;
  resetState: () => void;
  incrementRecordingTime: () => void;
  clearError: () => void;
}

export const useVoiceStore = create<VoiceState>((set, get) => ({
  // Initial state
  isRecording: false,
  isProcessing: false,
  recordingTime: 0,
  supportedLanguages: [],
  selectedLanguage: "en", // Default to English
  error: null,
  audioBlob: null,
  mediaRecorder: null,
  audioChunks: [],
  extractedTransactions: [],
  
  // Start recording
  startRecording: async () => {
    try {
      // Reset any previous error
      set({ error: null });
      
      console.log("Requesting microphone access...");
      
      // Request microphone access
      const stream = await navigator.mediaDevices.getUserMedia({ 
        audio: {
          echoCancellation: true,
          noiseSuppression: true,
          autoGainControl: true
        } 
      }).catch((err) => {
        console.error("Microphone access error:", err);
        // Convert browser permission errors to more user-friendly messages
        if (err.name === "NotAllowedError" || err.name === "PermissionDeniedError") {
          throw new Error("Microphone access denied. Please allow microphone access in your browser settings.");
        } else if (err.name === "NotFoundError" || err.name === "DevicesNotFoundError") {
          throw new Error("No microphone found. Please connect a microphone and try again.");
        }
        throw err;
      });
      
      console.log("Microphone access granted, setting up recorder...");
      
      // Setup media recorder - use audio/webm MIME type for better browser compatibility
      const mimeType = MediaRecorder.isTypeSupported('audio/webm') 
        ? 'audio/webm' 
        : 'audio/ogg; codecs=opus';
      
      const mediaRecorder = new MediaRecorder(stream, { mimeType });
      const audioChunks: Blob[] = [];
      
      mediaRecorder.ondataavailable = (event) => {
        if (event.data.size > 0) {
          console.log(`Recording data chunk received: ${event.data.size} bytes`);
          audioChunks.push(event.data);
        }
      };
      
      // Register error handler
      mediaRecorder.onerror = (event) => {
        console.error("MediaRecorder error:", event);
        set({ error: "An error occurred during recording. Please try again." });
      };
      
      // Start recording - collect data every second to ensure we get data even on quick recordings
      mediaRecorder.start(1000);
      console.log("Recording started successfully");
      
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
          : "Failed to access microphone. Please check permissions."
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
    
    console.log("Stopping recording...");
    
    // Debug the recorder state
    console.log(`MediaRecorder state before stopping: ${mediaRecorder.state}`);
    
    // Create onstop handler before stopping to ensure it's registered
    mediaRecorder.onstop = () => {
      console.log(`Recording stopped, creating blob from ${audioChunks.length} chunks`);
      const audioBlob = new Blob(audioChunks, { type: mediaRecorder.mimeType || 'audio/webm' });
      console.log(`Blob created: ${audioBlob.size} bytes, type: ${audioBlob.type}`);
      
      // Stop all tracks in the stream
      mediaRecorder.stream.getTracks().forEach(track => track.stop());
      
      // Set the audio blob first, then update recording state
      set({
        isRecording: false,
        audioBlob
      });
      
      console.log("Audio blob stored successfully:", audioBlob.size);
    };
    
    // Stop the media recorder after setting up the handler
    try {
      mediaRecorder.stop();
      console.log("MediaRecorder.stop() called successfully");
    } catch (error) {
      console.error("Error stopping MediaRecorder:", error);
      set({ 
        isRecording: false,
        error: "Error stopping recorder. Please try again."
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
    
    console.log("Cancelling recording...");
    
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
      
      console.log("Recording cancelled successfully");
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
  extractTransactions: async () => {
    const { audioBlob } = get();
    
    if (!audioBlob) {
      console.error("No audio blob available for processing", new Error().stack);
      set({ error: "No recorded audio available. Please try recording again." });
      return [];
    }
    
    if (audioBlob.size < 100) {
      console.error("Audio blob is too small to process", audioBlob.size);
      set({ error: "Recording is too short or empty. Please try speaking clearly and recording again." });
      return [];
    }
    
    try {
      set({ isProcessing: true, error: null });
    
      // Make a copy of the blob to prevent it from being cleared during processing
      const blobCopy = audioBlob.slice(0, audioBlob.size, audioBlob.type);
      
      // Call the voice service to extract transactions
      const transactions = await voiceService.extractTransactions(blobCopy);
      
      console.log("Voice processing complete, transactions received:", transactions);
      
      set({ 
        extractedTransactions: transactions,
        isProcessing: false 
      });
      
      return transactions;
    } catch (error) {
      const errorMessage = handleApiError(error);
      console.error("Error extracting transactions:", error);
      
      // Check for specific error messages to provide better feedback
      let userMessage = errorMessage;
      if (errorMessage.includes("Could not understand")) {
        userMessage = "Could not understand the recording. Please speak clearly and try again.";
      }
      else{
        userMessage = errorMessage;
      }
      
      set({ 
        error: userMessage,
        isProcessing: false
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
      recordingTime: 0,
      error: null,
      audioBlob: null,
      mediaRecorder: null,
      audioChunks: [],
      extractedTransactions: []
    });
  }
})); 