import i18n from '@/lib/i18n';

/**
 * Handles voice-related errors and returns localized error messages
 */
export class VoiceErrorHandler {
  /**
   * Get localized error message for microphone access errors
   */
  static getMicrophoneError(error: Error): string {
    const errorName = error.name;
    
    if (errorName === "NotAllowedError" || errorName === "PermissionDeniedError") {
      return i18n.t('microphoneAccessDenied');
    } else if (errorName === "NotFoundError" || errorName === "DevicesNotFoundError") {
      return i18n.t('microphoneNotFound');
    }
    
    return i18n.t('couldNotStartRecording');
  }

  /**
   * Get localized error message for recording errors
   */
  static getRecordingError(error?: Error): string {
    if (error) {
      console.error('Recording error:', error);
    }
    return i18n.t('recordingError');
  }

  /**
   * Get localized error message for processing errors
   */
  static getProcessingError(error: Error | string): string {
    const errorMessage = typeof error === 'string' ? error : error.message;
    
    // Nothing was heard: a microphone or voice-language problem, not something the AI misread
    if (errorMessage.includes("No speech detected")) {
      return i18n.t('noSpeechDetected');
    }
    if (errorMessage.includes("Could not understand")) {
      return i18n.t('couldNotUnderstandRecording');
    }
    
    return i18n.t('voiceProcessingFailed');
  }

  /**
   * Get localized error message for audio validation errors
   */
  static getAudioValidationError(audioBlob: Blob | null): string {
    if (!audioBlob) {
      return i18n.t('noRecordedAudio');
    }
    
    if (audioBlob.size < 100) {
      return i18n.t('recordingTooShort');
    }
    
    return i18n.t('voiceProcessingFailed');
  }

  /**
   * Get localized processing message
   */
  static getProcessingMessage(): string {
    return i18n.t('processingVoiceInput');
  }

  /**
   * Get localized recording in progress message
   */
  static getRecordingMessage(): string {
    return i18n.t('recordingInProgress');
  }
}