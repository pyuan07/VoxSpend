import apiClient from "./apiClient";
import { CreateTransactionRequest } from "@/types";

/** Sent with extraction requests so the server resolves "today" / "yesterday" in the user's own time zone. */
const userTimeZone = () => Intl.DateTimeFormat().resolvedOptions().timeZone;

/**
 * Service for voice processing related API calls
 */
class VoiceService {
  /**
   * Extract transactions from audio file
   * @param audioBlob - The recorded audio blob
   * @param language - Optional language code (e.g., "en", "fr", "cn")
   * @returns Array of extracted transactions
   */
  async extractTransactions(
    audioBlob: Blob,
    language?: string,
    /** Called once the audio has finished uploading and the server is working on it. */
    onUploaded?: () => void,
    /** The account picked in the add sheet ("Pay with"), for items that name none. */
    accountId?: number
  ): Promise<CreateTransactionRequest[]> {
    try {
      const formData = new FormData();
      formData.append('audioFile', audioBlob, 'recording.wav');

      // Language must be a query param — controller reads [FromQuery], not FormData
      const params = new URLSearchParams();
      if (language && language !== 'auto') {
        params.append('language', language);
      }
      params.append('timeZone', userTimeZone());
      if (accountId) params.append('accountId', String(accountId));
      const url = `/voice/voice-to-transaction?${params}`;

      // Calculate timeout based on audio length and size
      const calculateTimeout = (blob: Blob): number => {
        const baseSizeKB = blob.size / 1024;
        const baseTimeout = 30000;
        const sizeMultiplier = Math.max(1, Math.ceil(baseSizeKB / 100));
        const calculatedTimeout = baseTimeout + (sizeMultiplier * 30000);
        const timeout = Math.min(Math.max(calculatedTimeout, 30000), 180000);
        return timeout;
      };

      const response = await apiClient.post(url, formData, {
        headers: {
          'Content-Type': 'multipart/form-data'
        },
        timeout: calculateTimeout(audioBlob),
        onUploadProgress: (event) => {
          if (event.total ? event.loaded >= event.total : event.progress === 1) onUploaded?.();
        },
      });
      
      return response.data || [];
    } catch (error) {
      console.error('Error extracting transactions from audio:', error);
      throw error;
    }
  }
  
  /** Same AI pipeline as voice input, for a typed note such as "lunch 12, grab 8 yesterday". */
  async extractFromText(text: string, accountId?: number): Promise<CreateTransactionRequest[]> {
    const response = await apiClient.post(
      '/voice/text-to-transaction',
      { text, timeZone: userTimeZone(), ...(accountId ? { accountId } : {}) },
      { timeout: 90000 }
    );
    return response.data || [];
  }

  /**
   * Transcribe audio to text
   * @param audioBlob - The recorded audio blob
   * @param provider - Optional provider name (e.g., "vosk", "deepgram")
   * @returns Transcribed text
   */
  async transcribeAudio(audioBlob: Blob, provider?: string, language?: string): Promise<string> {
    try {
      const formData = new FormData();
      formData.append('audioFile', audioBlob, 'recording.wav');
      
      let url = '/voice/transcribe';
      const params = new URLSearchParams();
      if (provider) params.append('provider', provider);
      if (language && language !== 'auto') params.append('language', language);
      if (params.size > 0) url += `?${params.toString()}`;
      
      // Calculate timeout based on audio size (transcription only, faster than full processing)
      const calculateTranscriptionTimeout = (audioBlob: Blob): number => {
        const baseSizeKB = audioBlob.size / 1024;
        const baseTimeout = 15000; // 15 seconds base timeout
        const sizeMultiplier = Math.max(1, Math.ceil(baseSizeKB / 100)); // +15s per 100KB
        const calculatedTimeout = baseTimeout + (sizeMultiplier * 15000);
        
        // Ensure timeout is between 15s and 90s for transcription
        const timeout = Math.min(Math.max(calculatedTimeout, 15000), 90000);
        
        return timeout;
      };
      
      const response = await apiClient.post(url, formData, {
        headers: {
          'Content-Type': 'multipart/form-data'
        },
        timeout: calculateTranscriptionTimeout(audioBlob)
      });
      
      return response.data || '';
    } catch (error) {
      console.error('Error transcribing audio:', error);
      throw error;
    }
  }
  
  /**
   * Get available voice services
   * @returns Information about available voice services and default provider
   */
  async getVoiceServices() {
    try {
      const response = await apiClient.get('/voice/services');
      return response.data;
    } catch (error) {
      console.error('Error getting voice services:', error);
      throw error;
    }
  }
  
  /**
   * Get supported languages for voice recognition
   * @returns List of supported languages
   */
  async getSupportedLanguages() {
    try {
      const response = await apiClient.get('/voice/languages');
      return response.data;
    } catch (error) {
      console.error('Error getting supported languages:', error);
      throw error;
    }
  }
}

const voiceService = new VoiceService();
export default voiceService; 