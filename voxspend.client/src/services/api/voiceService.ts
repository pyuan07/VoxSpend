import apiClient from "./apiClient";
import { CreateTransactionRequest } from "@/types";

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
  async extractTransactions(audioBlob: Blob, language?: string): Promise<CreateTransactionRequest[]> {
    try {
      const formData = new FormData();
      formData.append('audioFile', audioBlob, 'recording.wav');
      
      if (language) {
        formData.append('language', language);
      }
      
      const response = await apiClient.post('/voice/voice-to-transaction', formData, {
        headers: {
          'Content-Type': 'multipart/form-data'
        },
        timeout: 60000 //1min timeout (as it include voice-to-text and ai)
      });
      
      return response.data || [];
    } catch (error) {
      console.error('Error extracting transactions from audio:', error);
      throw error;
    }
  }
  
  /**
   * Transcribe audio to text
   * @param audioBlob - The recorded audio blob
   * @param provider - Optional provider name (e.g., "vosk", "deepgram")
   * @returns Transcribed text
   */
  async transcribeAudio(audioBlob: Blob, provider?: string): Promise<string> {
    try {
      const formData = new FormData();
      formData.append('audioFile', audioBlob, 'recording.wav');
      
      let url = '/voice/transcribe';
      if (provider) {
        const params = new URLSearchParams();
        if (provider) params.append('provider', provider);
        url += `?${params.toString()}`;
      }
      
      const response = await apiClient.post(url, formData, {
        headers: {
          'Content-Type': 'multipart/form-data'
        }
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