import React, { useEffect, useRef, useState } from "react";
import { Loader2Icon, XIcon, MicIcon, CheckIcon, ArrowLeftIcon, RotateCcwIcon, PlayIcon, PauseIcon } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useVoiceStore } from "@/stores/voiceStore";
import { CreateTransactionRequest } from "../../../types";
import { Button } from "@/components/ui/button";

interface VoiceRecorderProps {
  onTransactionsExtracted?: (transactions: CreateTransactionRequest[]) => void;
  onCancel?: () => void;
}

const VoiceRecorder: React.FC<VoiceRecorderProps> = ({
  onTransactionsExtracted,
  onCancel
}) => {
  const { t } = useTranslation();
  // Single ref object for all recording-related flags
  const recordingState = useRef({
    normalStop: false,
    processed: false,
    isUnmounting: false
  });

  // State for microphone device info
  const [currentMicDevice, setCurrentMicDevice] = useState<string | null>(null);
  const [availableDevices, setAvailableDevices] = useState<MediaDeviceInfo[]>([]);
  
  // Debug mode state
  const [debugMode, setDebugMode] = useState<boolean>(false);
  const [isPlayingAudio, setIsPlayingAudio] = useState<boolean>(false);
  const audioRef = useRef<HTMLAudioElement | null>(null);

  const {
    isRecording,
    isProcessing,
    recordingTime,
    error,
    stopRecording,
    cancelRecording,
    startRecording,
    extractTransactions,
    audioBlob
  } = useVoiceStore();

  // Format recording time
  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${secs < 10 ? '0' : ''}${secs}`;
  };

  // Keyboard shortcut listener for debug mode (Ctrl+D or Cmd+D)
  useEffect(() => {
    const handleKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key === 'd') {
        event.preventDefault();
        setDebugMode(prev => !prev);
        console.log(`Debug mode ${!debugMode ? 'enabled' : 'disabled'}`);
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [debugMode]);

  // Get available microphone devices
  useEffect(() => {
    const getAudioDevices = async () => {
      try {
        // Request permissions first
        await navigator.mediaDevices.getUserMedia({ audio: true });
        const devices = await navigator.mediaDevices.enumerateDevices();
        const audioInputs = devices.filter(device => device.kind === 'audioinput');
        setAvailableDevices(audioInputs);
        
        // Set default device
        const defaultDevice = audioInputs.find(device => device.deviceId === 'default') || audioInputs[0];
        if (defaultDevice) {
          setCurrentMicDevice(defaultDevice.label || 'Default microphone');
        }
      } catch (error) {
        console.error('Error getting audio devices:', error);
        setCurrentMicDevice('Microphone access required');
      }
    };

    getAudioDevices();
  }, []);

  // Clean up recording when component unmounts
  useEffect(() => {
    return () => {
      // Only cancel if we're truly unmounting, not just being hidden
      if (isRecording && !recordingState.current.normalStop) {
        console.log("Component unmounting, cancelling recording");
        recordingState.current.isUnmounting = true;
        cancelRecording();
      }
    };
  }, [isRecording, cancelRecording]);

  // Process voice after stopping and reset flags when recording state changes
  useEffect(() => {
    // Reset processed flag when starting a new recording
    if (isRecording) {
      recordingState.current.processed = false;
      recordingState.current.isUnmounting = false;
      return;
    }

    // Process the recording when stopped normally and component is still mounted
    const processVoice = async () => {
      const { normalStop, processed, isUnmounting } = recordingState.current;
      
      if (!isRecording && !isProcessing && recordingTime > 0 && normalStop && !processed && !isUnmounting) {
        console.log("Processing voice recording...");
        recordingState.current.processed = true;
        
        const transactions = await extractTransactions();
        if (onTransactionsExtracted && !isUnmounting) {
          console.log("Calling onTransactionsExtracted with results");
          onTransactionsExtracted(transactions);
        }
      }
    };

    processVoice();
  }, [isRecording, isProcessing, recordingTime, extractTransactions, onTransactionsExtracted]);

  // Handle back - just close voice recorder
  const handleBack = () => {
    console.log("Back button clicked - closing voice recorder");
    recordingState.current.normalStop = false;
    recordingState.current.processed = false;
    cancelRecording();
    onCancel?.();
  };

  // Handle restart - start a new recording
  const handleRestart = async () => {
    console.log("Restart button clicked - restarting recording");
    recordingState.current.normalStop = false;
    recordingState.current.processed = false;
    cancelRecording();
    // Wait a moment for cleanup then start new recording
    setTimeout(async () => {
      try {
        await startRecording();
      } catch (error) {
        console.error("Failed to restart recording:", error);
      }
    }, 100);
  };

  // Handle completing - process the recording
  const handleComplete = () => {
    console.log("Complete button clicked - processing voice");
    recordingState.current.normalStop = true;
    stopRecording();
  };

  // Handle playing/pausing recorded audio
  const handlePlayPause = () => {
    if (!audioBlob) {
      console.warn("No audio blob available for playback");
      return;
    }

    if (!audioRef.current) {
      // Create audio element
      const audioUrl = URL.createObjectURL(audioBlob);
      audioRef.current = new Audio(audioUrl);
      
      audioRef.current.onended = () => {
        setIsPlayingAudio(false);
      };
      
      audioRef.current.onerror = () => {
        console.error("Error playing audio");
        setIsPlayingAudio(false);
      };
    }

    if (isPlayingAudio) {
      audioRef.current.pause();
      setIsPlayingAudio(false);
    } else {
      audioRef.current.play().then(() => {
        setIsPlayingAudio(true);
      }).catch((error) => {
        console.error("Error playing audio:", error);
        setIsPlayingAudio(false);
      });
    }
  };

  // Cleanup audio when component unmounts or audio blob changes
  useEffect(() => {
    return () => {
      if (audioRef.current) {
        audioRef.current.pause();
        URL.revokeObjectURL(audioRef.current.src);
        audioRef.current = null;
      }
    };
  }, [audioBlob]);

  return (
    <div className="mb-4">
      {/* Error message */}
      {error && (
        <div className="mb-4 bg-red-50 border border-red-200 p-3 rounded-md text-red-700">
          {error}
        </div>
      )}

      {/* Voice recording UI */}
      {isRecording && (
        <div className="bg-blue-50 border border-blue-200 p-4 rounded-lg shadow-sm">
          {/* Current microphone info */}
          {currentMicDevice && (
            <div className="flex items-center mb-3 text-sm text-blue-600">
              <MicIcon className="h-4 w-4 mr-2 flex-shrink-0" />
              <span className="truncate">{currentMicDevice}</span>
            </div>
          )}
          
          {/* Recording status and controls */}
          <div className="flex items-center justify-between">
            <div className="flex items-center">
              <div className="w-3 h-3 bg-red-500 rounded-full animate-pulse mr-2 flex-shrink-0"></div>
              <span className="text-blue-700 font-medium text-sm sm:text-base">
                {t('recordingInProgress')} {formatTime(recordingTime)}
              </span>
            </div>
            <div className="flex space-x-2">
              <Button 
                variant="outline" 
                size="sm" 
                onClick={handleBack}
                className="border-gray-300 text-gray-600 hover:bg-gray-50 h-8 w-8 p-0 active:scale-95 transition-transform"
                title="Close voice recorder"
              >
                <ArrowLeftIcon className="h-4 w-4" />
              </Button>
              <Button 
                variant="outline" 
                size="sm" 
                onClick={handleRestart}
                className="border-orange-300 text-orange-600 hover:bg-orange-50 h-8 w-8 p-0 active:scale-95 transition-transform"
                title="Restart recording"
              >
                <RotateCcwIcon className="h-4 w-4" />
              </Button>
              <Button 
                variant="default" 
                size="sm" 
                onClick={handleComplete}
                className="bg-green-600 hover:bg-green-700 text-white h-8 w-8 p-0 active:scale-95 transition-transform"
                title="Complete and process recording"
              >
                <CheckIcon className="h-4 w-4" />
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* Debug mode indicator */}
      {debugMode && (
        <div className="mb-3 bg-yellow-50 border border-yellow-200 p-3 rounded-lg">
          <div className="flex items-center text-sm text-yellow-700">
            <span className="font-medium">🐛 Debug Mode Active</span>
            <span className="ml-2 text-xs">(Press Ctrl+D to toggle)</span>
          </div>
        </div>
      )}

      {/* Debug playback controls - only show when not recording and audio exists */}
      {debugMode && !isRecording && !isProcessing && audioBlob && (
        <div className="mb-4 bg-purple-50 border border-purple-200 p-4 rounded-lg shadow-sm">
          <div className="flex items-center justify-between">
            <div className="flex items-center">
              <span className="text-purple-700 font-medium text-sm">
                Recorded Audio ({Math.round(audioBlob.size / 1024)}KB)
              </span>
            </div>
            <div className="flex space-x-2">
              <Button 
                variant="outline" 
                size="sm" 
                onClick={handlePlayPause}
                className="border-purple-300 text-purple-600 hover:bg-purple-50 h-8 w-8 p-0 active:scale-95 transition-transform"
                title={isPlayingAudio ? "Pause audio" : "Play recorded audio"}
              >
                {isPlayingAudio ? (
                  <PauseIcon className="h-4 w-4" />
                ) : (
                  <PlayIcon className="h-4 w-4" />
                )}
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* Processing indicator */}
      {isProcessing && (
        <div className="bg-blue-50 border border-blue-200 p-4 rounded-lg shadow-sm">
          {/* Current microphone info during processing */}
          {currentMicDevice && (
            <div className="flex items-center mb-3 text-sm text-blue-600">
              <MicIcon className="h-4 w-4 mr-2 flex-shrink-0" />
              <span className="truncate">{currentMicDevice}</span>
            </div>
          )}
          
          <div className="flex items-center justify-center">
            <Loader2Icon className="h-5 w-5 animate-spin mr-3 text-blue-600" />
            <span className="text-blue-700 font-medium text-sm sm:text-base">
              {t('processingVoiceInput')}
            </span>
          </div>
        </div>
      )}
    </div>
  );
};

export default VoiceRecorder;