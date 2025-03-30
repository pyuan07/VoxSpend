import React, { useState, useRef, useEffect } from 'react';
import axios from 'axios';
import { useToast } from "@/hooks/use-toast";

// Define supported languages
interface Language {
  code: string;
  name: string;
  flag?: string;
}

// Define voice service type
interface VoiceService {
  name: string;
  id: string;
  description: string;
}

const SUPPORTED_LANGUAGES: Language[] = [
  { code: 'en', name: 'English (US)', flag: '🇺🇸' },
  { code: 'cn', name: 'Chinese', flag: '🇨🇳' },
  { code: 'fr', name: 'French', flag: '🇫🇷' },
  { code: 'de', name: 'German', flag: '🇩🇪' },
  { code: 'es', name: 'Spanish', flag: '🇪🇸' },
];

const VOICE_SERVICES: VoiceService[] = [
  { 
    id: 'vosk', 
    name: 'Vosk', 
    description: 'Offline speech recognition that works locally without internet' 
  },
  { 
    id: 'deepgram', 
    name: 'Deepgram', 
    description: 'Cloud-based speech recognition with high accuracy' 
  }
];

const TestPage: React.FC = () => {
  const [isRecording, setIsRecording] = useState(false);
  const [transcription, setTranscription] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [errorMessage, setErrorMessage] = useState('');
  const [selectedLanguage, setSelectedLanguage] = useState<string>('en');
  const [selectedProvider, setSelectedProvider] = useState<string>('vosk');
  const { toast } = useToast();
  
  const mediaRecorderRef = useRef<MediaRecorder | null>(null);
  const audioChunksRef = useRef<Blob[]>([]);

  // Fetch available voice services and languages on component mount
  useEffect(() => {
    fetchVoiceConfig();
  }, []);

  const fetchVoiceConfig = async () => {
    try {
      // Get voice services
      const servicesResponse = await axios.get('/api/voice/services');
      if (servicesResponse.data.success && servicesResponse.data.data) {
        const defaultProvider = servicesResponse.data.data.defaultProvider || 'vosk';
        setSelectedProvider(defaultProvider);
      }

      // Get supported languages
      const languagesResponse = await axios.get('/api/voice/languages');
      if (languagesResponse.data.success && languagesResponse.data.data) {
        const defaultLanguage = languagesResponse.data.data.defaultLanguage || 'en';
        setSelectedLanguage(defaultLanguage);
      }
    } catch (error) {
      console.error('Error fetching voice configuration:', error);
    }
  };

  const startRecording = async () => {
    try {
      setErrorMessage('');
      audioChunksRef.current = [];
      
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      const mediaRecorder = new MediaRecorder(stream);
      
      mediaRecorderRef.current = mediaRecorder;
      
      mediaRecorder.ondataavailable = (e) => {
        audioChunksRef.current.push(e.data);
      };
      
      mediaRecorder.onstop = handleStop;
      
      mediaRecorder.start();
      setIsRecording(true);
    } catch (err) {
      console.error('Error accessing microphone:', err);
      setErrorMessage('Could not access microphone. Please ensure you have granted permission.');
    }
  };

  const stopRecording = () => {
    if (mediaRecorderRef.current) {
      mediaRecorderRef.current.stop();
      setIsRecording(false);
      
      // Stop all audio tracks
      mediaRecorderRef.current.stream.getTracks().forEach(track => track.stop());
    }
  };

  const handleStop = async () => {
    const audioBlob = new Blob(audioChunksRef.current, { type: 'audio/wav' });
    await sendAudioToServer(audioBlob);
  };

  const sendAudioToServer = async (audioBlob: Blob) => {
    try {
      setIsLoading(true);
      
      const formData = new FormData();
      formData.append('audioFile', audioBlob, 'recording.wav');
      
      // Include the selected language and provider in the request
      const response = await axios.post(
        `/api/voice/transcribe?language=${selectedLanguage}&provider=${selectedProvider}`, 
        formData, 
        {
          headers: {
            'Content-Type': 'multipart/form-data'
          }
        }
      );
      
      if (response.data.success) {
        setTranscription(response.data.data);
      } else {
        setErrorMessage('Failed to transcribe audio: ' + response.data.message);
      }
    } catch (error) {
      console.error('Error sending audio to server:', error);
      
      // Type guard for error with response property
      type ErrorWithResponse = {
        response?: { data?: { message?: string } };
        message?: string;
      };
      
      const axiosError = error as ErrorWithResponse;
      setErrorMessage('Error processing audio: ' + (axiosError.response?.data?.message || axiosError.message || 'Unknown error'));
    } finally {
      setIsLoading(false);
    }
  };

  const handleLanguageChange = (e: React.ChangeEvent<HTMLSelectElement>) => {
    setSelectedLanguage(e.target.value);
  };

  const handleProviderChange = (e: React.ChangeEvent<HTMLSelectElement>) => {
    setSelectedProvider(e.target.value);
  };

  // Get the name of the currently selected language
  const selectedLanguageName = SUPPORTED_LANGUAGES.find(lang => lang.code === selectedLanguage)?.name || 'English';
  
  // Get details of the selected provider
  const selectedProviderDetails = VOICE_SERVICES.find(service => service.id === selectedProvider) || VOICE_SERVICES[0];

  // Toast test functions
  const showSuccessToast = () => {
    toast({
      title: "Success Test",
      description: "This is a success toast message",
      variant: "success",
    });
  };

  const showErrorToast = () => {
    toast({
      title: "Error Test",
      description: "This is an error toast message",
      variant: "destructive",
    });
  };

  const showDefaultToast = () => {
    toast({
      title: "Default Toast",
      description: "This is a default toast message",
    });
  };

  return (
    <div className="container mx-auto p-4">
      <h1 className="text-2xl font-bold mb-4">Voice-to-Text Testing</h1>
      
      {/* Toast Testing Section */}
      <div className="mb-8 p-4 border rounded-lg bg-purple-50">
        <h2 className="text-xl font-semibold mb-2">Toast Notification Testing</h2>
        <p className="mb-4">Click the buttons below to test different toast notifications:</p>
        
        <div className="flex space-x-4 mb-4">
          <button
            onClick={showSuccessToast}
            className="bg-green-500 hover:bg-green-600 text-white font-semibold py-2 px-4 rounded transition duration-200"
          >
            Test Success Toast
          </button>
          
          <button
            onClick={showErrorToast}
            className="bg-red-500 hover:bg-red-600 text-white font-semibold py-2 px-4 rounded transition duration-200"
          >
            Test Error Toast
          </button>
          
          <button
            onClick={showDefaultToast}
            className="bg-blue-500 hover:bg-blue-600 text-white font-semibold py-2 px-4 rounded transition duration-200"
          >
            Test Default Toast
          </button>
        </div>
      </div>

      {/* Existing Sections */}
      <p className="mb-4">This page allows testing different voice recognition services.</p>
      
      {/* Service Selection */}
      <div className="mb-8 p-4 border rounded-lg bg-green-50">
        <h2 className="text-xl font-semibold mb-2">Select Voice Service</h2>
        <p className="mb-4">Choose which speech recognition service to use:</p>
        
        <div className="relative w-full max-w-xs">
          <select
            value={selectedProvider}
            onChange={handleProviderChange}
            className="block appearance-none w-full bg-white border border-gray-300 hover:border-gray-400 px-4 py-2 pr-8 rounded shadow leading-tight focus:outline-none focus:ring-2 focus:ring-green-500"
            disabled={isRecording || isLoading}
          >
            {VOICE_SERVICES.map((service) => (
              <option key={service.id} value={service.id}>
                {service.name}
              </option>
            ))}
          </select>
          <div className="pointer-events-none absolute inset-y-0 right-0 flex items-center px-2 text-gray-700">
            <svg className="fill-current h-4 w-4" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20">
              <path d="M9.293 12.95l.707.707L15.657 8l-1.414-1.414L10 10.828 5.757 6.586 4.343 8z" />
            </svg>
          </div>
        </div>
        
        <p className="mt-2 text-sm text-gray-600">
          <strong>Selected Service:</strong> {selectedProviderDetails.name} - {selectedProviderDetails.description}
        </p>
      </div>
      
      {/* Language Selection */}
      <div className="mb-8 p-4 border rounded-lg bg-blue-50">
        <h2 className="text-xl font-semibold mb-2">Select Language</h2>
        <p className="mb-4">Choose the language for speech recognition:</p>
        
        <div className="relative w-full max-w-xs">
          <select
            value={selectedLanguage}
            onChange={handleLanguageChange}
            className="block appearance-none w-full bg-white border border-gray-300 hover:border-gray-400 px-4 py-2 pr-8 rounded shadow leading-tight focus:outline-none focus:ring-2 focus:ring-blue-500"
            disabled={isRecording || isLoading}
          >
            {SUPPORTED_LANGUAGES.map((lang) => (
              <option key={lang.code} value={lang.code}>
                {lang.flag} {lang.name}
              </option>
            ))}
          </select>
          <div className="pointer-events-none absolute inset-y-0 right-0 flex items-center px-2 text-gray-700">
            <svg className="fill-current h-4 w-4" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20">
              <path d="M9.293 12.95l.707.707L15.657 8l-1.414-1.414L10 10.828 5.757 6.586 4.343 8z" />
            </svg>
          </div>
        </div>
      </div>
      
      {/* Recording Section */}
      <div className="mb-8 p-4 border rounded-lg">
        <h2 className="text-xl font-semibold mb-2">Record Your Voice</h2>
        <p className="mb-4">
          Click the button below to start recording your voice for transcription in {selectedLanguageName} using {selectedProviderDetails.name}.
        </p>
        
        <div className="flex space-x-4 mb-6">
          {!isRecording ? (
            <button 
              onClick={startRecording}
              disabled={isLoading}
              className="bg-blue-500 hover:bg-blue-600 text-white font-semibold py-2 px-4 rounded transition duration-200 disabled:opacity-50"
            >
              Start Recording
            </button>
          ) : (
            <button 
              onClick={stopRecording}
              className="bg-red-500 hover:bg-red-600 text-white font-semibold py-2 px-4 rounded transition duration-200"
            >
              Stop Recording
            </button>
          )}
        </div>
        
        {isLoading && (
          <div className="flex items-center mb-4">
            <div className="animate-spin rounded-full h-6 w-6 border-b-2 border-blue-500 mr-2"></div>
            <span>Processing audio with {selectedProviderDetails.name}...</span>
          </div>
        )}
        
        {errorMessage && (
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {errorMessage}
          </div>
        )}
      </div>
      
      {/* Transcription Result */}
      {transcription && (
        <div className="mb-8 p-4 border rounded-lg">
          <h2 className="text-xl font-semibold mb-2">Transcription Result ({selectedLanguageName} with {selectedProviderDetails.name}):</h2>
          <div className="bg-gray-100 p-4 rounded-lg border">
            {transcription}
          </div>
        </div>
      )}
      
      {/* How it works */}
      <div className="mt-8 p-4 border rounded-lg bg-gray-50">
        <h3 className="font-semibold mb-2">How it works:</h3>
        <ol className="list-decimal pl-5 space-y-2">
          <li>Select the voice recognition service you want to use (Vosk or Deepgram)</li>
          <li>Choose your preferred language from the dropdown</li>
          <li>Click "Start Recording" and speak into your microphone</li>
          <li>Click "Stop Recording" when you're done speaking</li>
          <li>The audio will be processed on the server using the selected service</li>
          <li>The transcribed text will appear below</li>
        </ol>
        <div className="mt-4">
          <p className="text-sm text-gray-600 mb-2">
            <strong>Available Services:</strong>
          </p>
          <ul className="list-disc pl-5 space-y-1 text-sm text-gray-600">
            <li><strong>Vosk:</strong> Offline speech recognition that works locally without internet connection. Models are downloaded as needed.</li>
            <li><strong>Deepgram:</strong> Cloud-based speech recognition with high accuracy. Requires API key and internet connection.</li>
          </ul>
        </div>
      </div>
    </div>
  );
};

export default TestPage; 