import React, { useEffect, useRef } from "react";
import { Loader2Icon, XIcon } from "lucide-react";
import { useVoiceStore } from "@/stores/voiceStore";
import { CreateTransactionRequest } from "../../../types";
import { Button } from "@/components/ui/button";

interface VoiceRecorderProps {
  onTransactionsExtracted?: (_transactions: CreateTransactionRequest[]) => void;
}

const VoiceRecorder: React.FC<VoiceRecorderProps> = ({
  onTransactionsExtracted
}) => {
  // Use ref to track if recording was stopped normally to prevent cancellation in cleanup
  const normalStopRef = useRef(false);

  const {
    isRecording,
    isProcessing,
    recordingTime,
    error,
    // Rename with double underscore to signal it's truly unused
    startRecording: __startRecording,
    stopRecording,
    cancelRecording,
    extractTransactions
  } = useVoiceStore();

  // Format recording time
  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${secs < 10 ? '0' : ''}${secs}`;
  };

  // Clean up recording when component unmounts
  useEffect(() => {
    // If recording is active when unmounting and it wasn't a normal stop, cancel it
    return () => {
      if (isRecording && !normalStopRef.current) {
        console.log("Component unmounting, cancelling recording");
        cancelRecording();
      }
    };
  }, [isRecording, cancelRecording]);

  // Process voice after stopping
  useEffect(() => {
    const processVoice = async () => {
      if (!isRecording && !isProcessing && recordingTime > 0 && normalStopRef.current) {
        console.log("Processing voice recording...");
        // Use the store's selected language by default
        const transactions = await extractTransactions();
        if (onTransactionsExtracted) {
          console.log("Calling onTransactionsExtracted with results");
          onTransactionsExtracted(transactions);
        }
        // Reset normal stop flag after processing
        normalStopRef.current = false;
      }
    };

    processVoice();
  }, [isRecording, isProcessing, recordingTime, extractTransactions, onTransactionsExtracted]);

  // Handle stopping recording
  const handleStopRecording = () => {
    console.log("Stop button clicked");
    normalStopRef.current = true; // Mark this as a normal stop
    stopRecording();
  };

  // Only render recording UI when active, not the initial button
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
        <div className="bg-blue-50 border border-blue-200 p-3 rounded-md flex items-center justify-between">
          <div className="flex items-center">
            <div className="w-3 h-3 bg-red-500 rounded-full animate-pulse mr-2"></div>
            <span className="text-blue-700 font-medium">Recording... {formatTime(recordingTime)}</span>
          </div>
          <div className="flex space-x-2">
            <Button 
              variant="outline" 
              size="sm" 
              onClick={() => {
                console.log("Cancel button clicked");
                cancelRecording();
                normalStopRef.current = false; // Reset flag on cancel
              }}
              className="border-gray-300 text-gray-600 hover:bg-gray-50"
            >
              <XIcon className="h-4 w-4 mr-1" />
              Cancel
            </Button>
            <Button 
              variant="outline" 
              size="sm" 
              onClick={handleStopRecording}
              className="border-red-300 text-red-600 hover:bg-red-50 hover:text-red-700"
            >
              Stop
            </Button>
          </div>
        </div>
      )}

      {/* Processing indicator */}
      {isProcessing && (
        <div className="bg-blue-50 border border-blue-200 p-3 rounded-md flex items-center justify-between">
          <div className="flex items-center">
            <Loader2Icon className="h-4 w-4 animate-spin mr-2 text-blue-600" />
            <span className="text-blue-700 font-medium">Processing voice input...</span>
          </div>
        </div>
      )}
    </div>
  );
};

export default VoiceRecorder;