import React, { useEffect, useRef, useState, useCallback } from "react";
import { Loader2Icon, MicIcon, CheckIcon, ArrowLeftIcon, RotateCcwIcon, PlayIcon, PauseIcon, Bug } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useVoiceStore } from "@/stores/voiceStore";
import { CreateTransactionRequest } from "../../../types";
import { Button } from "@/components/ui/button";
import { 
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Label } from "@/components/ui/label";

interface VoiceRecorderProps {
  onTransactionsExtracted?: (transactions: CreateTransactionRequest[]) => void;
  onCancel?: () => void;
}

// Audio Visualizer Component
const AudioVisualizer: React.FC<{ stream: MediaStream | null, isRecording: boolean }> = ({ stream, isRecording }) => {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const animationRef = useRef<number>();
  const analyserRef = useRef<AnalyserNode>();
  const dataArrayRef = useRef<Uint8Array>();
  const sourceRef = useRef<MediaStreamAudioSourceNode>();
  const audioContextRef = useRef<AudioContext>();

  useEffect(() => {
    if (!stream || !isRecording || !canvasRef.current) return;

    try {
      if (!audioContextRef.current) {
        audioContextRef.current = new (window.AudioContext || (window as any).webkitAudioContext)();
      }

      const audioContext = audioContextRef.current;
      
      // Close existing context if state changed weirdly (cleanup)
      if (audioContext.state === 'suspended') {
        audioContext.resume();
      }

      const analyser = audioContext.createAnalyser();
      analyser.fftSize = 256;
      const bufferLength = analyser.frequencyBinCount;
      const dataArray = new Uint8Array(bufferLength);
      
      const source = audioContext.createMediaStreamSource(stream);
      source.connect(analyser);

      analyserRef.current = analyser;
      dataArrayRef.current = dataArray;
      sourceRef.current = source;

      const canvas = canvasRef.current;
      const canvasCtx = canvas.getContext('2d');
      if (!canvasCtx) return;

      const draw = () => {
        if (!isRecording) return;

        animationRef.current = requestAnimationFrame(draw);

        analyser.getByteFrequencyData(dataArray);

        const isDark = document.documentElement.classList.contains('dark');
        canvasCtx.fillStyle = isDark ? 'rgb(31, 41, 55)' : 'rgb(249, 250, 251)';
        canvasCtx.fillRect(0, 0, canvas.width, canvas.height);

        const barWidth = (canvas.width / bufferLength) * 2.5;
        let barHeight;
        let x = 0;

        for (let i = 0; i < bufferLength; i++) {
          barHeight = dataArray[i] / 2;

          // Gradient color from blue to purple
          const r = 50 + (barHeight + (25 * (i / bufferLength)));
          const g = 100 + (25 * (i / bufferLength)); 
          const b = 255;

          canvasCtx.fillStyle = `rgb(${r},${g},${b})`;
          canvasCtx.fillRect(x, canvas.height - barHeight, barWidth, barHeight);

          x += barWidth + 1;
        }
      };

      draw();
    } catch (err) {
      console.error("Error setting up visualizer:", err);
    }

    return () => {
      if (animationRef.current) {
        cancelAnimationFrame(animationRef.current);
      }
      // Don't close AudioContext immediately as it might cut off recording sound,
      // but do disconnect nodes
      if (sourceRef.current) {
        sourceRef.current.disconnect(); 
      }
    };
  }, [stream, isRecording]);

  return <canvas ref={canvasRef} width={300} height={60} className="w-full h-16 rounded-md bg-muted border border-border" />;
};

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
  const [audioDevices, setAudioDevices] = useState<MediaDeviceInfo[]>([]);
  const [selectedDeviceId, setSelectedDeviceId] = useState<string>('default');
  const [permissionGranted, setPermissionGranted] = useState<boolean>(false);
  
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
    audioBlob,
    mediaRecorder,
    selectedLanguage,
    setSelectedLanguage
  } = useVoiceStore();

  // Format recording time
  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${secs < 10 ? '0' : ''}${secs}`;
  };

  // Dev-only keyboard shortcut for debug playback (Ctrl+D or Cmd+D)
  useEffect(() => {
    if (!import.meta.env.DEV) return;

    const handleKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key === 'd') {
        event.preventDefault();
        setDebugMode(prev => !prev);
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, []);

  // Request permissions and get devices
  const checkPermissionsAndGetDevices = useCallback(async () => {
    try {
      // First try to enumerate devices
      const devices = await navigator.mediaDevices.enumerateDevices();
      const audioInputs = devices.filter(device => device.kind === 'audioinput');
      
      // If we have devices but no labels, we need to request permission
      const hasLabels = audioInputs.some(d => d.label.length > 0);
      
      if (!hasLabels) {
        // Request permission momentarily
        const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
        stream.getTracks().forEach(t => t.stop()); // Stop immediately
        setPermissionGranted(true);
        // Re-enumerate
        const devicesWithLabels = await navigator.mediaDevices.enumerateDevices();
        const audioInputsWithLabels = devicesWithLabels.filter(device => device.kind === 'audioinput');
        setAudioDevices(audioInputsWithLabels);
      } else {
        setPermissionGranted(true);
        setAudioDevices(audioInputs);
      }
    } catch (error) {
      console.error('Error getting audio devices:', error);
      // Don't block UI, user can still try to record which will trigger browser permission prompt
    }
  }, []);

  // Initial check
  useEffect(() => {
    checkPermissionsAndGetDevices();
    
    // Listen for device changes
    navigator.mediaDevices.addEventListener('devicechange', checkPermissionsAndGetDevices);
    return () => navigator.mediaDevices.removeEventListener('devicechange', checkPermissionsAndGetDevices);
  }, [checkPermissionsAndGetDevices]);

  // Clean up recording when component unmounts
  useEffect(() => {
    return () => {
      // Only cancel if we're truly unmounting, not just being hidden
      if (isRecording && !recordingState.current.normalStop) {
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
        recordingState.current.processed = true;
        
        const transactions = await extractTransactions();
        if (onTransactionsExtracted && !isUnmounting) {
          onTransactionsExtracted(transactions);
        }
      }
    };

    processVoice();
  }, [isRecording, isProcessing, recordingTime, extractTransactions, onTransactionsExtracted]);

  // Handle start recording
  const handleStartRecording = async () => {
    try {
      await startRecording(selectedDeviceId);
    } catch (error) {
      console.error("Failed to start recording:", error);
    }
  };

  // Handle back - just close voice recorder
  const handleBack = () => {
    recordingState.current.normalStop = false;
    recordingState.current.processed = false;
    cancelRecording();
    onCancel?.();
  };

  // Handle restart - start a new recording
  const handleRestart = async () => {
    recordingState.current.normalStop = false;
    recordingState.current.processed = false;
    cancelRecording();
    // Wait a moment for cleanup then start new recording
    setTimeout(async () => {
      try {
        await startRecording(selectedDeviceId);
      } catch (error) {
        console.error("Failed to restart recording:", error);
      }
    }, 100);
  };

  // Handle completing - process the recording
  const handleComplete = () => {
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
        <div className="mb-4 bg-destructive/10 border border-destructive/30 p-3 rounded-md text-destructive text-sm">
          {error}
        </div>
      )}

      {/* Voice recording UI */}
      {isRecording ? (
        <div className="bg-primary/10 border border-primary/30 p-4 rounded-lg shadow-sm">
          {/* Active Microphone Display */}
          <div className="flex items-center mb-3 text-xs text-primary font-medium bg-primary/50 p-2 rounded border border-primary/30">
            <MicIcon className="h-3 w-3 mr-2 text-primary flex-shrink-0" />
            <span className="truncate">
              {audioDevices.find(d => d.deviceId === selectedDeviceId)?.label || 'Default Microphone'}
            </span>
          </div>

          {/* Visualizer */}
          <div className="mb-4">
             <AudioVisualizer stream={mediaRecorder?.stream || null} isRecording={isRecording} />
          </div>

          {/* Recording status and controls */}
          <div className="flex items-center justify-between">
            <div className="flex items-center">
              <div className="w-3 h-3 bg-destructive rounded-full animate-pulse mr-2 flex-shrink-0"></div>
              <span className="text-primary font-medium text-sm sm:text-base">
                {t('recordingInProgress')} {formatTime(recordingTime)}
              </span>
            </div>
            <div className="flex space-x-2">
              <Button
                variant="outline"
                size="sm"
                onClick={handleBack}
                className="border-input text-muted-foreground hover:bg-muted h-9 w-9 p-0 active:scale-95 transition-transform"
                title="Cancel"
              >
                <ArrowLeftIcon className="h-4 w-4" />
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={handleRestart}
                className="border-warning/30 text-warning hover:bg-warning/10 h-9 w-9 p-0 active:scale-95 transition-transform"
                title="Restart"
              >
                <RotateCcwIcon className="h-4 w-4" />
              </Button>
              <Button
                variant="default"
                size="sm"
                onClick={handleComplete}
                className="bg-success hover:bg-success/90 text-success-foreground h-9 w-9 p-0 active:scale-95 transition-transform"
                title="Finish"
              >
                <CheckIcon className="h-4 w-4" />
              </Button>
            </div>
          </div>
        </div>
      ) : isProcessing ? (
        <div className="bg-primary/10 border border-primary/30 p-6 rounded-lg shadow-sm">
          <div className="flex flex-col items-center justify-center">
            <Loader2Icon className="h-8 w-8 animate-spin mb-3 text-primary" />
            <span className="text-primary font-medium text-base">
              {t('processingVoiceInput')}
            </span>
            <p className="text-primary text-xs mt-2">Uploading and analyzing audio...</p>
          </div>
        </div>
      ) : (
        /* Ready to record state */
        <div className="bg-muted/50 border border-border p-4 rounded-lg shadow-sm">
           <div className="mb-3">
              <Label className="text-xs font-medium text-muted-foreground mb-1.5 block">Language</Label>
              <Select value={selectedLanguage} onValueChange={setSelectedLanguage}>
                <SelectTrigger className="w-full h-9 text-sm">
                  <SelectValue placeholder="Select Language" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="auto">Auto-detect</SelectItem>
                  <SelectItem value="en">English (US)</SelectItem>
                  <SelectItem value="cn">Chinese</SelectItem>
                  <SelectItem value="fr">French</SelectItem>
                  <SelectItem value="de">German</SelectItem>
                  <SelectItem value="es">Spanish</SelectItem>
                </SelectContent>
              </Select>
           </div>

           <div className="mb-4">
              <Label className="text-xs font-medium text-muted-foreground mb-1.5 block">Microphone</Label>
              <Select value={selectedDeviceId} onValueChange={setSelectedDeviceId} disabled={audioDevices.length === 0}>
                <SelectTrigger className="w-full h-9 text-sm">
                  <SelectValue placeholder={audioDevices.length === 0 ? "Checking devices..." : "Select Microphone"} />
                </SelectTrigger>
                <SelectContent>
                   {audioDevices.length > 0 ? (
                     audioDevices.map((device) => (
                       <SelectItem key={device.deviceId} value={device.deviceId}>
                         {device.label || `Microphone ${device.deviceId.slice(0, 4)}...`}
                       </SelectItem>
                     ))
                   ) : (
                     <SelectItem value="default">Default Microphone</SelectItem>
                   )}
                </SelectContent>
              </Select>
              {audioDevices.length === 0 && !permissionGranted && (
                 <p className="text-xs text-warning mt-1">Please allow microphone access to select device.</p>
              )}
           </div>

           <div className="flex items-center justify-center pt-2">
              <Button
                onClick={handleStartRecording}
                className="w-full bg-primary hover:bg-primary/90 text-primary-foreground shadow-md active:scale-95 transition-all h-10"
              >
                <MicIcon className="mr-2 h-4 w-4" />
                Start Recording
              </Button>
           </div>
        </div>
      )}

      {/* Debug mode indicator */}
      {debugMode && (
        <div className="mt-3 bg-warning/10 border border-warning/30 p-3 rounded-lg">
          <div className="flex items-center text-sm text-warning">
            <Bug className="h-4 w-4 mr-1.5" aria-hidden="true" />
            <span className="font-medium">Debug Mode Active</span>
            <span className="ml-2 text-xs">(Press Ctrl+D to toggle)</span>
          </div>
        </div>
      )}

      {/* Debug playback controls */}
      {debugMode && !isRecording && !isProcessing && audioBlob && (
        <div className="mt-4 bg-accent border border-primary/20 p-4 rounded-lg shadow-sm">
          <div className="flex items-center justify-between">
            <div className="flex items-center">
              <span className="text-accent-foreground font-medium text-sm">
                Recorded Audio ({Math.round(audioBlob.size / 1024)}KB)
              </span>
            </div>
            <div className="flex space-x-2">
              <Button
                variant="outline"
                size="sm"
                onClick={handlePlayPause}
                className="border-primary/20 text-accent-foreground hover:bg-accent h-8 w-8 p-0"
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
    </div>
  );
};

export default VoiceRecorder;